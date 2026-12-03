using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Arranger.Model.Support
{
	public static class ClipboardSupport
	{
		/// <summary>
		/// The copied folder: plain text (a path), or a folder copied in Windows Explorer.
		/// </summary>
		public static async Task<string> GetFolderTextAsync()
		{
			try
			{
				DataPackageView content = Clipboard.GetContent();
				if (content.Contains(StandardDataFormats.Text))
				{
					string text = await content.GetTextAsync();
					return (text ?? string.Empty).Trim();
				}
				if (content.Contains(StandardDataFormats.StorageItems))
				{
					IReadOnlyList<IStorageItem> items = await content.GetStorageItemsAsync();
					if (items.Count > 0)
					{
						return items[0].Path;
					}
				}
			}
			catch (Exception e)
			{
				ErrorCollector.Instance.Write("Unable to read the clipboard" + Environment.NewLine + e.Message);
			}
			return string.Empty;
		}

		public static void SetText(string str)
		{
			if (!string.IsNullOrWhiteSpace(str))
			{
				var package = new DataPackage();
				package.SetText(str.Trim());
				Clipboard.SetContent(package);
				Clipboard.Flush(); // keep it after Arranger closes
			}
		}
	}
}
