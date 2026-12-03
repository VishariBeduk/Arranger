using Arranger.Model.Support;
using System;
using System.IO;

namespace Arranger.Model
{
	/// <summary>
	/// The M / R / D / F commands. Files never leave their disk.
	/// </summary>
	public static class FileOperations
	{
		public static string BuildTargetPath(string categoryFolder, int year, string fileName)
		{
			return Path.Combine(categoryFolder, year.ToString("0000"), fileName);
		}

		/// <summary>
		/// M: move into the (new) year folder. Refuses when the target exists.
		/// </summary>
		public static bool Move(string source, string target)
		{
			try
			{
				if (!CheckSameDisk(source, target))
				{
					return false;
				}
				if (File.Exists(target))
				{
					ErrorCollector.Instance.Write("Target already exists, use Replace (R): " + target);
					return false;
				}

				Directory.CreateDirectory(Path.GetDirectoryName(target));
				File.Move(source, target, false); // same volume: a rename, dates are kept
				return true;
			}
			catch (Exception e)
			{
				ErrorCollector.Instance.Write("Unable to move " + source + Environment.NewLine + e.Message);
				return false;
			}
		}

		/// <summary>
		/// R: the existing target goes to the Recycle Bin, then the source takes its place.
		/// </summary>
		public static bool Replace(string source, string target)
		{
			try
			{
				if (!CheckSameDisk(source, target))
				{
					return false;
				}
				if (!File.Exists(target))
				{
					ErrorCollector.Instance.Write("Nothing to replace, use Move (M): " + target);
					return false;
				}
				if (!RecycleBin.Send(target))
				{
					return false;
				}

				File.Move(source, target, false);
				return true;
			}
			catch (Exception e)
			{
				ErrorCollector.Instance.Write("Unable to replace " + target + Environment.NewLine + e.Message);
				return false;
			}
		}

		/// <summary>
		/// D: source file to the Recycle Bin.
		/// </summary>
		public static bool Delete(string source)
		{
			return RecycleBin.Send(source);
		}

		/// <summary>
		/// F: same as StartVista's ForkCommand, open the file with its associated application.
		/// </summary>
		public static void Fork(string source)
		{
			if (File.Exists(source))
			{
				SystemProcesses.LaunchFileWithAssociateApplication(source);
			}
		}

		private static bool CheckSameDisk(string source, string target)
		{
			string sourceRoot = Path.GetPathRoot(Path.GetFullPath(source));
			string targetRoot = Path.GetPathRoot(Path.GetFullPath(target));
			if (!string.Equals(sourceRoot, targetRoot, StringComparison.OrdinalIgnoreCase))
			{
				ErrorCollector.Instance.Write("Files are never moved to another disk: " + source + " -> " + target);
				return false;
			}
			return true;
		}
	}
}
