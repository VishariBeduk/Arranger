using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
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
		/// Rereads this folder and every loaded folder below it, after changes made outside the app.
		/// Nodes that still exist are kept, so their expansion state and the selection survive;
		/// vanished entries are removed and new ones inserted at their sorted position.
		/// </summary>
		public void Refresh()
		{
			if (!IsFolder)
			{
				return;
			}
			if (!loaded)
			{
				// not read yet: expanding it later reads the current content anyway
				HasUnrealizedChildren = HasEntries(FullPath);
				return;
			}

			DirectoryInfo[] folders;
			FileInfo[] files;
			try
			{
				var di = new DirectoryInfo(FullPath);
				folders = di.GetDirectories()
					.Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
					.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
					.ToArray();
				files = di.GetFiles()
					.Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
					.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
					.ToArray();
			}
			catch (Exception e)
			{
				Support.ErrorCollector.Instance.Write("Unable to read folder " + FullPath + Environment.NewLine + e.Message);
				return;
			}

			// Ordinal on purpose: a rename that only changes case must produce a node with the new name
			var existing = Children.ToDictionary(x => Key(x.FullPath, x.IsFolder), StringComparer.Ordinal);
			var wanted = folders.Select(x => GetOrCreate(existing, x.FullName, true))
				.Concat(files.Select(x => GetOrCreate(existing, x.FullName, false)))
				.ToList();

			var keep = new HashSet<SourceNode>(wanted);
			for (int i = Children.Count - 1; i >= 0; i--)
			{
				if (!keep.Contains(Children[i]))
				{
					Children.RemoveAt(i);
				}
			}
			for (int i = 0; i < wanted.Count; i++)
			{
				if (i < Children.Count && Children[i] == wanted[i])
				{
					continue;
				}
				Children.Remove(wanted[i]); // no-op for a new node
				Children.Insert(i, wanted[i]);
			}

			foreach (SourceNode child in Children)
			{
				if (child.IsFolder)
				{
					child.Refresh();
				}
				else
				{
					child.File.Refresh();
					child.OnPropertyChanged(nameof(Details));
				}
			}
		}

		private static string Key(string fullPath, bool isFolder)
		{
			return (isFolder ? "D|" : "F|") + fullPath;
		}

		private SourceNode GetOrCreate(Dictionary<string, SourceNode> existing, string fullPath, bool isFolder)
		{
			return existing.TryGetValue(Key(fullPath, isFolder), out SourceNode node)
				? node
				: new SourceNode(fullPath, isFolder, this);
		}

		/// <summary>
		/// True while this node is still part of the tree below root (not removed by a refresh or an operation).
		/// </summary>
		public bool IsAttachedTo(SourceNode root)
		{
			SourceNode node = this;
			while (node.Parent != null)
			{
				if (!node.Parent.Children.Contains(node))
				{
					return false;
				}
				node = node.Parent;
			}
			return node == root;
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
