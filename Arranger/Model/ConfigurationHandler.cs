using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Arranger.Model
{
	/// <summary>
	/// Reads the destination structure from C:\Home\Arranger.json (same home folder convention as StartVista).
	/// </summary>
	public class ConfigurationHandler
	{
		private static volatile ConfigurationHandler instance;
		private static readonly object syncRoot = new Object();

		public readonly static string HomeFolder = @"C:\Home";

		public static string ConfigurationFile
		{
			get
			{
				return Path.Combine(HomeFolder, "Arranger.json");
			}
		}

		public static ConfigurationHandler Instance
		{
			get
			{
				if (instance == null)
				{
					lock (syncRoot)
					{
						if (instance == null)
						{
							instance = new ConfigurationHandler();
						}
					}
				}

				return instance;
			}
		}

		private ConfigurationHandler()
		{
			Reload();
		}

		public ArrangerConfiguration Configuration { get; private set; }

		/// <summary>
		/// True when the file did not exist and an example was written.
		/// </summary>
		public bool CreatedExample { get; private set; }

		private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true,
			ReadCommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true,
			WriteIndented = true
		};

		public void Reload()
		{
			CreatedExample = false;
			try
			{
				if (!File.Exists(ConfigurationFile))
				{
					Directory.CreateDirectory(HomeFolder);
					Configuration = CreateExample();
					File.WriteAllText(ConfigurationFile, JsonSerializer.Serialize(Configuration, jsonOptions));
					CreatedExample = true;
					return;
				}

				string json = File.ReadAllText(ConfigurationFile);
				Configuration = JsonSerializer.Deserialize<ArrangerConfiguration>(json, jsonOptions) ?? new ArrangerConfiguration();
				Clean(Configuration.Folders);
			}
			catch (Exception e)
			{
				Configuration = new ArrangerConfiguration();
				Support.ErrorCollector.Instance.Write("Unable to read " + ConfigurationFile + Environment.NewLine + e.Message);
			}
		}

		/// <summary>
		/// Drops entries without a usable name, so a typo in the file does not break the tree.
		/// </summary>
		private static void Clean(List<ConfigurationFolder> folders)
		{
			if (folders == null)
			{
				return;
			}

			folders.RemoveAll(x => x == null
				|| string.IsNullOrWhiteSpace(x.Name)
				|| x.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0);

			foreach (ConfigurationFolder folder in folders)
			{
				folder.Name = folder.Name.Trim();
				if (folder.Children == null)
				{
					folder.Children = new List<ConfigurationFolder>();
				}
				Clean(folder.Children);
			}
		}

		private static ArrangerConfiguration CreateExample()
		{
			return new ArrangerConfiguration
			{
				Folders = new List<ConfigurationFolder>
				{
					Folder("Photos", Folder("Family"), Folder("Travel")),
					Folder("Documents", Folder("Invoices"), Folder("Letters")),
					Folder("Music")
				}
			};
		}

		private static ConfigurationFolder Folder(string name, params ConfigurationFolder[] children)
		{
			return new ConfigurationFolder { Name = name, Children = children.ToList() };
		}
	}
}
