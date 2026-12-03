using Microsoft.UI.Xaml.Controls;
using System.IO;

namespace Arranger.ViewModel
{
	/// <summary>
	/// Right mouse button menu for folders in both trees. Ported from StartVista FileExplorerContextMenuViewModel.
	/// </summary>
	public static class FolderContextMenu
	{
		public static MenuFlyout Create(string fullPath, MainViewModel vm)
		{
			var menu = new MenuFlyout();

			var copyItem = new MenuFlyoutItem
			{
				Text = fullPath,
				Icon = new FontIcon { Glyph = "" } // Copy
			};
			ToolTipService.SetToolTip(copyItem, "Copy folder name to clipboard");
			copyItem.Click += (s, e) => vm.CopyPath(fullPath);
			menu.Items.Add(copyItem);

			var explorerItem = new MenuFlyoutItem
			{
				Text = "Open in Windows Explorer",
				Icon = new FontIcon { Glyph = "" }, // FileExplorer
				IsEnabled = Directory.Exists(fullPath)
			};
			explorerItem.Click += (s, e) => vm.OpenInExplorer(fullPath);
			menu.Items.Add(explorerItem);

			return menu;
		}
	}
}
