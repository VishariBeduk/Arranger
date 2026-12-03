Files in Model/Binary, FileProcessing.cs, FileExtensions.cs and Model/Support (ErrorCollector, IErrorPresenter,
SystemProcesses, ExtensionMethods) are copied from StartVista. Changes: namespace StartVista -> Arranger,
FileProcessing.GetImageContent returns a WinUI BitmapImage loaded from memory, ErrorCollector queues messages
until a presenter is configured instead of using a WPF MessageBox.
