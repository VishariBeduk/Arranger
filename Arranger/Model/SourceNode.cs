using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace Arranger.Model
{
	/// <summary>
	/// Node of the source (left) tree: a folder or a file. Folder content is loaded when the node is expanded.
	/// </summary>
	public class SourceNode : ObservableObject
	{
		private SourceNode(string fullPath, bool isFolder, SourceNode parent)
		{
			FullPath = fullPath;
			IsFolder = isFolder;
			Parent = parent;
			Children = new ObservableCollection<SourceNode>();

			if (isFolder)
			{
				hasUnrealizedChildren = HasEntries(fullPath);
			}
			else
			{
				File = new FileInfo(fullPath);
			}
		}

		public static SourceNode CreateRoot(string folder)
		{
			var root = new SourceNode(folder, true, null);
			root.LoadChildren();
			root.IsExpanded = true;
			return root;
		}

		public string FullPath { get; }
		public bool IsFolder { get; }
		public SourceNode Parent { get; }
		public FileInfo File { get; }
		public ObservableCollection<SourceNode> Children { get; }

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

		/// <summary>
		/// Shown after the name of a file: the earliest of created and modified, with a four-digit year.
		/// (CreationTime alone is the date of the last copy, not of the file.)
		/// </summary>
		public string Details
		{
			get
			{
				if (File == null)
				{
					return string.Empty;
				}
				try
				{
					return FileDating.GetFileSystemDate(File).Date.ToString("yyyy/MM/dd HH:mm");
				}
				catch
				{
					return string.Empty;
				}
			}
		}

		public string Glyph
		{
			get
			{
				return IsFolder ? "" : ""; // Folder / Document (Segoe Fluent Icons)
			}
		}

		private bool hasUnrealizedChildren;
		public bool HasUnrealizedChildren
		{
			get => hasUnrealizedChildren;
			set => SetProperty(ref hasUnrealizedChildren, value);
		}

		private bool isExpanded;
		public bool IsExpanded
		{
			get => isExpanded;
			set => SetProperty(ref isExpanded, value);
		}

		private bool loaded;

		/// <summary>
		/// Fills Children with sub folders first, then files, both sorted by name.
		/// </summary>
		public void LoadChildren()
		{
			if (!IsFolder || loaded)
			{
				return;
			}
			loaded = true;

			try
			{
				var di = new DirectoryInfo(FullPath);
				foreach (DirectoryInfo sub in di.GetDirectories()
					.Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
					.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
				{
					Children.Add(new SourceNode(sub.FullName, true, this));
				}
				foreach (FileInfo fi in di.GetFiles()
					.Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
					.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
				{
					Children.Add(new SourceNode(fi.FullName, false, this));
				}
			}
			catch (Exception e)
			{
				Support.ErrorCollector.Instance.Write("Unable to read folder " + FullPath + Environment.NewLine + e.Message);
			}
			HasUnrealizedChildren = false;
		}

		/// <summary>
		/// Removes this node from its parent and returns the file node to select next
		/// (the following file, otherwise the previous one), or null.
		/// </summary>
		public SourceNode RemoveAndGetNext()
		{
			if (Parent == null)
			{
				return null;
			}

			var siblings = Parent.Children;
			int index = siblings.IndexOf(this);
			siblings.Remove(this);

			if (index < 0)
			{
				return null;
			}

			SourceNode next = siblings.Skip(index).FirstOrDefault(x => !x.IsFolder);
			if (next == null)
			{
				next = siblings.Take(index).LastOrDefault(x => !x.IsFolder);
			}
			return next;
		}

		private static bool HasEntries(string folder)
		{
			try
			{
				return Directory.EnumerateFileSystemEntries(folder).Any();
			}
			catch
			{
				return false;
			}
		}
	}
}
