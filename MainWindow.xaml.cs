using System.Diagnostics;
using System.Windows;
using Taskify.ViewModels;

namespace Taskify;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly System.Windows.Forms.NotifyIcon _trayIcon;
    private readonly List<double> _cpuPoints = new();
    private readonly List<double> _memPoints = new();
    private bool _isQuitting;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;

        _vm.CpuDataAdded += OnCpuData;
        _vm.MemDataAdded += OnMemData;

        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule!.FileName),
            Text = "Taskify",
            Visible = true
        };

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Show", null, (_, _) => ShowWindow());
        menu.Items.Add("Exit", null, (_, _) => Quit());
        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => ShowWindow();

        Closing += (_, args) =>
        {
            if (!_isQuitting)
            {
                Hide();
                args.Cancel = true;
            }
        };
    }

    private void ShowWindow()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void Quit()
    {
        _isQuitting = true;
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    private void OnCpuData(double val)
    {
        _cpuPoints.Add(val);
        if (_cpuPoints.Count > 60) _cpuPoints.RemoveAt(0);
        Dispatcher.Invoke(DrawCpuGraph);
    }

    private void OnMemData(double val)
    {
        _memPoints.Add(val);
        if (_memPoints.Count > 60) _memPoints.RemoveAt(0);
        Dispatcher.Invoke(DrawMemGraph);
    }

    private void DrawCpuGraph()
    {
        var canvas = CpuCanvas;
        if (canvas.ActualWidth < 10) return;
        canvas.Children.Clear();

        var w = canvas.ActualWidth;
        var h = canvas.ActualHeight;
        var count = _cpuPoints.Count;
        if (count < 2) return;

        var poly = new System.Windows.Shapes.Polygon
        {
            Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 0, 212, 170)),
            Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 0, 212, 170)),
            StrokeThickness = 1.5
        };

        var pts = new System.Windows.Media.PointCollection();
        pts.Add(new System.Windows.Point(0, h));

        for (int i = 0; i < count; i++)
        {
            var x = (i / (double)(count - 1)) * w;
            var y = h - (_cpuPoints[i] / 100.0 * h);
            pts.Add(new System.Windows.Point(x, y));
        }

        pts.Add(new System.Windows.Point(w, h));
        poly.Points = pts;
        canvas.Children.Add(poly);
    }

    private void DrawMemGraph()
    {
        var canvas = MemCanvas;
        if (canvas.ActualWidth < 10) return;
        canvas.Children.Clear();

        var w = canvas.ActualWidth;
        var h = canvas.ActualHeight;
        var count = _memPoints.Count;
        if (count < 2) return;

        var poly = new System.Windows.Shapes.Polygon
        {
            Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 88, 166, 255)),
            Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 88, 166, 255)),
            StrokeThickness = 1.5
        };

        var pts = new System.Windows.Media.PointCollection();
        pts.Add(new System.Windows.Point(0, h));

        for (int i = 0; i < count; i++)
        {
            var x = (i / (double)(count - 1)) * w;
            var y = h - (_memPoints[i] / 100.0 * h);
            pts.Add(new System.Windows.Point(x, y));
        }

        pts.Add(new System.Windows.Point(w, h));
        poly.Points = pts;
        canvas.Children.Add(poly);
    }

    private void MinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseClick(object sender, RoutedEventArgs e) => Hide();
}