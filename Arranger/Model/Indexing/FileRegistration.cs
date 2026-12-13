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

		/// <summary>What is at <see cref="FullPath"/> now, checked on this computer during the check.</summary>
		public DiskState DiskState { get; set; } = DiskState.NotChecked;

		/// <summary>Size of the file at <see cref="FullPath"/> now, when it exists on this computer.</summary>
		public long? DiskSize { get; set; }
	}

	/// <summary>
	/// The index is a snapshot: the file at a registered path may have been replaced or removed since,
	/// or the path may now belong to another disk that got the same drive letter.
	/// </summary>
	public enum DiskState
	{
		/// <summary>Registered on another host: cannot be checked from here.</summary>
		NotChecked,
		/// <summary>The file exists with the same size and checksum.</summary>
		Same,
		/// <summary>The file exists but its size or checksum differs: the registration is not this file (any more).</summary>
		Different,
		/// <summary>No file at that path (removed, renamed, or the disk is not connected).</summary>
		Missing,
		/// <summary>The file exists but could not be read.</summary>
		Unreadable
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
