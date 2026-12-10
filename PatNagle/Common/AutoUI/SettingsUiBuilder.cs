using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace PatNagle.Common.AutoUI;

/// <summary>
///     Reflection-driven settings window. Avalonia replacement for TiqUtils.Wpf's
///     CreateAutoUISettingsDialog: reads [PropertyMember]/[SliderLimits]/[PropertyGroup]
///     and builds sliders, checkboxes and enum pickers bound directly to the live object.
/// </summary>
public static class SettingsUiBuilder
{
    // ponytail: only scalar/bool/enum members are rendered. Nested [PropertyMember] classes
    // aren't used by AppSettings, so recursion is omitted; add it if a nested settings class appears.
    /// <param name="footer">Optional control shown bottom-left, beside the Done button.</param>
    public static Window CreateAutoUISettingsDialog(this object settings, Control? footer = null)
    {
        var type = settings.GetType();

        var members = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<PropertyMemberAttribute>() != null && p.CanRead && p.CanWrite)
            .ToList();

        // Default (unnamed) group first, then named groups in declaration order.
        var groups = members
            .GroupBy(p => p.GetCustomAttribute<PropertyGroupAttribute>()?.GroupName ?? string.Empty)
            .OrderBy(g => g.Key == string.Empty ? 0 : 1)
            .ThenBy(g => g.Min(p => p.MetadataToken))
            .ToList();

        // Two columns of group cards, filled in order: left until it holds about half the rows.
        var columns = new[] { new StackPanel { Spacing = 12 }, new StackPanel { Spacing = 12 } };
        var total = groups.Sum(g => g.Count() + 2);
        var leftRows = 0;
        var col = 0;
        foreach (var group in groups)
        {
            var size = group.Count() + 2; // rows + header/padding
            if (col == 0 && leftRows + size / 2.0 > total / 2.0 && leftRows > 0)
            {
                col = 1;
            }

            columns[col].Children.Add(BuildGroupCard(settings, group.Key == string.Empty ? "General" : group.Key, group));
            leftRows += col == 0 ? size : 0;
        }

        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            ColumnSpacing = 12,
            Margin = new Thickness(16, 16, 16, 0)
        };
        Grid.SetColumn(columns[1], 1);
        body.Children.Add(columns[0]);
        body.Children.Add(columns[1]);

        var closeButton = new Button
        {
            Content = "Done",
            Classes = { "primary" },
            MinWidth = 120,
            FontSize = 13,
            Padding = new Thickness(16, 8)
        };

        var footerBar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(16) };
        if (footer != null)
        {
            footer.VerticalAlignment = VerticalAlignment.Center;
            footerBar.Children.Add(footer);
        }

        Grid.SetColumn(closeButton, 1);
        footerBar.Children.Add(closeButton);

        // No ScrollViewer: the window sizes to fit so every setting is visible at once.
        var root = new DockPanel();
        DockPanel.SetDock(footerBar, Dock.Bottom);
        root.Children.Add(footerBar);
        root.Children.Add(body);

        var window = new Window
        {
            Title = type.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ?? "Settings",
            Width = 780,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = root
        };
        closeButton.Click += (_, _) => window.Close();

        return window;
    }

    private static Control BuildGroupCard(object settings, string title, IEnumerable<PropertyInfo> props)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            Classes = { "caption" },
            Margin = new Thickness(0, 0, 0, 4)
        });

        var ordered = props
            .OrderBy(p => p.GetCustomAttribute<PropertyOrderAttribute>()?.Order ?? int.MaxValue)
            .ThenBy(p => p.MetadataToken);

        foreach (var prop in ordered)
        {
            var row = BuildRow(settings, prop);
            if (row != null)
            {
                panel.Children.Add(row);
            }
        }

        return new Border { Classes = { "card" }, Child = panel };
    }

    private static Control? BuildRow(object owner, PropertyInfo prop)
    {
        var editor = BuildEditor(owner, prop);
        if (editor == null)
        {
            return null;
        }

        var label = new TextBlock
        {
            Text = GetLabel(prop),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13,
            TextTrimming = Avalonia.Media.TextTrimming.None,
            Margin = new Thickness(0, 0, 8, 0)
        };

        // Label left, editor right on a single line.
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("160,*"),
            MinHeight = 32
        };
        Grid.SetColumn(label, 0);
        Grid.SetColumn(editor, 1);
        grid.Children.Add(label);
        grid.Children.Add(editor);
        return grid;
    }

    private static Control? BuildEditor(object owner, PropertyInfo prop)
    {
        var t = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

        if (t == typeof(bool))
        {
            var cb = new ToggleSwitch
            {
                IsChecked = (bool)(prop.GetValue(owner) ?? false),
                OnContent = null,
                OffContent = null,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 0,
                MinHeight = 0
            };
            cb.IsCheckedChanged += (_, _) => prop.SetValue(owner, cb.IsChecked ?? false);
            return cb;
        }

        if (t.IsEnum)
        {
            var combo = new ComboBox
            {
                ItemsSource = Enum.GetValues(t),
                SelectedItem = prop.GetValue(owner),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedItem != null)
                {
                    prop.SetValue(owner, combo.SelectedItem);
                }
            };
            return combo;
        }

        if (t == typeof(int) || t == typeof(double) || t == typeof(float))
        {
            return BuildSlider(owner, prop, t);
        }

        // Unsupported type: skip rather than crash.
        return null;
    }

    private static Control BuildSlider(object owner, PropertyInfo prop, Type t)
    {
        var limits = prop.GetCustomAttribute<SliderLimitsAttribute>();
        var current = Convert.ToDouble(prop.GetValue(owner), CultureInfo.InvariantCulture);

        var slider = new Slider
        {
            Minimum = limits?.Min ?? 0,
            Maximum = limits?.Max ?? 100,
            TickFrequency = limits?.TickFrequency ?? 1,
            SmallChange = limits?.TickFrequency ?? 1,
            LargeChange = limits?.LargeChange ?? 1,
            IsSnapToTickEnabled = t == typeof(int),
            Value = current,
            MinHeight = 0,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Compact the FluentTheme slider via its own theme resources so the round thumb
        // stays intact (not clipped or distorted): shrink the track container, drop the
        // pre/post padding rows, and size the thumb to fit.
        slider.Resources["SliderHorizontalHeight"] = 22.0;
        slider.Resources["SliderHorizontalThumbWidth"] = 18.0;
        slider.Resources["SliderHorizontalThumbHeight"] = 18.0;
        slider.Resources["SliderPreContentMargin"] = new GridLength(0);
        slider.Resources["SliderPostContentMargin"] = new GridLength(0);

        var valueText = new TextBlock
        {
            Text = FormatValue(current, t),
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 40,
            TextAlignment = TextAlignment.Right
        };

        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty)
            {
                return;
            }

            var v = slider.Value;
            if (t == typeof(int))
            {
                prop.SetValue(owner, (int)Math.Round(v));
            }
            else if (t == typeof(float))
            {
                prop.SetValue(owner, (float)v);
            }
            else
            {
                prop.SetValue(owner, v);
            }

            valueText.Text = FormatValue(v, t);
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };
        Grid.SetColumn(slider, 0);
        Grid.SetColumn(valueText, 1);
        grid.Children.Add(slider);
        grid.Children.Add(valueText);
        return grid;
    }

    private static string FormatValue(double value, Type t)
        => t == typeof(int)
            ? ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string GetLabel(PropertyInfo prop)
    {
        var display = prop.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName;
        return !string.IsNullOrWhiteSpace(display) ? display! : Beautify(prop.Name);
    }

    private static string Beautify(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]))
            {
                sb.Append(' ');
            }

            sb.Append(c);
        }

        return sb.ToString();
    }
}
