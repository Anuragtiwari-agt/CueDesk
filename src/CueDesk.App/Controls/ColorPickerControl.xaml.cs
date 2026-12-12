using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CueDesk.Core.Models;

namespace CueDesk.App.Controls;

public partial class ColorPickerControl : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty ColorHexProperty =
        DependencyProperty.Register(
            nameof(ColorHex),
            typeof(string),
            typeof(ColorPickerControl),
            new FrameworkPropertyMetadata(
                "#2563EB",
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnColorHexPropertyChanged));

    public string ColorHex
    {
        get => (string)GetValue(ColorHexProperty);
        set => SetValue(ColorHexProperty, value);
    }

    public event Action<string>? ColorChanged;

    private double _hue = 221;
    private double _sat = 0.84;
    private double _val = 0.92;
    private bool _isDraggingSv;
    private bool _suppressUpdates;

    private static readonly string[] Swatches =
    [
        "#000000", "#0D0F14", "#161A23", "#1E293B", "#334155", "#FFFFFF", "#F8FAFC", "#CBD5E1",
        "#2563EB", "#38BDF8", "#0EA5E9", "#10B981", "#7C3AED", "#EC4899", "#F59E0B", "#EF4444"
    ];

    public ColorPickerControl()
    {
        InitializeComponent();
        BuildQuickSwatches();
        SyncFromHex(ColorHex);
    }

    private void BuildQuickSwatches()
    {
        foreach (var hex in Swatches)
        {
            var btn = new System.Windows.Controls.Button
            {
                Width = 22,
                Height = 22,
                Margin = new Thickness(0, 0, 5, 5),
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = hex,
                Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(71, 85, 105)),
                BorderThickness = new Thickness(1)
            };
            btn.Click += (_, _) =>
            {
                SetColorFromHex((string)btn.Tag);
                PickerPopup.IsOpen = false;
            };
            QuickSwatchesPanel.Children.Add(btn);
        }
    }

    private static void OnColorHexPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerControl ctrl && e.NewValue is string hex)
            ctrl.SyncFromHex(hex);
    }

    private void SyncFromHex(string? hex)
    {
        if (_suppressUpdates) return;
        _suppressUpdates = true;
        try
        {
            string norm = ColorHexHelper.NormalizeHex(hex, "#2563EB");
            var col = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(norm);
            SwatchButton.Background = new SolidColorBrush(col);
            if (HexBox.Text != norm)
                HexBox.Text = norm;

            RgbToHsv(col, out _hue, out _sat, out _val);
            HueSlider.Value = _hue;
            UpdateVisualPicker();
        }
        finally
        {
            _suppressUpdates = false;
        }
    }

    private void SetColorFromHex(string hex)
    {
        string norm = ColorHexHelper.NormalizeHex(hex, ColorHex);
        ColorHex = norm;
        SyncFromHex(norm);
        ColorChanged?.Invoke(norm);
    }

    private void SwatchButton_Click(object sender, RoutedEventArgs e)
    {
        PickerPopup.IsOpen = !PickerPopup.IsOpen;
        if (PickerPopup.IsOpen)
            Dispatcher.BeginInvoke(UpdateVisualPicker);
    }

    private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressUpdates) return;
        if (ColorHexHelper.IsValidHex(HexBox.Text))
        {
            string norm = ColorHexHelper.NormalizeHex(HexBox.Text, ColorHex);
            _suppressUpdates = true;
            ColorHex = norm;
            var col = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(norm);
            SwatchButton.Background = new SolidColorBrush(col);
            RgbToHsv(col, out _hue, out _sat, out _val);
            HueSlider.Value = _hue;
            UpdateVisualPicker();
            _suppressUpdates = false;
            ColorChanged?.Invoke(norm);
        }
    }

    private void HexBox_LostFocus(object sender, RoutedEventArgs e)
    {
        HexBox.Text = ColorHexHelper.NormalizeHex(HexBox.Text, ColorHex);
    }

    private void HueSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUpdates) return;
        _hue = e.NewValue;
        CommitHsv();
    }

    private void SvCanvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _isDraggingSv = true;
        SvCanvas.CaptureMouse();
        UpdateSvFromPoint(e.GetPosition(SvCanvas));
    }

    private void SvCanvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isDraggingSv)
            UpdateSvFromPoint(e.GetPosition(SvCanvas));
    }

    private void SvCanvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDraggingSv)
        {
            _isDraggingSv = false;
            SvCanvas.ReleaseMouseCapture();
        }
    }

    private void UpdateSvFromPoint(System.Windows.Point pt)
    {
        double w = Math.Max(1, SvCanvas.ActualWidth);
        double h = Math.Max(1, SvCanvas.ActualHeight);
        _sat = Math.Clamp(pt.X / w, 0, 1);
        _val = Math.Clamp(1.0 - (pt.Y / h), 0, 1);
        CommitHsv();
    }

    private void CommitHsv()
    {
        var col = HsvToRgb(_hue, _sat, _val);
        string hex = $"#{col.R:X2}{col.G:X2}{col.B:X2}";
        _suppressUpdates = true;
        ColorHex = hex;
        SwatchButton.Background = new SolidColorBrush(col);
        HexBox.Text = hex;
        UpdateVisualPicker();
        _suppressUpdates = false;
        ColorChanged?.Invoke(hex);
    }

    private void UpdateVisualPicker()
    {
        var pureHue = HsvToRgb(_hue, 1, 1);
        HueBaseRect.Fill = new SolidColorBrush(pureHue);

        double w = SvCanvas.ActualWidth > 0 ? SvCanvas.ActualWidth : 224;
        double h = SvCanvas.ActualHeight > 0 ? SvCanvas.ActualHeight : 130;
        Canvas.SetLeft(SvThumb, _sat * w - 6);
        Canvas.SetTop(SvThumb, (1.0 - _val) * h - 6);

        var col = HsvToRgb(_hue, _sat, _val);
        RgbInfoText.Text = $"RGB({col.R}, {col.G}, {col.B}) · {ColorHex}";
    }

    private static void RgbToHsv(System.Windows.Media.Color c, out double h, out double s, out double v)
    {
        double r = c.R / 255.0;
        double g = c.G / 255.0;
        double b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        v = max;
        s = max <= 0.0001 ? 0 : delta / max;

        if (delta <= 0.0001)
            h = 0;
        else if (max == r)
            h = 60 * (((g - b) / delta) % 6);
        else if (max == g)
            h = 60 * ((b - r) / delta + 2);
        else
            h = 60 * ((r - g) / delta + 4);

        if (h < 0) h += 360;
    }

    private static System.Windows.Media.Color HsvToRgb(double h, double s, double v)
    {
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = v - c;
        double r = 0, g = 0, b = 0;

        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }

        return System.Windows.Media.Color.FromRgb(
            (byte)Math.Clamp(Math.Round((r + m) * 255), 0, 255),
            (byte)Math.Clamp(Math.Round((g + m) * 255), 0, 255),
            (byte)Math.Clamp(Math.Round((b + m) * 255), 0, 255));
    }
}
