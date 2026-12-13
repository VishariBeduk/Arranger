using Npgsql;
using System;
using System.Collections.Generic;
using System.IO;

namespace Arranger.Model.Indexing
{
	/// <summary>
	/// Read-only access to the PostgreSQL database filled by FileIndexer (C:\Repos\Main\FileIndexer).
	/// Uses the same connection string variable as FileIndexer.
	/// </summary>
	public static class FileIndexRepository
	{
		public const string ConnectionStringVariable = "FILEINDEXER_CONNECTION";

		// Served by the index IX_Indices_Checksum_Size (FileIndexer migration AddChecksumIndex).
		private const string FindQuery =
			"SELECT i.\"FileId\", d.\"HostName\", d.\"Drive\", l.\"Path\", i.\"Name\", e.\"Name\", i.\"Size\", i.\"Created\" " +
			"FROM \"Indices\" i " +
			"JOIN \"Locations\" l ON l.\"LocationId\" = i.\"LocationId\" " +
			"JOIN \"Drives\" d ON d.\"DriveId\" = l.\"ServerDriveId\" " +
			"JOIN \"Extensions\" e ON e.\"ExtensionId\" = i.\"ExtensionId\" " +
			"WHERE i.\"Checksum\" = @checksum AND i.\"Size\" = @size " +
			"ORDER BY d.\"HostName\", d.\"Drive\", l.\"Path\", i.\"Name\", e.\"Name\"";

		/// <summary>
		/// Calculates the checksum of the file and returns all its registrations. Blocking: call from a background thread.
		/// </summary>
		public static FileCheckResult Check(string filePath)
		{
			var file = new FileInfo(filePath);
			long size = file.Length;
			string checksum = FileChecksum.Calculate(filePath);
			IReadOnlyList<FileRegistration> registrations = Find(checksum, size);
			foreach (FileRegistration registration in registrations)
			{
				VerifyOnDisk(registration, checksum);
			}
			return new FileCheckResult(file.FullName, size, checksum, registrations);
		}

		/// <summary>
		/// The database only says what was at a path when it was indexed. For registrations of this computer,
		/// look at the file that is there now, so a different file is not reported as a copy.
		/// </summary>
		private static void VerifyOnDisk(FileRegistration registration, string checksum)
		{
			if (!string.Equals(registration.HostName, Environment.MachineName, StringComparison.OrdinalIgnoreCase))
			{
				registration.DiskState = DiskState.NotChecked;
				return;
			}
			try
			{
				var file = new FileInfo(registration.FullPath);
				if (!file.Exists)
				{
					registration.DiskState = DiskState.Missing;
					return;
				}
				registration.DiskSize = file.Length;
				registration.DiskState = file.Length == registration.Size
					&& FileChecksum.Calculate(file.FullName) == checksum
					? DiskState.Same
					: DiskState.Different;
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				registration.DiskState = DiskState.Unreadable;
			}
		}

		public static IReadOnlyList<FileRegistration> Find(string checksum, long size)
		{
			var result = new List<FileRegistration>();
			using (var connection = new NpgsqlConnection(GetConnectionString()))
			{
				connection.Open();
				using (var command = new NpgsqlCommand(FindQuery, connection))
				{
					command.Parameters.AddWithValue("checksum", checksum);
					command.Parameters.AddWithValue("size", size);
					using (NpgsqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							result.Add(new FileRegistration
							{
								FileId = reader.GetInt32(0),
								HostName = reader.GetString(1),
								Drive = reader.GetString(2),
								FolderPath = reader.GetString(3),
								Name = reader.GetString(4),
								Extension = reader.GetString(5),
								Size = reader.GetInt64(6),
								Created = reader.GetFieldValue<DateTimeOffset>(7)
							});
						}
					}
				}
			}
			return result;
		}

		private static string GetConnectionString()
		{
			// setx changes only the user environment, which a process started earlier does not see
			string connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable)
				?? Environment.GetEnvironmentVariable(ConnectionStringVariable, EnvironmentVariableTarget.User);
			if (string.IsNullOrWhiteSpace(connectionString))
			{
				throw new InvalidOperationException(
					"Environment variable " + ConnectionStringVariable + " is not set (the FileIndexer database connection string).");
			}
			return connectionString;
		}
	}
}
