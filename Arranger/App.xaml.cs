using Microsoft.UI.Xaml;

namespace Arranger
{
	public partial class App : Application
	{
		private Window mainWindow;

		public App()
		{
			InitializeComponent();
		}

		protected override void OnLaunched(LaunchActivatedEventArgs args)
		{
			// The window reads the source folder from the clipboard once it is loaded
			mainWindow = new MainWindow();
			mainWindow.Activate();
		}
	}
}
