# Copilot Instructions for Arranger

## Project Overview

**Arranger** is a WinUI 3 desktop app (C#, .NET 10, Windows App SDK, Windows 11 only) that moves single files from unsorted "chaos" folders into a pre-defined structure under `<disk>:\Structured\<category>\<year>\` on the same disk. It reuses concepts and code from the WPF app StartVista (`C:\Repos\Main\StartVista`).

## Build

Open `Arranger.sln` in Visual Studio and press **F5**, or:

```
dotnet build Arranger.sln -c Debug -p:Platform=x64
```

The app is unpackaged and self-contained (`WindowsPackageType=None`, `WindowsAppSDKSelfContained=true`), x64 only. There are no unit tests and no lint commands.

## Usage

1. Copy the path of the source folder to the clipboard (text, or the folder itself in Windows Explorer).
2. `<root of that disk>\Structured` must exist.
3. The destination structure is read from `C:\Home\Arranger.json` (an example is written when missing). Configured folders without children are categories; files go into a year folder below them.
4. Keys: **M** move, **R** replace (target exists), **D** delete to Recycle Bin, **F** fork (open with associated app), **C** check: SHA-256 of the first 10 KB plus size, looked up in the FileIndexer PostgreSQL database (env var `FILEINDEXER_CONNECTION`), all registrations shown in a popup (Esc closes it), **F5** reload config and destination tree, and reread the source tree from the selected folder (or the selected file's folder) downwards, **F11** full screen. Esc does not close the main window (only popups).

## Architecture

MVVM with **CommunityToolkit.Mvvm** (`ObservableObject`, `RelayCommand`), properties written out with `SetProperty`.

- `Model/` — domain logic
  - `StartupContext` — validates the clipboard folder and finds `<disk>:\Structured`
  - `ConfigurationHandler` / `ArrangerConfiguration` — `C:\Home\Arranger.json`
  - `SourceNode` (left tree: folders + files, lazy loaded) and `DestinationNode` (right tree: configured + existing folders)
  - `FileDating` — year = EXIF date taken (Windows property system) or earliest of CreationTime / LastWriteTime
  - `FileOperations` — Move / Replace / Delete / Fork; refuses moves to another disk
  - `FileProcessing`, `FileExtensions`, `Binary/**` — ported from StartVista for the 5 preview modes
  - `Support/` — `ErrorCollector` + `IErrorPresenter`, `ClipboardSupport`, `RecycleBin` (SHFileOperation), `SystemProcesses`
- `ViewModel/` — `MainViewModel` (selection, target path, date comparison, commands), `PreviewViewModel` (middle pane), `FolderContextMenu`
- `View/Converters/BindingHelpers` — functions used by `x:Bind`
- `MainWindow.xaml` — the 3-pane window (source tree, preview, destination tree) plus status row

## Key Conventions (same as StartVista)

- String comparisons always use an explicit `StringComparison`; paths use `OrdinalIgnoreCase`.
- Errors go through `ErrorCollector.Instance.Write(message)`; `MainWindow` shows them in an `InfoBar`.
- Background work uses `Task.Run` + `await`; results for a file that is no longer selected are dropped (request counters).
- Namespaces follow folders: `Arranger`, `Arranger.Model`, `Arranger.Model.Binary`, `Arranger.Model.Support`, `Arranger.ViewModel`, `Arranger.View.Converters`.
- `Nullable` and `ImplicitUsings` are disabled: write explicit `using`s.
