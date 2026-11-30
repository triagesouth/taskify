using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Taskify.Models;
using Taskify.Services;

namespace Taskify.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly SystemMonitor _monitor;
    private CancellationTokenSource? _cts;

    private double _cpuPercent;
    private double _memoryUsedMB;
    private double _memoryTotalMB;
    private double _diskMBps;
    private string _statusText = "Ready";
    private string _processSearchText = "";

    private readonly Queue<double> _cpuHistory = new(60);
    private readonly Queue<double> _memHistory = new(60);

    public event Action<double>? CpuDataAdded;
    public event Action<double>? MemDataAdded;

    public ObservableCollection<ProcessInfo> Processes { get; } = new();
    public ObservableCollection<ProcessInfo> FilteredProcesses { get; } = new();

    public double CpuPercent
    {
        get => _cpuPercent;
        set { _cpuPercent = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuDisplay)); }
    }

    public double MemoryUsedMB
    {
        get => _memoryUsedMB;
        set { _memoryUsedMB = value; OnPropertyChanged(); OnPropertyChanged(nameof(MemoryDisplay)); OnPropertyChanged(nameof(MemoryPercent)); }
    }

    public double MemoryTotalMB
    {
        get => _memoryTotalMB;
        set { _memoryTotalMB = value; OnPropertyChanged(); OnPropertyChanged(nameof(MemoryDisplay)); OnPropertyChanged(nameof(MemoryPercent)); }
    }

    public double MemoryPercent => MemoryTotalMB > 0 ? (MemoryUsedMB / MemoryTotalMB) * 100 : 0;

    public double DiskMBps
    {
        get => _diskMBps;
        set { _diskMBps = value; OnPropertyChanged(); OnPropertyChanged(nameof(DiskDisplay)); }
    }

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    public string CpuDisplay => $"{CpuPercent:F0}%";
    public string MemoryDisplay => $"{MemoryUsedMB / 1024.0:F1}/{MemoryTotalMB / 1024.0:F1} GB ({MemoryPercent:F0}%)";
    public string DiskDisplay => $"{DiskMBps:F1} MB/s";

    public string ProcessSearchText
    {
        get => _processSearchText;
        set
        {
            _processSearchText = value;
            OnPropertyChanged();
            RefreshFilter();
        }
    }

    public string ProcessCountText => $"{FilteredProcesses.Count} / {Processes.Count} processes";

    public ICommand KillProcessCommand { get; }
    public ICommand SortCommand { get; }

    // "cpu", "memory" or "name"
    private string _sortBy = "cpu";

    public string NameHeader => "Name" + (_sortBy == "name" ? " ▲" : "");
    public string CpuHeader => "CPU" + (_sortBy == "cpu" ? " ▼" : "");
    public string MemoryHeader => "Memory" + (_sortBy == "memory" ? " ▼" : "");

    public MainViewModel()
    {
        KillProcessCommand = new RelayCommand<int>(KillProcess);
        SortCommand = new RelayCommand<string>(SortBy);

        // Taskify.exe chrome -> starts filtered
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1) _processSearchText = string.Join(" ", args.Skip(1)).Trim();

        _monitor = new SystemMonitor();
        _monitor.TelemetryUpdated += OnTelemetryUpdated;
        StartMonitoring();
    }

    private void StartMonitoring()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _ = _monitor.StartAsync(_cts.Token);
    }

    private void OnTelemetryUpdated(SystemTelemetry telemetry)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            CpuPercent = telemetry.CpuPercent;
            DiskMBps = telemetry.DiskMBps;
            MemoryUsedMB = telemetry.UsedMemoryMB;
            MemoryTotalMB = telemetry.TotalMemoryMB;

            _cpuHistory.Enqueue(telemetry.CpuPercent);
            _memHistory.Enqueue(MemoryPercent);
            if (_cpuHistory.Count > 60) _cpuHistory.Dequeue();
            if (_memHistory.Count > 60) _memHistory.Dequeue();

            CpuDataAdded?.Invoke(telemetry.CpuPercent);
            MemDataAdded?.Invoke(MemoryPercent);

            Processes.Clear();
            foreach (var p in telemetry.Processes)
                Processes.Add(p);

            RefreshFilter();
            StatusText = $"Last update: {DateTime.Now:T} | {Processes.Count} procs | {MemoryDisplay}";
        });
    }

    private void KillProcess(int pid)
    {
        try
        {
            var proc = System.Diagnostics.Process.GetProcessById(pid);
            var name = proc.ProcessName;
            proc.Kill();
            StatusText = $"Killed: {name} (PID: {pid})";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void SortBy(string column)
    {
        _sortBy = column;
        OnPropertyChanged(nameof(NameHeader));
        OnPropertyChanged(nameof(CpuHeader));
        OnPropertyChanged(nameof(MemoryHeader));
        RefreshFilter();
    }

    private void RefreshFilter()
    {
        FilteredProcesses.Clear();
        var query = string.IsNullOrWhiteSpace(_processSearchText)
            ? (IEnumerable<ProcessInfo>)Processes
            : Processes.Where(p => p.Name.Contains(_processSearchText, StringComparison.OrdinalIgnoreCase));
        query = _sortBy switch
        {
            "memory" => query.OrderByDescending(p => p.MemoryMB),
            "name" => query.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderByDescending(p => p.CpuPercent),
        };
        foreach (var p in query.ToList())
            FilteredProcesses.Add(p);
        OnPropertyChanged(nameof(ProcessCountText));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public class RelayCommand<T> : ICommand
{
    private readonly Action<T> _execute;
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public RelayCommand(Action<T> execute) => _execute = execute;
    public bool CanExecute(object? parameter) => _execute != null;
    public void Execute(object? parameter) { if (parameter is T val) _execute(val); }
}