# AutoBotIDE - Visual Graph & Code Editor for Bot Automation

## Overview

AutoBotIDE is a visual graph and code editor for creating robot bots that interact with desktop applications. The project is built with .NET 8, WPF UI, and OpenCvSharp for image recognition.

## Project Structure

```
AutoBotIDE/
├── AutoBot.Core/          # Core API: WinAPI, OpenCV, memory access, script API
│   ├── BotAPI.cs            # Main script API (Click(), FindImage(), etc.)
│   ├── WinApi.cs            # OS-level API wrappers
│   └── AutoBot.Core.csproj
├── AutoBot.Engine/         # Script engine: Roslyn compilation & execution, Nodify graph translator
│   ├── Class1.cs            # Script execution class
│   └── AutoBot.Engine.csproj
├── AutoBot.Studio/          # WPF GUI: text editor + visual block diagram + Spy utility
│   ├── MainWindow.xaml        # Main interface with Run button and graph editor
│   ├── GraphEditorViewModel.cs # ViewModel for node/graph editing
│   └── AutoBot.Studio.csproj
├── .clinerules              # Agent/clinerules configuration (JSON)
├── dotnet-install.ps1       # One-click .NET 8 installer
├── dotnet8.zip              # Full .NET 8 runtime archive
├── AutoBotIDE.sln           # Solution file for Visual Studio Code / VS
└── README.md                # This file
```

## Features

- **Visual Graph Editor**: Build bot workflows using drag-and-drop nodes (Nodify)
- **Code Editor**: AvalonEdit-based C# code editor with syntax highlighting and auto-formatting
- **Image Recognition**: Find elements on screen using OpenCvSharp pattern matching
- **OS Control**: Simulate clicks, moves, keyboard input via WinAPI P/Invoke
- **Live Execution**: Execute scripts from the graph or code editor in real-time

## Setup

### Prerequisites

- .NET 8 SDK (Windows)
- Visual Studio Code with C# extension
- Or use the provided installer `dotnet-install.ps1`

### Installation

```powershell
# Run the one-click installer:
.\dotnet-install.ps1
```

This will download and install the .NET 8 runtime. Then:

```powershell
cd J:\AutoBotIDE
\dotnet restore
\dotnet build
\dotnet run --no-output -c Release
```

## Using VS Code

### Open Project

Open `J:\AutoBotIDE` in Visual Studio Code or open the `.sln` file.

The workspace will automatically load:
- C# code editor with dotnet integration
- Git support for version control
- Debugging configurations via launch.json

### Running

1. Press **F5** or click the **Debug** button to run
2. Or select a configuration from `Ctrl+Shift+P` → `DotNET: Start Debugging`
3. The main window will launch with the graph editor and code panel

### Debugging

Use the **launch.json** configurations:
- `AutoBot Studio - Run (Debug)` — Main application debug
- `AutoBot.Core - Run (Debug)` — Core API layer
- `AutoBot.Engine - Run (Debug)` — Script engine

## Project Rules

### Code Style

- Write clean code with proper exception handling
- Script functions should be simple and static (e.g., `Click(100, 200);`, `if (FindImage("btn.png")) { ... }`)
- Use standard `dotnet add package` for NuGet dependencies
- Keep the three-layer architecture: Core → Engine → Studio

### Architecture Layers

| Layer | Purpose |
|-------|---------|
| **AutoBot.Core** | WinAPI, OpenCV, memory access, script API |
| **AutoBot.Engine** | Roslyn compilation, Nodify graph translation |
| **AutoBot.Studio** | WPF UI with text editor + block diagram + Spy window |

## License

MIT License

© 2024 AutoBotIDE Project
```
