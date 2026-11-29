using System;
using System.Collections.Generic;
using System.Diagnostics;
using Taskify.Models;

namespace Taskify.Services;

public class SystemTelemetry
{
    public double CpuPercent { get; set; }
    public double TotalMemoryMB { get; set; }
    public double UsedMemoryMB { get; set; }
    public double DiskMBps { get; set; }
    public List<ProcessInfo> Processes { get; set; } = new();
}

public class SystemMonitor
{
    private readonly PerformanceCounter _cpuCounter;
    private readonly PerformanceCounter _memAvailableCounter;
    private readonly PerformanceCounter? _diskCounter;
    private DateTime _lastTick = DateTime.UtcNow;
    private readonly Dictionary<int, TimeSpan> _prevCpuTimes = new();

    public event Action<SystemTelemetry>? TelemetryUpdated;

    public SystemMonitor()
    {
        _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
        _memAvailableCounter = new PerformanceCounter("Memory", "Available MBytes");
        _cpuCounter.NextValue();

        // Disk counters can be disabled on some systems, the rest still works without them.
        try
        {
            _diskCounter = new PerformanceCounter("PhysicalDisk", "Disk Bytes/sec", "_Total");
            _diskCounter.NextValue();
        }
        catch
        {
            _diskCounter = null;
        }
    }

    public async Task StartAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var telemetry = new SystemTelemetry();
                telemetry.CpuPercent = Math.Round(_cpuCounter.NextValue(), 1);

                double availMem = _memAvailableCounter.NextValue();
                telemetry.TotalMemoryMB = GetTotalPhysicalMemoryMB();
                telemetry.UsedMemoryMB = telemetry.TotalMemoryMB - availMem;

                var now = DateTime.UtcNow;
                var elapsedMs = (now - _lastTick).TotalMilliseconds;
                var processes = Process.GetProcesses();
                var infos = new List<ProcessInfo>();
                var alive = new HashSet<int>();

                foreach (var p in processes)
                {
                    try
                    {
                        double memMB = p.WorkingSet64 / (1024.0 * 1024.0);
                        double cpu = 0;

                        if (_prevCpuTimes.TryGetValue(p.Id, out var prev))
                        {
                            var deltaMs = (p.TotalProcessorTime - prev).TotalMilliseconds;
                            if (elapsedMs > 0)
                                cpu = Math.Min((deltaMs / (elapsedMs * Environment.ProcessorCount)) * 100, 100);
                        }

                        _prevCpuTimes[p.Id] = p.TotalProcessorTime;
                        alive.Add(p.Id);

                        if (memMB > 0 || cpu > 0)
                        {
                            infos.Add(new ProcessInfo
                            {
                                Id = p.Id,
                                Name = p.ProcessName,
                                CpuPercent = Math.Round(cpu, 2),
                                MemoryMB = Math.Round(memMB, 1),
                                IsSystemProcess = p.ProcessName is "svchost" or "System" or "Idle"
                                    or "csrss" or "wininit" or "winlogon" or "services" or "lsass" or "smss"
                            });
                        }
                    }
                    catch { }
                }

                // Forget processes that have exited so the dictionary doesn't keep growing.
                foreach (var pid in _prevCpuTimes.Keys.Where(id => !alive.Contains(id)).ToList())
                    _prevCpuTimes.Remove(pid);

                telemetry.Processes = infos.OrderByDescending(p => p.CpuPercent).ToList();
                telemetry.DiskMBps = _diskCounter is null ? 0 : Math.Round(_diskCounter.NextValue() / (1024.0 * 1024.0), 1);
                _lastTick = now;

                TelemetryUpdated?.Invoke(telemetry);
            }
            catch (OperationCanceledException) { break; }
            catch { }

            try { await Task.Delay(1000, token); }
            catch (OperationCanceledException) { break; }
        }
    }

    private double GetTotalPhysicalMemoryMB()
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
                return Convert.ToDouble(obj["TotalVisibleMemorySize"]) / 1024.0;
        }
        catch { }
        return 16384;
    }
}