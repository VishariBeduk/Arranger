using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;

namespace Arranger.Model
{
	/// <summary>
	/// The date a file was originally created, which decides its year folder.
	/// </summary>
	public class OriginalDate
	{
		public DateTime Date { get; set; }
		public string Source { get; set; }

		public int Year
		{
			get
			{
				return Date.Year;
			}
		}
	}

	public static class FileDating
	{
		private const string DateTakenProperty = "System.Photo.DateTaken";

		private static readonly HashSet<string> photoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".jpg", ".jpeg", ".tif", ".tiff", ".cr2", ".nef", ".rw2", ".orf", ".dng", ".heic", ".png"
		};

		/// <summary>
		/// Photos: EXIF 'date taken' when present (read through the Windows property system).
		/// Otherwise the earliest of CreationTime and LastWriteTime, since copying a file resets its CreationTime.
		/// </summary>
		public static async Task<OriginalDate> GetOriginalDateAsync(FileInfo fi)
		{
			if (photoExtensions.Contains(fi.Extension))
			{
				DateTime? taken = await GetDateTakenAsync(fi.FullName);
				if (taken.HasValue)
				{
					return new OriginalDate { Date = taken.Value, Source = "EXIF date taken" };
				}
			}

			fi.Refresh();
			return GetFileSystemDate(fi);
		}

		/// <summary>
		/// The earliest of CreationTime and LastWriteTime. A copied file gets a new CreationTime
		/// but keeps its LastWriteTime, which is also the date Windows Explorer shows.
		/// </summary>
		public static OriginalDate GetFileSystemDate(FileInfo fi)
		{
			DateTime created = fi.CreationTime;
			DateTime modified = fi.LastWriteTime;
			if (modified < created)
			{
				return new OriginalDate { Date = modified, Source = "modified (earlier than created)" };
			}
			return new OriginalDate { Date = created, Source = "created" };
		}

		private static async Task<DateTime?> GetDateTakenAsync(string path)
		{
			try
			{
				StorageFile file = await StorageFile.GetFileFromPathAsync(path);
				IDictionary<string, object> props = await file.Properties.RetrievePropertiesAsync(new[] { DateTakenProperty });
				if (props.TryGetValue(DateTakenProperty, out object value) && value is DateTimeOffset dto)
				{
					DateTime local = dto.LocalDateTime;
					if (local.Year > 1900 && local <= DateTime.Now.AddDays(1))
					{
						return local;
					}
				}
			}
			catch
			{
				// no readable metadata: fall back to the file system dates
			}
			return null;
		}
	}
}
