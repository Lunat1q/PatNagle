using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using SkiaSharp;

namespace PatNagle.UI;

public enum AppTheme
{
    Midnight,
    Ocean,
    Ember,
    Daylight
}

/// <summary>Colour set for one theme. Pushed into Application.Resources, read via DynamicResource.</summary>
internal sealed record ThemeColors(
    bool Light,
    string Background,
    string Card,
    string CardBorder,
    string Muted,
    string Accent,
    string AccentHover,
    string AccentPressed,
    string OnAccent,
    string Good,
    string Bad);

internal static class Themes
{
    private static readonly Dictionary<AppTheme, ThemeColors> All = new()
    {
        [AppTheme.Midnight] = new(false, "#0F1419", "#1A2129", "#263039", "#8A97A5",
            "#14B8A6", "#2DD4BF", "#0D9488", "#04201C", "#34D399", "#F87171"),
        [AppTheme.Ocean] = new(false, "#0B1220", "#121C2E", "#1E2A40", "#8B9BB4",
            "#3B82F6", "#60A5FA", "#2563EB", "#FFFFFF", "#34D399", "#F87171"),
        [AppTheme.Ember] = new(false, "#16110D", "#211A15", "#33291F", "#A8998A",
            "#F59E0B", "#FBBF24", "#D97706", "#1F1300", "#A3E635", "#F87171"),
        [AppTheme.Daylight] = new(true, "#F3F5F8", "#FFFFFF", "#E2E7ED", "#64748B",
            "#0D9488", "#14B8A6", "#0F766E", "#FFFFFF", "#059669", "#DC2626")
    };

    public static ThemeColors Current { get; private set; } = All[AppTheme.Midnight];

    /// <summary>Raised after a theme is applied, for colours that aren't resources (the chart).</summary>
    public static event Action? Changed;

    public static void Apply(AppTheme theme)
    {
        var app = Application.Current;
        if (app == null || !All.TryGetValue(theme, out var t))
        {
            return;
        }

        Current = t;
        app.RequestedThemeVariant = t.Light ? ThemeVariant.Light : ThemeVariant.Dark;

        var r = app.Resources;
        r["AppBackground"] = Brush(t.Background);
        r["CardBackground"] = Brush(t.Card);
        r["CardBorder"] = Brush(t.CardBorder);
        r["MutedText"] = Brush(t.Muted);
        r["AccentBrush"] = Brush(t.Accent);
        r["AccentHoverBrush"] = Brush(t.AccentHover);
        r["AccentPressedBrush"] = Brush(t.AccentPressed);
        r["OnAccentBrush"] = Brush(t.OnAccent);
        r["GoodBrush"] = Brush(t.Good);
        r["BadBrush"] = Brush(t.Bad);
        r["PillBackground"] = Brush(t.CardBorder);
        r["PillRunningBackground"] = new SolidColorBrush(Color.Parse(t.Good), 0.18);

        // Fluent controls (sliders, toggles, combo focus) read these; app resources win over the theme's.
        r["SystemAccentColor"] = Color.Parse(t.Accent);
        r["SystemAccentColorLight1"] = Color.Parse(t.AccentHover);
        r["SystemAccentColorLight2"] = Color.Parse(t.AccentHover);
        r["SystemAccentColorLight3"] = Color.Parse(t.AccentHover);
        r["SystemAccentColorDark1"] = Color.Parse(t.AccentPressed);
        r["SystemAccentColorDark2"] = Color.Parse(t.AccentPressed);
        r["SystemAccentColorDark3"] = Color.Parse(t.AccentPressed);

        Changed?.Invoke();
    }

    public static SKColor Sk(string hex, byte? alpha = null)
    {
        var c = Color.Parse(hex);
        return new SKColor(c.R, c.G, c.B, alpha ?? c.A);
    }

    private static SolidColorBrush Brush(string hex) => new(Color.Parse(hex));
}
