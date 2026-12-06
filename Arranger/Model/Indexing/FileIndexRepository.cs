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
			return new FileCheckResult(file.FullName, size, checksum, Find(checksum, size));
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
