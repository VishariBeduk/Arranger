using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Arranger.Model
{
	/// <summary>
	/// Node of the destination (right) tree below &lt;disk&gt;:\Structured.
	/// Merges the configured folders (which may not exist yet) with the folders that already exist on disk.
	/// </summary>
	public class DestinationNode : ObservableObject
	{
		private const int MaxDepth = 12;

		private DestinationNode(string fullPath, DestinationNode parent, bool isConfigured)
		{
			FullPath = fullPath;
			Parent = parent;
			IsConfigured = isConfigured;
			Children = new ObservableCollection<DestinationNode>();
			exists = Directory.Exists(fullPath);
		}

		public static DestinationNode CreateRoot(string structuredRoot, ArrangerConfiguration configuration)
		{
			var root = new DestinationNode(structuredRoot, null, true);
			root.Build(configuration?.Folders ?? new List<ConfigurationFolder>(), 0);
			root.IsExpanded = true;
			return root;
		}

		public string FullPath { get; }
		public DestinationNode Parent { get; }
		public ObservableCollection<DestinationNode> Children { get; }

		/// <summary>
		/// True for folders defined in Arranger.json (and the root).
		/// </summary>
		public bool IsConfigured { get; }

		/// <summary>
		/// A configured folder without configured sub folders: files are arranged here, per year.
		/// </summary>
		public bool IsCategory { get; private set; }

		public bool IsYearFolder
		{
			get
			{
				return Parent != null && Parent.IsCategory && TryGetYear(Name, out _);
			}
		}

		public string Name
		{
			get
			{
				if (Parent == null)
				{
					return FullPath;
				}
				return Path.GetFileName(FullPath);
			}
		}

		public string Glyph
		{
			get
			{
				if (IsCategory)
				{
					return ""; // Tag
				}
				if (IsYearFolder)
				{
					return ""; // Calendar
				}
				return ""; // Folder
			}
		}

		private bool exists;
		public bool Exists
		{
			get => exists;
			private set
			{
				if (SetProperty(ref exists, value))
				{
					OnPropertyChanged(nameof(Opacity));
				}
			}
		}

		/// <summary>
		/// Configured folders that do not exist yet are shown dimmed.
		/// </summary>
		public double Opacity
		{
			get
			{
				return exists ? 1.0 : 0.45;
			}
		}

		private bool isExpanded;
		public bool IsExpanded
		{
			get => isExpanded;
			set => SetProperty(ref isExpanded, value);
		}

		/// <summary>
		/// The category this node belongs to: itself, or the parent of a year folder. Null when not part of a category.
		/// </summary>
		public DestinationNode Category
		{
			get
			{
				if (IsCategory)
				{
					return this;
				}
				if (IsYearFolder)
				{
					return Parent;
				}
				return null;
			}
		}

		private void Build(List<ConfigurationFolder> configured, int depth)
		{
			if (depth > MaxDepth)
			{
				return;
			}

			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (ConfigurationFolder folder in configured)
			{
				if (!seen.Add(folder.Name))
				{
					continue; // duplicate in the configuration
				}
				var child = new DestinationNode(Path.Combine(FullPath, folder.Name), this, true);
				child.IsCategory = folder.Children == null || folder.Children.Count == 0;
				Children.Add(child);
				child.Build(folder.Children ?? new List<ConfigurationFolder>(), depth + 1);
			}

			// Folders that exist on disk but are not configured (year folders, or older structure)
			if (exists)
			{
				try
				{
					foreach (DirectoryInfo di in new DirectoryInfo(FullPath).GetDirectories()
						.Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
						.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
					{
						if (seen.Add(di.Name))
						{
							var child = new DestinationNode(di.FullName, this, false);
							Children.Add(child);
							child.Build(new List<ConfigurationFolder>(), depth + 1);
						}
					}
				}
				catch (Exception e)
				{
					Support.ErrorCollector.Instance.Write("Unable to read folder " + FullPath + Environment.NewLine + e.Message);
				}
			}
		}

		/// <summary>
		/// Called after a file was moved into &lt;category&gt;\&lt;year&gt;: marks the path as existing and adds the year node when new.
		/// </summary>
		public void RegisterYearFolder(int year)
		{
			if (!IsCategory)
			{
				return;
			}

			for (DestinationNode n = this; n != null; n = n.Parent)
			{
				n.Exists = Directory.Exists(n.FullPath);
			}

			string name = year.ToString(CultureInfo.InvariantCulture);
			if (Children.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
			{
				return;
			}

			var yearNode = new DestinationNode(Path.Combine(FullPath, name), this, false);

			// keep the year folders in order
			int index = 0;
			while (index < Children.Count && string.Compare(Children[index].Name, name, StringComparison.OrdinalIgnoreCase) < 0)
			{
				index++;
			}
			Children.Insert(index, yearNode);
		}

		private static bool TryGetYear(string name, out int year)
		{
			year = 0;
			return name != null
				&& name.Length == 4
				&& int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out year)
				&& year > 1900
				&& year < 2200;
		}
	}
}
