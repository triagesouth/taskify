using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Taskify.Models;

public class ProcessInfo : INotifyPropertyChanged
{
    private double _cpuPercent;
    private double _memoryMB;

    public int Id { get; set; }
    public string Name { get; set; } = "";

    public double CpuPercent
    {
        get => _cpuPercent;
        set { if (_cpuPercent != value) { _cpuPercent = Math.Round(value, 2); OnPropertyChanged(); } }
    }

    public double MemoryMB
    {
        get => _memoryMB;
        set { if (_memoryMB != value) { _memoryMB = Math.Round(value, 2); OnPropertyChanged(); } }
    }

    public bool IsSystemProcess { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}