using Arranger.Model.Indexing;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;

namespace Arranger.View
{
	/// <summary>
	/// The popup of C: the selected file and every registration of it in the FileIndexer database.
	/// A ContentDialog closes on Escape by itself.
	/// </summary>
	public static class FileCheckDialog
	{
		public static ContentDialog Create(FileCheckResult result, XamlRoot xamlRoot, ElementTheme theme)
		{
			var body = new StackPanel { Spacing = 12 };
			body.Children.Add(CreateFileHeader(result));

			if (result.Registrations.Count == 0)
			{
				body.Children.Add(new TextBlock
				{
					Text = "No registrations found in the index.",
					FontWeight = FontWeights.SemiBold
				});
			}
			else
			{
				var list = new StackPanel { Spacing = 8 };
				int number = 0;
				foreach (FileRegistration registration in result.Registrations)
				{
					list.Children.Add(CreateRegistrationCard(++number, registration));
				}
				body.Children.Add(new ScrollViewer
				{
					Content = list,
					MaxHeight = 560,
					Padding = new Thickness(0, 0, 16, 0),
					HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
					VerticalScrollBarVisibility = ScrollBarVisibility.Auto
				});
			}

			var dialog = new ContentDialog
			{
				Title = result.Registrations.Count == 1 ? "1 registration" : result.Registrations.Count + " registrations",
				Content = body,
				CloseButtonText = "Close",
				DefaultButton = ContentDialogButton.Close,
				XamlRoot = xamlRoot,
				RequestedTheme = theme
			};
			// the default maximum (548) is too narrow for full paths
			dialog.Resources["ContentDialogMaxWidth"] = 1100.0;
			dialog.Resources["ContentDialogMaxHeight"] = 900.0;
			return dialog;
		}

		private static UIElement CreateFileHeader(FileCheckResult result)
		{
			var grid = CreateFieldGrid();
			AddField(grid, "File", result.FilePath, bold: true);
			AddField(grid, "Size", FormatSize(result.Size));
			AddField(grid, "Checksum", result.Checksum + "  (SHA-256 of the first 10 KB)");
			return grid;
		}

		private static UIElement CreateRegistrationCard(int number, FileRegistration registration)
		{
			var grid = CreateFieldGrid();
			AddField(grid, "#" + number, registration.FullPath, bold: true);
			AddField(grid, "Host", registration.HostName);
			AddField(grid, "Drive", registration.Drive);
			AddField(grid, "Size", FormatSize(registration.Size));
			AddField(grid, "Created", registration.Created.ToLocalTime().ToString("yyyy/MM/dd  HH:mm:ss"));
			AddField(grid, "File id", registration.FileId.ToString());
			AddField(grid, "On disk", DescribeDiskState(registration),
				bold: registration.DiskState == DiskState.Different,
				danger: registration.DiskState == DiskState.Different);

			return new Border
			{
				Child = grid,
				Padding = new Thickness(12, 8, 12, 8),
				CornerRadius = new CornerRadius(6),
				BorderThickness = new Thickness(1),
				BorderBrush = (Brush)Application.Current.Resources[
					registration.DiskState == DiskState.Different ? "DangerTextBrush" : "PaneBorderBrush"],
				Background = (Brush)Application.Current.Resources["PaneBackgroundBrush"]
			};
		}

		private static Grid CreateFieldGrid()
		{
			var grid = new Grid { ColumnSpacing = 12, RowSpacing = 2 };
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
			return grid;
		}

		private static string DescribeDiskState(FileRegistration registration)
		{
			switch (registration.DiskState)
			{
				case DiskState.Same:
					return "Same file (size and checksum match)";
				case DiskState.Different:
					return registration.DiskSize == registration.Size
						? "DIFFERENT FILE: same size, but the checksum differs. The index is out of date for this path"
						: "DIFFERENT FILE: now " + FormatSize(registration.DiskSize ?? 0) + ". The index is out of date for this path";
				case DiskState.Missing:
					return "Not found (removed, renamed, or the disk is not connected)";
				case DiskState.Unreadable:
					return "Exists but could not be read";
				default:
					return "Not checked (registered on another host)";
			}
		}

		private static void AddField(Grid grid, string label, string value, bool bold = false, bool danger = false)
		{
			int row = grid.RowDefinitions.Count;
			grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

			var labelBlock = new TextBlock
			{
				Text = label,
				Foreground = (Brush)Application.Current.Resources["SecondaryTextBrush"]
			};
			Grid.SetRow(labelBlock, row);
			grid.Children.Add(labelBlock);

			var valueBlock = new TextBlock
			{
				Text = value ?? string.Empty,
				IsTextSelectionEnabled = true,
				TextWrapping = TextWrapping.Wrap,
				FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
			};
			if (danger)
			{
				valueBlock.Foreground = (Brush)Application.Current.Resources["DangerTextBrush"];
			}
			Grid.SetRow(valueBlock, row);
			Grid.SetColumn(valueBlock, 1);
			grid.Children.Add(valueBlock);
		}

		private static string FormatSize(long bytes)
		{
			string[] units = { "bytes", "KB", "MB", "GB", "TB" };
			double value = bytes;
			int unit = 0;
			while (value >= 1024 && unit < units.Length - 1)
			{
				value /= 1024;
				unit++;
			}
			string friendly = unit == 0 ? string.Empty : value.ToString("0.##") + " " + units[unit] + "  ";
			return friendly + "(" + bytes.ToString("N0") + " bytes)";
		}
	}
}
