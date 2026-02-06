# QuickTranslator

A Vietnamese-Chinese translation application built with Windows Forms and .NET.

## ✅ Project Successfully Upgraded to .NET 8

This project has been upgraded from .NET Framework 4.5 (Visual Studio 2012) to **.NET 8**, enabling development on **macOS including M1/M2/M3 Macs**.

### What Was Upgraded

- **Framework**: .NET Framework 4.5 → .NET 8
- **Project Format**: Legacy .csproj → Modern SDK-style projects
- **Platform Support**: x86-only → Any CPU (ARM64 & x64)
- **Solution Format**: Visual Studio 2012 → Visual Studio 2022/VS Code compatible

## Requirements

- **.NET 8 SDK**: [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
- **macOS**: 11.0 (Big Sur) or later for ARM64 (M1/M2/M3) or x64 Macs
- **For running the UI**: Windows OS (see limitations below)

## Building on macOS

You can build the project on your MacBook M1:

```bash
# Navigate to project directory
cd "/path/to/QuickTranslator"

# Restore dependencies
dotnet restore "Quick Source.sln"

# Build the solution (Release mode)
dotnet build "Quick Source.sln" --configuration Release

# Build output location:
# QuickTranslator/bin/Release/net8.0-windows/QuickTranslator.dll
```

✅ **Build Status**: Successfully builds on macOS with ARM64 (M1/M2/M3) support

## ⚠️ Important Limitations

**Windows Forms cannot run natively on macOS**

While you can **build and develop** this project on macOS, the Windows Forms UI will **NOT run on macOS**. To actually run the application, you need:

1. **Windows OS** (native Windows PC)
2. **Virtualization**: Parallels Desktop, VMware Fusion, or UTM to run Windows on Mac
3. **Remote Windows machine** for testing

### What Works on macOS

- ✅ Edit code with VS Code, Visual Studio for Mac, or Rider
- ✅ Build and compile the entire solution  
- ✅ Use `TranslatorEngine` library in cross-platform projects
- ✅ Run unit tests (if you add them)
- ✅ Version control, code analysis, refactoring
- ❌ **Run the Windows Forms UI directly**

## Project Structure

- **QuickTranslator** (`net8.0-windows`): Main Windows Forms application
  - Requires Windows to run the UI
  - Built successfully on macOS for deployment to Windows
  
- **TranslatorEngine** (`net8.0`): Core translation logic library
  - **Cross-platform**: Can run on Windows, macOS, and Linux
  - Contains dictionary and translation engine logic
  
- **WinFormsUI** (`net8.0-windows`): DockPanel Suite UI library
  - Windows-specific UI framework
  - Built successfully on macOS

## Architecture Details

### Target Frameworks
- `TranslatorEngine`: `net8.0` (cross-platform)
- `QuickTranslator`: `net8.0-windows` (Windows-only)
- `WinFormsUI`: `net8.0-windows` (Windows-only)

### Platform Configuration
- **Platform**: Any CPU (supports both ARM64 and x64)
- **Windows Targeting**: Enabled for macOS builds
- **Build Configuration**: Debug & Release

### Deprecated APIs Handled
- `ContextMenu` → Migrated to `ContextMenuStrip`
- `BinaryFormatter` → Suppressed warnings (consider migrating to JSON serialization)
- Security CAS attributes → Warnings suppressed

## Alternative Solutions for True Cross-Platform UI

If you need to run the application **natively on macOS**, consider migrating to:

1. **Avalonia UI**: Cross-platform XAML-based framework
   - Similar to WPF/Windows Forms
   - Runs on Windows, macOS, Linux
   
2. **.NET MAUI**: Microsoft's modern cross-platform framework
   - Successor to Xamarin.Forms
   - Native UI on each platform
   
3. **Electron.NET**: Web-based UI with .NET backend
   - HTML/CSS/JavaScript frontend
   - .NET Core backend

## Development Workflow

```bash
# 1. Open in VS Code or Rider on macOS
code .

# 2. Make code changes

# 3. Build to verify
dotnet build

# 4. Deploy to Windows machine or VM to test
# (copy files from bin/Release/net8.0-windows/)

# 5. Run on Windows
QuickTranslator.exe
```

## Notes for Developers

- **No .NET Framework dependencies**: All projects use modern .NET 8
- **Nullable reference types**: Disabled for compatibility with legacy code
- **Assembly signing**: Maintained for WinFormsUI library
- **Resource files**: Embedded resources preserved and working

## Build Warnings

The project builds successfully but generates some warnings:
- Security CAS attributes (obsolete in .NET Core/8) - suppressed
- BinaryFormatter usage (consider migrating to System.Text.Json)
- Unused component fields in Forms (safe to ignore)

These warnings don't affect functionality and can be addressed incrementally.

---

**Upgrade completed**: February 6, 2026  
**Original version**: .NET Framework 4.5 / Visual Studio 2012  
**Current version**: .NET 8 / VS Code & Visual Studio 2022 compatible


