using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using PatNagle.Common;
using PatNagle.UI;
using PatNagle.User;

namespace PatNagle;

internal class MainFormContext : Notified
{
    private string _fishingStatus = "Ready";
    private bool _running;
    private RectangularSection[] _sections = Array.Empty<RectangularSection>();
    private int _casts;
    private int _hooks;
    private int _fails;
    private string _startStopHotkey = string.Empty;

    public MainFormContext()
    {
        Series = new ISeries[]
        {
            new LineSeries<int>
            {
                Values = Items,
                GeometryStroke = null,
                GeometryFill = null,
                LineSmoothness = 0.3
            }
        };
    }

    public ISeries[] Series { get; set; }

    public RectangularSection[] Sections
    {
        get => _sections;
        set
        {
            if (Equals(value, _sections))
            {
                return;
            }

            _sections = value;
            OnPropertyChanged();
        }
    }

    private ObservableCollection<int> Items { get; } = new();

    public int CurMouseX { get; set; }
    public int CurMouseY { get; set; }

    public bool Running
    {
        get => _running;
        set
        {
            if (value == _running)
            {
                return;
            }

            _running = value;
            OnPropertyChanged();
        }
    }

    public string FishingStatus
    {
        get => _fishingStatus;
        set
        {
            if (value == _fishingStatus)
            {
                return;
            }

            _fishingStatus = value;
            OnPropertyChanged();
        }
    }

    public int Casts
    {
        get => _casts;
        private set
        {
            _casts = value;
            OnPropertyChanged();
        }
    }

    public int Hooks
    {
        get => _hooks;
        private set
        {
            _hooks = value;
            OnPropertyChanged();
        }
    }

    public int Fails
    {
        get => _fails;
        private set
        {
            _fails = value;
            OnPropertyChanged();
        }
    }

    public string HookRate => _hooks + _fails == 0 ? "–" : $"{100 * _hooks / (_hooks + _fails)}%";

    public string StartStopHotkey
    {
        get => _startStopHotkey;
        set
        {
            _startStopHotkey = value;
            OnPropertyChanged();
        }
    }

    public void AddDistance(int distance)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            Items.Add(distance);
        });
    }

    public void UpdateSections()
    {
        var line = (LineSeries<int>)Series[0];
        line.Stroke = new SolidColorPaint(Themes.Sk(Themes.Current.AccentHover)) { StrokeThickness = 2 };
        line.Fill = new SolidColorPaint(Themes.Sk(Themes.Current.AccentHover, 0x28));

        Sections = new[]
        {
            new RectangularSection
            {
                Yi = -AppSettings.Instance.BobberDiveThreshold,
                Yj = -AppSettings.Instance.BobberDiveThreshold,
                Stroke = new SolidColorPaint
                {
                    Color = Themes.Sk(Themes.Current.Bad),
                    StrokeThickness = 2,
                    PathEffect = new DashEffect(new float[] { 6, 6 })
                }
            }
        };
    }

    public void UpdateStats(int casts, int hooks, int fails)
    {
        Casts = casts;
        Hooks = hooks;
        Fails = fails;
        OnPropertyChanged(nameof(HookRate));
    }

    public void ClearAllDistance()
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            Items.Clear();
            OnPropertyChanged(nameof(Series));
        });
    }
}