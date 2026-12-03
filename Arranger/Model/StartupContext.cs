using System;
using System.IO;

namespace Arranger.Model
{
	/// <summary>
	/// The folders the app works on, derived from the folder path the user copied to the clipboard before starting.
	/// </summary>
	public class StartupContext
	{
		public const string StructuredFolderName = "Structured";

		public string SourceFolder { get; private set; }
		public string DiskRoot { get; private set; }
		public string StructuredRoot { get; private set; }

		/// <summary>
		/// Returns null and an error message when the clipboard text is not usable.
		/// </summary>
		public static StartupContext Create(string clipboardText, out string error)
		{
			error = null;
			string path = (clipboardText ?? string.Empty).Trim().Trim('"').Trim();

			if (string.IsNullOrEmpty(path))
			{
				error = "The clipboard holds no folder." + Environment.NewLine + Environment.NewLine +
					"Copy the path of the folder to arrange (e.g. D:\\Downloads\\Chaos) before starting Arranger.";
				return null;
			}

			if (!Directory.Exists(path))
			{
				error = "The clipboard text is not an existing folder:" + Environment.NewLine + Environment.NewLine + path;
				return null;
			}

			path = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
			string root = Path.GetPathRoot(path);
			if (string.IsNullOrEmpty(root))
			{
				error = "Unable to determine the disk of folder " + path;
				return null;
			}

			string structured = Path.Combine(root, StructuredFolderName);
			if (!Directory.Exists(structured))
			{
				error = "Folder " + structured + " does not exist." + Environment.NewLine + Environment.NewLine +
					"Create the folder '" + StructuredFolderName + "' in the root of disk " + root + " first.";
				return null;
			}

			if (path.Equals(structured, StringComparison.OrdinalIgnoreCase)
				|| path.StartsWith(structured + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			{
				error = "The source folder lies inside " + structured + "." + Environment.NewLine + Environment.NewLine +
					"Copy a folder outside the structured folder.";
				return null;
			}

			if (path.Length <= root.TrimEnd(Path.DirectorySeparatorChar).Length)
			{
				error = "The root of a disk cannot be the source folder: " + path;
				return null;
			}

			return new StartupContext
			{
				SourceFolder = path,
				DiskRoot = root,
				StructuredRoot = structured
			};
		}
	}
}
