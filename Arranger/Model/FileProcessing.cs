using Arranger.Model.Binary;
using Arranger.Model.Binary.Formats;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Arranger.Model
{
	public class FileProcessing
	{
		private FileInfo fileInfo;
		private FileReader fileReader;
		private BinaryFileParser binaryFileParser;

		public FileProcessing(FileInfo fi)
		{
			fileInfo = fi;

			if (fileInfo.Extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || fileInfo.Extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.LossyCompressedImage.JpegFile(fi);
			}
			else if (fileInfo.Extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.PortableNetworkGraphics.PngFile(fi);
			}
			else if (fileInfo.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)
				|| fileInfo.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase)
				|| fileInfo.Extension.Equals(".ocx", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = null; // new Binary.PortableExecutableCommonObject.PortableExecutable(fi);
				binaryFileParser = new PortableExecutable(fi);
			}
			else if (fileInfo.Extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.LossyCompressedMusic.MpegFile(fi);
			}
			else if (fileInfo.Extension.Equals(".cr2", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.TaggedImageFileFormat.CanonCameraRaw(fi);
			}
			else if (fileInfo.Extension.Equals(".nef", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.TaggedImageFileFormat.NikonCameraRaw(fi);
			}
			else if (fileInfo.Extension.Equals(".tif", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = new Binary.TaggedImageFileFormat.TiffFile(fi);
			}
			else if (fileInfo.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = null;
				binaryFileParser = new ShellLinkFile(fi);
			}
			else if (fileInfo.Extension.Equals(".msg", StringComparison.OrdinalIgnoreCase))
			{
				BinaryParserAvailable = true;
				fileReader = null;
				binaryFileParser = new OutlookMessage(fi);
			}
			else
			{
				BinaryParserAvailable = false;
				fileReader = new FileReader(fileInfo);
			}
		}

		public bool IsTextFile
		{
			get
			{
				return FileExtensions.IsTextFile(fileInfo.Extension);
			}
		}

		public bool IsImageFile
		{
			get
			{
				return FileExtensions.IsImageFile(fileInfo.Extension);
			}
		}

		public bool BinaryParserAvailable { get; set; }

		public bool ValidContent
		{
			get
			{
				return (fileReader != null ? fileReader.ValidContent() : binaryFileParser.ValidContent());
			}
		}

		public string GetTextContent()
		{
			string content = string.Empty;
			if (IsTextFile)
			{
				content = GetFullTextContent();
			}
			else
			{
				content = (fileReader != null ? fileReader.GetExtractedText() : binaryFileParser.GetExtractedText());
			}

			return content;
		}

		public string GetFullTextContent()
		{
			string content = string.Empty;
			try
			{
				using (StreamReader sr = new StreamReader(fileInfo.FullName))
				{
					content = sr.ReadToEnd();
				}
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write("Unable to read file " + fileInfo.FullName + Environment.NewLine + e.Message);
			}
			return content;
		}

		/// <summary>
		/// Loads the image into memory first, so the file is not kept open (it may be moved right after previewing).
		/// Must be called on the UI thread (WinUI BitmapImage).
		/// </summary>
		public BitmapImage GetImageContent()
		{
			var src = new BitmapImage();
			try
			{
				var memory = new MemoryStream(File.ReadAllBytes(fileInfo.FullName));
				src.SetSource(memory.AsRandomAccessStream());
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write("Unable to read file " + fileInfo.FullName + Environment.NewLine + e.Message);
			}
			return src;
		}

		public string GetProperties()
		{
			var sb = new StringBuilder();
			sb.AppendLine("Full name = " + fileInfo.FullName);
			sb.AppendLine("Directory = " + fileInfo.DirectoryName);
			sb.AppendLine("File name = " + fileInfo.Name.Replace(fileInfo.Extension, string.Empty));
			sb.AppendLine("Extension = " + fileInfo.Extension.Replace(".", string.Empty));
			sb.AppendLine("Size = " + fileInfo.Length);
			sb.AppendLine("CreationTime = " + fileInfo.CreationTime.ToString("yyyy/MM/dd HH:mm:ss"));
			sb.AppendLine("LastWriteTime = " + fileInfo.LastWriteTime.ToString("yyyy/MM/dd HH:mm:ss"));
			sb.AppendLine("Attributes = " + fileInfo.Attributes.ToString());

			return sb.ToString();
		}

		public IList<Binary.RichText> GetRichProperties()
		{
			var result = new List<Binary.RichText>();

			// Basic file metadata
			result.Add(new Binary.RichText("File" + Environment.NewLine, Binary.Col.Green));
			AddProp(result, "  Name",        fileInfo.Name.Replace(fileInfo.Extension, string.Empty));
			AddProp(result, "  Extension",   fileInfo.Extension.Replace(".", string.Empty));
			AddProp(result, "  Directory",   fileInfo.DirectoryName);
			AddProp(result, "  Size",        fileInfo.Length.ToString("N0") + " bytes");
			AddProp(result, "  Created",     fileInfo.CreationTime.ToString("yyyy/MM/dd  HH:mm:ss"));
			AddProp(result, "  Modified",    fileInfo.LastWriteTime.ToString("yyyy/MM/dd  HH:mm:ss"));
			AddProp(result, "  Attributes",  fileInfo.Attributes.ToString());
			result.Add(new Binary.RichText(Environment.NewLine, Binary.Col.White));

			// Format-specific properties from the binary parser
			if (fileReader != null)
			{
				IList<Binary.RichText> specific = fileReader.GetPropertiesRich();
				if (specific != null)
				{
					foreach (Binary.RichText r in specific)
						result.Add(r);
				}
			}

			return result;
		}

		private static void AddProp(IList<Binary.RichText> result, string label, string value)
		{
			result.Add(new Binary.RichText(string.Format("{0,-16}: ", label), Binary.Col.White));
			result.Add(new Binary.RichText(value + Environment.NewLine, Binary.Col.Cyan));
		}

		/// <summary>
		/// Remove this and use same method in BinaryFileParser instead
		/// </summary>
		/// <returns></returns>
		public List<string> GetBinaryDump()
		{
			const int maxSize = 1024 * 64;

			var dump = new List<string>();

			// using (BinaryReader <-- gives exceptions
			try
			{
				using (FileStream fs = new FileStream(fileInfo.FullName, FileMode.Open, FileAccess.Read))
				{
					using (BinaryReader binReader = new BinaryReader(fs))
					{
						long size = fileInfo.Length;
						bool finished = true;
						if (size > maxSize)
						{
							size = maxSize;
							finished = false;
						}

						byte[] buffer = new byte[size];
						int count = binReader.Read(buffer, 0, (int)size);

						const int linelength = 32;
						int last = (int)size / linelength;
						for (int j = 0; j < last; j++)
						{
							int pos = j * linelength;
							var line = new StringBuilder();

							line.Append(string.Format("{0:X8}  ", pos));

							for (int i = 0; i < linelength; i++)
							{
								line.Append(string.Format("{0:X2}", buffer[i + pos]));
							}

							line.Append("  ");

							for (int i = 0; i < linelength; i++)
							{
								byte c = buffer[i + pos];
								if (c < 0x20 || c > 0x7E)
								{
									line.Append(".");
								}
								else
								{
									char ch = (char)c;
									line.Append(string.Format("{0}", ch));
								}
							}

							dump.Add(line.ToString());
						}
						if (finished)
						{
							int remainder = (int)size % linelength;
							if (remainder > 0)
							{
								int pos = last * linelength;
								var line = new StringBuilder();

								line.Append(string.Format("{0:X8}  ", pos));

								for (int i = 0; i < linelength; i++)
								{
									if (i < remainder)
									{
										line.Append(string.Format("{0:X2}", buffer[i + pos]));
									}
									else
									{
										line.Append("  ");
									}
								}

								line.Append("  ");

								for (int i = 0; i < remainder; i++)
								{
									byte c = buffer[i + pos];
									if (c < 0x20 || c > 0x7E)
									{
										line.Append(".");
									}
									else
									{
										char ch = (char)c;
										line.Append(string.Format("{0}", ch));
									}
								}

								dump.Add(line.ToString());
							}
						}
						else
						{
							dump.Add("  dump break ..." + Environment.NewLine);
						}
					}
				}
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write("Unable to read file " + fileInfo.FullName + Environment.NewLine + e.Message);
			}

			return dump;
		}

		public IList<RichText> GetInterpretation()
		{
			return BinaryParserAvailable ? (fileReader != null ? fileReader.GetInterpretation() : binaryFileParser.GetInterpretation()) : null;
		}

		public string GetDump()
		{
			return BinaryParserAvailable ? (fileReader != null ? fileReader.GetDump() : binaryFileParser.GetDump()) : null;
		}

		public string SuggestName()
		{
			if (BinaryParserAvailable && fileReader != null)
			{
				if (ValidContent)
				{
					return fileReader.SuggestName();
				}
			}
			return string.Empty;
		}
	}
}
