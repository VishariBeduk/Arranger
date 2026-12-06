using Arranger.Model;
using Arranger.Model.Binary;
using Arranger.Model.Support;
using Arranger.Model.Indexing;
using Arranger.View;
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
using Windows.Graphics;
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

			RestorePlacement();
			string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Arranger.ico");
			if (File.Exists(icon))
			{
				AppWindow.SetIcon(icon);
			}

			ViewModel.Preview.RichContentReady += OnRichContentReady;
			ViewModel.SourceSelectionRequested += OnSourceSelectionRequested;
			ViewModel.CheckCompleted += OnCheckCompleted;
			RootGrid.Loaded += RootGrid_Loaded;
		}

		#region Window placement

		private RectInt32 normalBounds;

		/// <summary>
		/// Starts with the size and position of the last session, as long as that rectangle is
		/// still on a connected display; otherwise with the default size.
		/// </summary>
		private void RestorePlacement()
		{
			WindowPlacement placement = WindowPlacement.Load();
			RectInt32 bounds = placement != null
				? new RectInt32(placement.X, placement.Y, placement.Width, placement.Height)
				: default;

			if (placement != null && DisplayArea.GetFromRect(bounds, DisplayAreaFallback.None) != null)
			{
				AppWindow.MoveAndResize(bounds);
				normalBounds = bounds;
				if (placement.IsMaximized && AppWindow.Presenter is OverlappedPresenter presenter)
				{
					presenter.Maximize();
				}
			}
			else
			{
				AppWindow.Resize(new SizeInt32(1600, 900));
			}

			RememberNormalBounds();
			AppWindow.Changed += AppWindow_Changed;
			Closed += MainWindow_Closed;
		}

		private bool IsNormalState(out bool maximized)
		{
			maximized = false;
			if (AppWindow.Presenter is OverlappedPresenter presenter)
			{
				maximized = presenter.State == OverlappedPresenterState.Maximized;
				return presenter.State == OverlappedPresenterState.Restored;
			}
			return false;
		}

		/// <summary>
		/// Only bounds of the restored window are kept, so maximizing, minimizing or F11 does not
		/// overwrite the size to come back to.
		/// </summary>
		private void RememberNormalBounds()
		{
			if (IsNormalState(out _))
			{
				normalBounds = new RectInt32(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
			}
		}

		private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
		{
			if (args.DidPositionChange || args.DidSizeChange || args.DidPresenterChange)
			{
				RememberNormalBounds();
			}
		}

		private void MainWindow_Closed(object sender, WindowEventArgs args)
		{
			RememberNormalBounds();
			IsNormalState(out bool maximized);
			if (normalBounds.Width > 0 && normalBounds.Height > 0)
			{
				new WindowPlacement
				{
					X = normalBounds.X,
					Y = normalBounds.Y,
					Width = normalBounds.Width,
					Height = normalBounds.Height,
					IsMaximized = maximized
				}.Save();
			}
		}

		#endregion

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
			// while a popup is open its keys must not run commands in the main window
			if (isDialogOpen)
			{
				return;
			}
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
				case VirtualKey.C:
					e.Handled = Execute(ViewModel.CheckCommand);
					break;
				case VirtualKey.F5:
					ViewModel.Refresh();
					e.Handled = true;
					break;
				case VirtualKey.F11:
					ToggleFullScreen();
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

		/// <summary>
		/// TreeView.SelectedItem still holds the previous item while SelectionChanged is raised,
		/// so the new selection is taken from args.AddedItems.
		/// </summary>
		private static T NewSelection<T>(TreeViewSelectionChangedEventArgs args) where T : class
		{
			return args.AddedItems.Count > 0 ? args.AddedItems[args.AddedItems.Count - 1] as T : null;
		}

		private void SourceTree_SelectionChanged(TreeView sender, TreeViewSelectionChangedEventArgs args)
		{
			if (!syncingSelection)
			{
				ViewModel.SelectedSourceNode = NewSelection<SourceNode>(args);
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
			ViewModel.SelectedDestinationNode = NewSelection<DestinationNode>(args);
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

		#region Check (C)

		private bool isDialogOpen;

		private async void OnCheckCompleted(FileCheckResult result)
		{
			if (isDialogOpen)
			{
				return; // only one ContentDialog can be open at a time
			}
			isDialogOpen = true;
			try
			{
				ContentDialog dialog = FileCheckDialog.Create(result, RootGrid.XamlRoot, RootGrid.ActualTheme);
				await dialog.ShowAsync();
			}
			catch (Exception ex)
			{
				ShowMessage("Cannot show the check result: " + ex.Message, InfoBarSeverity.Error);
			}
			finally
			{
				isDialogOpen = false;
			}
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
