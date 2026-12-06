using System;
using System.Collections.Generic;
using System.IO;

namespace Arranger.Model.Indexing
{
	/// <summary>
	/// One row of the FileIndexer database: where a copy of a file was seen.
	/// </summary>
	public sealed class FileRegistration
	{
		public int FileId { get; set; }
		public string HostName { get; set; }
		public string Drive { get; set; }
		/// <summary>Full folder path as registered, including the drive letter at that time.</summary>
		public string FolderPath { get; set; }
		/// <summary>File name without extension.</summary>
		public string Name { get; set; }
		/// <summary>Lowercase extension with the leading dot, empty if none.</summary>
		public string Extension { get; set; }
		public long Size { get; set; }
		public DateTimeOffset Created { get; set; }

		public string FullPath => Path.Combine(FolderPath ?? string.Empty, (Name ?? string.Empty) + (Extension ?? string.Empty));
	}

	/// <summary>
	/// The result of checking a local file against the FileIndexer database.
	/// </summary>
	public sealed class FileCheckResult
	{
		public FileCheckResult(string filePath, long size, string checksum, IReadOnlyList<FileRegistration> registrations)
		{
			FilePath = filePath;
			Size = size;
			Checksum = checksum;
			Registrations = registrations;
		}

		public string FilePath { get; }
		public long Size { get; }
		public string Checksum { get; }
		public IReadOnlyList<FileRegistration> Registrations { get; }
	}
}
