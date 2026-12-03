using Arranger.Model;
using Arranger.Model.Binary;
using Arranger.Model.Support;
using Arranger.View.Converters;
using Arranger.ViewModel;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.System;
using Windows.UI.Core;

namespace Arranger
{
	public sealed partial class MainWindow : Window, IErrorPresenter
	{
		private bool started;
		private bool syncingSelection;

		public MainViewModel ViewModel { get; } = new MainViewModel();

		public MainWindow()
		{
			InitializeComponent();

			ErrorCollector.Instance.Configurate(this);

			AppWindow.Resize(new Windows.Graphics.SizeInt32(1600, 900));
			string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Arranger.ico");
			if (File.Exists(icon))
			{
				AppWindow.SetIcon(icon);
			}

			ViewModel.Preview.RichContentReady += OnRichContentReady;
			ViewModel.SourceSelectionRequested += OnSourceSelectionRequested;
			RootGrid.Loaded += RootGrid_Loaded;
		}

		#region Startup

		private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
		{
			if (started)
			{
				return;
			}
			started = true;

			string clipboard = await ClipboardSupport.GetFolderTextAsync();
			StartupContext context = StartupContext.Create(clipboard, out string error);
			if (context == null)
			{
				await ShowStartupErrorAsync(error);
				Close();
				return;
			}

			ViewModel.Start(context);
			Title = ViewModel.Title;

			if (ConfigurationHandler.Instance.CreatedExample)
			{
				ShowMessage(
					"An example destination structure was written to " + ConfigurationHandler.ConfigurationFile +
					". Edit it and press F5 to reload.",
					InfoBarSeverity.Informational);
			}
		}

		private async Task ShowStartupErrorAsync(string message)
		{
			var dialog = new ContentDialog
			{
				Title = "Arranger cannot start",
				Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
				CloseButtonText = "Close",
				XamlRoot = RootGrid.XamlRoot
			};
			await dialog.ShowAsync();
		}

		#endregion

		#region Errors (IErrorPresenter)

		public void Write(string message)
		{
			DispatcherQueue.TryEnqueue(() => ShowMessage(message, InfoBarSeverity.Error));
		}

		private void ShowMessage(string message, InfoBarSeverity severity)
		{
			MessageBar.Severity = severity;
			MessageBar.Message = message;
			MessageBar.IsOpen = true;
		}

		#endregion

		#region Keyboard

		private void RootGrid_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
		{
			if (IsModifierDown(VirtualKey.Control) || IsModifierDown(VirtualKey.Menu) || IsModifierDown(VirtualKey.Shift))
			{
				return;
			}

			switch (e.Key)
			{
				case VirtualKey.M:
					e.Handled = Execute(ViewModel.MoveCommand);
					break;
				case VirtualKey.R:
					e.Handled = Execute(ViewModel.ReplaceCommand);
					break;
				case VirtualKey.D:
					e.Handled = Execute(ViewModel.DeleteCommand);
					break;
				case VirtualKey.F:
					e.Handled = Execute(ViewModel.ForkCommand);
					break;
				case VirtualKey.F5:
					ViewModel.Refresh();
					e.Handled = true;
					break;
				case VirtualKey.F11:
					ToggleFullScreen();
					e.Handled = true;
					break;
				case VirtualKey.Escape:
					Close();
					e.Handled = true;
					break;
			}
		}

		private static bool Execute(CommunityToolkit.Mvvm.Input.IRelayCommand command)
		{
			// always swallow the key, so the tree's type-ahead search does not jump to another item
			if (command.CanExecute(null))
			{
				command.Execute(null);
			}
			return true;
		}

		private static bool IsModifierDown(VirtualKey key)
		{
			return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
		}

		private void ToggleFullScreen()
		{
			if (AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen)
			{
				AppWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
			}
			else
			{
				AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
			}
		}

		#endregion

		#region Trees

		private void SourceTree_Expanding(TreeView sender, TreeViewExpandingEventArgs args)
		{
			if (args.Item is SourceNode node)
			{
				node.LoadChildren();
			}
		}

		private void SourceTree_SelectionChanged(TreeView sender, TreeViewSelectionChangedEventArgs args)
		{
			if (!syncingSelection)
			{
				ViewModel.SelectedSourceNode = sender.SelectedItem as SourceNode;
			}
		}

		private void OnSourceSelectionRequested(SourceNode node)
		{
			syncingSelection = true;
			try
			{
				SourceTree.SelectedItem = node;
			}
			finally
			{
				syncingSelection = false;
			}
		}

		private void DestinationTree_SelectionChanged(TreeView sender, TreeViewSelectionChangedEventArgs args)
		{
			ViewModel.SelectedDestinationNode = sender.SelectedItem as DestinationNode;
		}

		private void SourceTree_RightTapped(object sender, RightTappedRoutedEventArgs e)
		{
			if ((e.OriginalSource as FrameworkElement)?.DataContext is SourceNode node && node.IsFolder)
			{
				ShowFolderMenu(SourceTree, node.FullPath, e);
			}
		}

		private void DestinationTree_RightTapped(object sender, RightTappedRoutedEventArgs e)
		{
			if ((e.OriginalSource as FrameworkElement)?.DataContext is DestinationNode node)
			{
				ShowFolderMenu(DestinationTree, node.FullPath, e);
			}
		}

		private void ShowFolderMenu(TreeView tree, string fullPath, RightTappedRoutedEventArgs e)
		{
			MenuFlyout menu = FolderContextMenu.Create(fullPath, ViewModel);
			menu.ShowAt(tree, e.GetPosition(tree));
			e.Handled = true;
		}

		#endregion

		#region Preview

		private readonly Dictionary<Col, Brush> brushes = new Dictionary<Col, Brush>();

		private void OnRichContentReady(IList<RichText> lines, double fontSize, bool proportional)
		{
			var paragraph = new Paragraph();
			foreach (RichText line in lines)
			{
				if (!brushes.TryGetValue(line.Color, out Brush brush))
				{
					brush = BindingHelpers.RichTextBrush(line.Color);
					brushes[line.Color] = brush;
				}
				paragraph.Inlines.Add(new Run { Text = line.Text ?? string.Empty, Foreground = brush });
			}

			RichPreview.FontFamily = new FontFamily(proportional ? "Segoe UI" : "Lucida Console");
			RichPreview.FontSize = fontSize;
			RichPreview.Blocks.Clear();
			RichPreview.Blocks.Add(paragraph);
		}

		#endregion
	}
}
