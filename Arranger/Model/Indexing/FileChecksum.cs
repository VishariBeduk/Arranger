using System;
using System.IO;
using System.Security.Cryptography;

namespace Arranger.Model.Indexing
{
	/// <summary>
	/// The same checksum as FileIndexer (FileIndexer\Checksum.cs): SHA-256 of the first 10 KB,
	/// lowercase hex. Any change here must be made there too, or lookups stop matching.
	/// Two different files that share a header can collide, so compare the size as well.
	/// </summary>
	public static class FileChecksum
	{
		private const int MaxReadLength = 10 * 1024;

		public static string Calculate(string filePath)
		{
			using (var stream = new FileStream(
				filePath, FileMode.Open, FileAccess.Read,
				FileShare.ReadWrite | FileShare.Delete,
				bufferSize: 0, FileOptions.SequentialScan))
			{
				byte[] buffer = new byte[MaxReadLength];
				int read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
				return Convert.ToHexStringLower(SHA256.HashData(buffer.AsSpan(0, read)));
			}
		}
	}
}
