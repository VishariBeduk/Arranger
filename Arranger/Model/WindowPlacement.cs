using System;
using System.IO;
using System.Text.Json;

namespace Arranger.Model
{
	/// <summary>
	/// Size and position of the main window, kept in C:\Home\Arranger.window.json
	/// (separate from Arranger.json, which is edited by hand and never rewritten).
	/// Values are in physical pixels, as used by AppWindow.
	/// </summary>
	public class WindowPlacement
	{
		public int X { get; set; }
		public int Y { get; set; }
		public int Width { get; set; }
		public int Height { get; set; }
		public bool IsMaximized { get; set; }

		public static string PlacementFile
		{
			get
			{
				return Path.Combine(ConfigurationHandler.HomeFolder, "Arranger.window.json");
			}
		}

		private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true,
			WriteIndented = true
		};

		/// <summary>
		/// Returns null when there is no usable stored placement.
		/// </summary>
		public static WindowPlacement Load()
		{
			try
			{
				if (!File.Exists(PlacementFile))
				{
					return null;
				}

				WindowPlacement placement = JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(PlacementFile), jsonOptions);
				return placement != null && placement.Width >= 200 && placement.Height >= 150 ? placement : null;
			}
			catch (Exception)
			{
				// A damaged file just means the default size is used
				return null;
			}
		}

		public void Save()
		{
			try
			{
				Directory.CreateDirectory(ConfigurationHandler.HomeFolder);
				File.WriteAllText(PlacementFile, JsonSerializer.Serialize(this, jsonOptions));
			}
			catch (Exception)
			{
				// The window is closing: there is nowhere left to show the error
			}
		}
	}
}
