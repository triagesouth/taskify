# Taskify

A small task manager for Windows. Shows what's slowing your PC down and lets you close it.

![Taskify](docs/screenshot.png)

## Quick start

Double-click `start.bat`. It builds Taskify and opens it.

## Features

- Live CPU and memory graphs (last 60 seconds)
- Disk throughput
- Process list with search, click a column to sort by name, CPU or memory
- End a process with one click
- Closing the window keeps it running in the tray, double-click the icon to bring it back
- Start it with a search term to open it already filtered: `Taskify.exe chrome`

## Build

Needs the .NET 10 SDK.

```powershell
dotnet build -c Release
```

Or a single exe:

```powershell
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

Some system processes need admin rights to be closed. Start Taskify as admin if you want to end those too.

## Tech

C#, WPF, MVVM, Windows performance counters.

## License

MIT
