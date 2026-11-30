using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Taskify.Models;

public class ProcessInfo : INotifyPropertyChanged
{
    private double _cpuPercent;
    private double _memoryMB;

    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Width of the small usage bars in the list, in pixels.</summary>
    public const double BarWidth = 80;

    public double CpuPercent
    {
        get => _cpuPercent;
        set
        {
            if (_cpuPercent == value) return;
            _cpuPercent = Math.Round(value, 2);
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpuBar));
        }
    }

    public double MemoryMB
    {
        get => _memoryMB;
        set
        {
            if (_memoryMB == value) return;
            _memoryMB = Math.Round(value, 2);
            OnPropertyChanged();
            OnPropertyChanged(nameof(MemoryBar));
        }
    }

    public double CpuBar => Math.Clamp(_cpuPercent / 100.0, 0, 1) * BarWidth;

    // 2 GB fills the bar, most processes use far less.
    public double MemoryBar => Math.Clamp(_memoryMB / 2048.0, 0, 1) * BarWidth;

    public bool IsSystemProcess { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}