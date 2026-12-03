using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Arranger.Model.Binary.PortableNetworkGraphics
{
	class PngFile : FileReader
	{
		private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

		public PngFile(FileInfo fi)
		{
			base.fileInfo = fi;
		}

		// -----------------------------------------------------------------------
		// Properties (nice formatted summary for the Properties pane)
		// -----------------------------------------------------------------------

		public override IList<RichText> GetPropertiesRich()
		{
			if (!buffered) Read();
			if (!ValidContent()) return new List<RichText>();

			RepositionAbsolute(0);
			var result = new List<RichText>();

			try
			{
				for (int i = 0; i < PngSignature.Length; i++)
				{
					if (ReadByte() != PngSignature[i])
					{
						result.Add(new RichText("Invalid PNG signature" + Environment.NewLine, Col.Red));
						return result;
					}
				}

				// Read IHDR first (it is always the first chunk)
				bool reading = true;
				while (reading)
				{
					UInt32 chunkLength = ReadLong();
					string chunkType = string.Empty
						+ (char)ReadByte()
						+ (char)ReadByte()
						+ (char)ReadByte()
						+ (char)ReadByte();

					ByteString data = chunkLength > 0 ? ReadByteString((int)chunkLength) : new ByteString();
					// skip CRC
					ReadByte(); ReadByte(); ReadByte(); ReadByte();

					switch (chunkType)
					{
						case "IHDR":
							AppendIHDRProperties(data, result);
							break;

						case "tEXt":
							AppendTextChunkProperties(data, result);
							break;

						case "zTXt":
							AppendZtxtProperties(data, result);
							break;

						case "iTXt":
							AppendItxtProperties(data, result);
							break;

						case "IDAT":
						case "IEND":
							reading = false;
							break;
					}

					if (chunkLength == 0 && chunkType.Equals("IEND", StringComparison.Ordinal))
						reading = false;
				}
			}
			catch (Exception ex)
			{
				result.Add(new RichText("Parse error: " + ex.Message + Environment.NewLine, Col.Red));
			}

			return result;
		}

		private static void AppendIHDRProperties(ByteString data, IList<RichText> result)
		{
			if (data.Length < 13) return;

			UInt32 width     = data.GetLong(0);
			UInt32 height    = data.GetLong(4);
			byte bitDepth    = data.GetByte(8);
			byte colorType   = data.GetByte(9);

			result.Add(new RichText("Image" + Environment.NewLine, Col.Green));
			AddProperty(result, "  Dimensions", string.Format("{0} × {1} px", width, height));
			AddProperty(result, "  Bit depth",  bitDepth.ToString());
			AddProperty(result, "  Color type", string.Format("{0} ({1})", colorType, ColorTypeName(colorType)));
			result.Add(new RichText(Environment.NewLine, Col.White));
		}

		private static void AppendTextChunkProperties(ByteString data, IList<RichText> result)
		{
			int nullPos = FindNull(data, 0);
			if (nullPos < 0) return;

			string keyword = AsciiString(data, 0, nullPos);
			string text    = Latin1String(data, nullPos + 1, data.Length - nullPos - 1);

			AppendKeywordBlock(keyword, text, result);
		}

		private static void AppendZtxtProperties(ByteString data, IList<RichText> result)
		{
			int nullPos = FindNull(data, 0);
			if (nullPos < 0 || nullPos + 2 > data.Length) return;

			string keyword     = AsciiString(data, 0, nullPos);
			int    payloadStart = nullPos + 2;
			string text        = DecompressDeflate(data, payloadStart);

			AppendKeywordBlock(keyword, text, result);
		}

		private static void AppendItxtProperties(ByteString data, IList<RichText> result)
		{
			int pos = FindNull(data, 0);
			if (pos < 0) return;

			string keyword = AsciiString(data, 0, pos);
			pos++;

			if (pos + 2 > data.Length) return;
			bool compressed = data.GetByte(pos) == 1;
			pos += 2;

			int langEnd = FindNull(data, pos);
			if (langEnd < 0) return;
			pos = langEnd + 1;

			int transEnd = FindNull(data, pos);
			if (transEnd < 0) return;
			pos = transEnd + 1;

			string text = compressed
				? DecompressDeflate(data, pos)
				: Utf8String(data, pos, data.Length - pos);

			AppendKeywordBlock(keyword, text, result);
		}

		// Displays a chunk keyword as a section header and formats its text content.
		// Key:value pairs ("Steps: 30, Sampler: DPM++ 2M SDE, ...") are each placed
		// on a separate line; plain tag lists are kept as-is.
		private static void AppendKeywordBlock(string keyword, string text, IList<RichText> result)
		{
			result.Add(new RichText(keyword + Environment.NewLine, Col.Green));

			// Split "Key: value, Key2: value2, ..." onto individual lines
			string[] parts = Regex.Split(text.Trim(), @",\s*(?=[A-Za-z][^,\n]*:)");
			foreach (string part in parts)
			{
				string trimmed = part.Trim();
				if (trimmed.Length == 0) continue;

				int colonIdx = trimmed.IndexOf(':', StringComparison.Ordinal);
				if (colonIdx > 0 && colonIdx < trimmed.Length - 1)
				{
					string key   = trimmed.Substring(0, colonIdx).Trim();
					string value = trimmed.Substring(colonIdx + 1).Trim();
					result.Add(new RichText("  " + key + ": ", Col.White));
					result.Add(new RichText(value + Environment.NewLine, Col.Cyan));
				}
				else
				{
					result.Add(new RichText("  " + trimmed + Environment.NewLine, Col.Cyan));
				}
			}
			result.Add(new RichText(Environment.NewLine, Col.White));
		}

		private static void AddProperty(IList<RichText> result, string label, string value)
		{
			result.Add(new RichText(string.Format("  {0,-16}", label + ":"), Col.White));
			result.Add(new RichText(value + Environment.NewLine, Col.Cyan));
		}

		public override IList<RichText> GetInterpretation()
		{
			IList<RichText> result = new List<RichText>();

			try
			{
				// Verify PNG signature
				for (int i = 0; i < PngSignature.Length; i++)
				{
					if (ReadByte() != PngSignature[i])
					{
						result.Add(new RichText("Invalid PNG signature" + Environment.NewLine, Col.Red));
						return result;
					}
				}
				result.Add(new RichText("PNG signature OK" + Environment.NewLine, Col.Green));

				bool reading = true;
				while (reading)
				{
					// Chunk layout: [uint32 length][4-byte ASCII type][N bytes data][4-byte CRC]
					UInt32 chunkLength = ReadLong();
					string chunkType = string.Empty
						+ (char)ReadByte()
						+ (char)ReadByte()
						+ (char)ReadByte()
						+ (char)ReadByte();

					result.Add(new RichText(
						string.Format("Chunk: {0}  ({1} bytes)" + Environment.NewLine, chunkType, chunkLength),
						Col.Green));

					ByteString data = chunkLength > 0 ? ReadByteString((int)chunkLength) : new ByteString();
					Reposition(4); // skip CRC

					switch (chunkType)
					{
						case "IHDR":
							InterpretIHDR(data, result);
							break;
						case "PLTE":
							result.Add(new RichText(
								string.Format("\t{0} palette entries" + Environment.NewLine, chunkLength / 3),
								Col.Blue));
							break;
						case "gAMA":
							InterpretGAMA(data, result);
							break;
						case "sRGB":
							InterpretSRGB(data, result);
							break;
						case "pHYs":
							InterpretPHYS(data, result);
							break;
						case "tIME":
							InterpretTIME(data, result);
							break;
						case "tEXt":
							InterpretTEXT(data, result);
							break;
						case "zTXt":
							InterpretZTXT(data, result);
							break;
						case "iTXt":
							InterpretITXT(data, result);
							break;
						case "cHRM":
							InterpretCHRM(data, result);
							break;
						case "IDAT":
							result.Add(new RichText("\tImage data (compressed)" + Environment.NewLine, Col.Gray));
							reading = false;
							break;
						case "IEND":
							result.Add(new RichText("\tEnd of PNG" + Environment.NewLine, Col.Green));
							reading = false;
							break;
						default:
							if (chunkLength > 0)
								data.GetRichTextDump(result, false);
							break;
					}

					result.Add(new RichText(Environment.NewLine, Col.White));
				}
			}
			catch (Exception ex)
			{
				result.Add(new RichText("Parse error: " + ex.Message + Environment.NewLine, Col.Red));
			}

			return result;
		}

		// -----------------------------------------------------------------------
		// Chunk interpreters
		// -----------------------------------------------------------------------

		private static void InterpretIHDR(ByteString data, IList<RichText> result)
		{
			if (data.Length < 13) return;

			UInt32 width  = data.GetLong(0);
			UInt32 height = data.GetLong(4);
			byte bitDepth    = data.GetByte(8);
			byte colorType   = data.GetByte(9);
			byte compression = data.GetByte(10);
			byte filter      = data.GetByte(11);
			byte interlace   = data.GetByte(12);

			var sb = new StringBuilder();
			sb.AppendLine(string.Format("\tWidth              = {0}", width));
			sb.AppendLine(string.Format("\tHeight             = {0}", height));
			sb.AppendLine(string.Format("\tBit depth          = {0}", bitDepth));
			sb.AppendLine(string.Format("\tColor type         = {0} ({1})", colorType, ColorTypeName(colorType)));
			sb.AppendLine(string.Format("\tCompression method = {0}", compression));
			sb.AppendLine(string.Format("\tFilter method      = {0}", filter));
			sb.AppendLine(string.Format("\tInterlace method   = {0} ({1})", interlace, interlace == 0 ? "None" : "Adam7"));
			result.Add(new RichText(sb.ToString(), Col.Blue));
		}

		private static string ColorTypeName(byte colorType)
		{
			switch (colorType)
			{
				case 0: return "Greyscale";
				case 2: return "Truecolour";
				case 3: return "Indexed-colour";
				case 4: return "Greyscale + Alpha";
				case 6: return "Truecolour + Alpha";
				default: return "Unknown";
			}
		}

		private static void InterpretGAMA(ByteString data, IList<RichText> result)
		{
			if (data.Length < 4) return;
			UInt32 gamma = data.GetLong(0);
			result.Add(new RichText(string.Format("\tGamma = {0:F5}" + Environment.NewLine, gamma / 100000.0), Col.Blue));
		}

		private static void InterpretSRGB(ByteString data, IList<RichText> result)
		{
			if (data.Length < 1) return;
			byte intent = data.GetByte(0);
			string[] names = { "Perceptual", "Relative colorimetric", "Saturation", "Absolute colorimetric" };
			string name = intent < names.Length ? names[intent] : "Unknown";
			result.Add(new RichText(string.Format("\tRendering intent = {0} ({1})" + Environment.NewLine, intent, name), Col.Blue));
		}

		private static void InterpretPHYS(ByteString data, IList<RichText> result)
		{
			if (data.Length < 9) return;
			UInt32 ppuX = data.GetLong(0);
			UInt32 ppuY = data.GetLong(4);
			byte unit = data.GetByte(8);
			string unitStr = unit == 1 ? "metre" : "unknown unit";
			result.Add(new RichText(
				string.Format("\tPixels per {2}: X = {0}, Y = {1}" + Environment.NewLine, ppuX, ppuY, unitStr),
				Col.Blue));
		}

		private static void InterpretTIME(ByteString data, IList<RichText> result)
		{
			if (data.Length < 7) return;
			int year   = data.GetShort(0);
			int month  = data.GetByte(2);
			int day    = data.GetByte(3);
			int hour   = data.GetByte(4);
			int minute = data.GetByte(5);
			int second = data.GetByte(6);
			result.Add(new RichText(
				string.Format("\tLast modified: {0:D4}-{1:D2}-{2:D2} {3:D2}:{4:D2}:{5:D2}" + Environment.NewLine,
					year, month, day, hour, minute, second),
				Col.Blue));
		}

		private static void InterpretTEXT(ByteString data, IList<RichText> result)
		{
			// keyword + 0x00 + text (Latin-1)
			int nullPos = FindNull(data, 0);
			if (nullPos < 0) return;

			string keyword = AsciiString(data, 0, nullPos);
			string text = Latin1String(data, nullPos + 1, data.Length - nullPos - 1);

			result.Add(new RichText("\t" + keyword + ":" + Environment.NewLine, Col.White));
			result.Add(new RichText("\t" + text + Environment.NewLine, Col.Cyan));
		}

		private static void InterpretZTXT(ByteString data, IList<RichText> result)
		{
			// keyword + 0x00 + compression_method(1) + deflate-compressed text
			int nullPos = FindNull(data, 0);
			if (nullPos < 0 || nullPos + 2 > data.Length) return;

			string keyword = AsciiString(data, 0, nullPos);
			int payloadStart = nullPos + 2; // skip null + compression method byte
			string text = DecompressDeflate(data, payloadStart);

			result.Add(new RichText("\t" + keyword + ":" + Environment.NewLine, Col.White));
			result.Add(new RichText("\t" + text + Environment.NewLine, Col.Cyan));
		}

		private static void InterpretITXT(ByteString data, IList<RichText> result)
		{
			// keyword + 0x00 + compression_flag(1) + compression_method(1) +
			// language_tag + 0x00 + translated_keyword + 0x00 + text (UTF-8)
			int pos = FindNull(data, 0);
			if (pos < 0) return;

			string keyword = AsciiString(data, 0, pos);
			pos++;

			if (pos + 2 > data.Length) return;
			bool compressed = data.GetByte(pos) == 1;
			pos += 2; // skip compression flag + method

			int langEnd = FindNull(data, pos);
			if (langEnd < 0) return;
			string language = AsciiString(data, pos, langEnd - pos);
			pos = langEnd + 1;

			int transEnd = FindNull(data, pos);
			if (transEnd < 0) return;
			pos = transEnd + 1;

			string text = compressed
				? DecompressDeflate(data, pos)
				: Utf8String(data, pos, data.Length - pos);

			string label = keyword + (language.Length > 0 ? " [" + language + "]" : string.Empty);
			result.Add(new RichText("\t" + label + ":" + Environment.NewLine, Col.White));
			result.Add(new RichText("\t" + text + Environment.NewLine, Col.Cyan));
		}

		private static void InterpretCHRM(ByteString data, IList<RichText> result)
		{
			if (data.Length < 32) return;
			string[] labels = { "White X", "White Y", "Red X", "Red Y", "Green X", "Green Y", "Blue X", "Blue Y" };
			var sb = new StringBuilder();
			for (int i = 0; i < 8; i++)
				sb.AppendLine(string.Format("\t{0,-8} = {1:F5}", labels[i], data.GetLong(i * 4) / 100000.0));
			result.Add(new RichText(sb.ToString(), Col.Blue));
		}

		// -----------------------------------------------------------------------
		// Helpers
		// -----------------------------------------------------------------------

		private static int FindNull(ByteString data, int start)
		{
			for (int i = start; i < data.Length; i++)
				if (data[i] == 0x00) return i;
			return -1;
		}

		private static string AsciiString(ByteString data, int start, int length)
		{
			var sb = new StringBuilder(length);
			for (int i = 0; i < length; i++)
				sb.Append((char)data[start + i]);
			return sb.ToString();
		}

		private static string Latin1String(ByteString data, int start, int length)
		{
			byte[] bytes = new byte[length];
			for (int i = 0; i < length; i++)
				bytes[i] = data[start + i];
			return Encoding.Latin1.GetString(bytes);
		}

		private static string Utf8String(ByteString data, int start, int length)
		{
			byte[] bytes = new byte[length];
			for (int i = 0; i < length; i++)
				bytes[i] = data[start + i];
			return Encoding.UTF8.GetString(bytes);
		}

		private static string DecompressDeflate(ByteString data, int start)
		{
			try
			{
				int length = data.Length - start;
				byte[] compressed = new byte[length];
				for (int i = 0; i < length; i++)
					compressed[i] = data[start + i];

				using (var ms = new MemoryStream(compressed))
				using (var deflate = new DeflateStream(ms, CompressionMode.Decompress))
				using (var sr = new StreamReader(deflate, Encoding.UTF8))
					return sr.ReadToEnd();
			}
			catch
			{
				return "(decompression failed)";
			}
		}
	}
}
