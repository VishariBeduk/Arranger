using Arranger.Model.Support;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Arranger.Model.Binary.LossyCompressedImage
{
	class ExchangeableImageFileFormat
	{

		public static IList<RichText> Interpret(ByteString Data)
		{
			int lastPositionRead = 0;

			IList<RichText> result = new List<RichText>();
			string mess = string.Empty;

			int pos = 0;
			ByteString tag = Data.GetByteString(pos, 4);
			if (tag.Equals("Exif"))
			{
				try
				{
					result.Add(new RichText("Exif header found" + Environment.NewLine, Col.Red));
					pos += 4;

					UInt16 zeros = Data.GetShort(pos);
					pos += 2;
					if (zeros == 0x0000)
						result.Add(new RichText("Zeros found" + Environment.NewLine, Col.Blue));
					else
						result.Add(new RichText("No zeros found" + Environment.NewLine, Col.Red));

					int basePos = pos;

					UInt16 endianess = Data.GetShort(pos);
					pos += 2;
					string t = string.Empty;
					if (endianess == 0x4D4D)	// MM
					{
						Data.SetBigEndian();
						t = "Big endian";
					}
					else if (endianess == 0x4949)	// II
					{
						Data.SetLittleEndian();
						t = "Little endian";
					}
					else
					{
						t = string.Format("Unknown endianess {0:X4}", endianess);
					}
					result.Add(new RichText(t + Environment.NewLine, Col.Blue));

					UInt16 f = Data.GetShort(pos);
					pos += 2;
					if (f == 0x002A)
						result.Add(new RichText("Fixed value 002A found" + Environment.NewLine, Col.Blue));
					else
						result.Add(new RichText(string.Format("Wrong fixed value {0:X4}", f) + Environment.NewLine, Col.Red));

					UInt32 offset = Data.GetLong(pos);
					pos += 4;
					result.Add(new RichText(string.Format("Offset = {0:X8}", offset) + Environment.NewLine, Col.Blue));

					int newPos = 0;

					pos = InterpretIDF(Data, result, pos, basePos, ref newPos, ref lastPositionRead);

					UInt32 yetAnotherOffset = Data.GetLong(pos);
					pos += 4;
					result.Add(new RichText(string.Format("Offset = {0:X8}", yetAnotherOffset) + Environment.NewLine, Col.Blue));

					if (newPos > 0)
					{
						pos = newPos + 6;
					}

					//	--------------------------------------------------------------------------------------------
					// Dump = Makernote
					if ((int)yetAnotherOffset > pos)
					{
						pos = InterpretIDF(Data, result, pos, basePos, ref newPos, ref lastPositionRead);

						if (lastPositionRead > pos)
						{
							//ByteString alreadyRead = Data.GetByteString(pos, (lastPositionRead - pos));
							//result.Add(new RichText(Environment.NewLine + "Already read: " + alreadyRead.GetExtractedText() + Environment.NewLine, Col.Red));
							pos = lastPositionRead;
						}

						//ByteString UnknownPart = Data.GetByteString(pos, 84);
						//result.Add(new RichText("Unknown part of 84 bytes " + Environment.NewLine, Col.Green));
						//UnknownPart.GetRichTextDump(result);
						//pos += 84;

						result.Add(new RichText(string.Format("Last position read = {0}, total length of IDF = {1}", lastPositionRead, Data.Length) + Environment.NewLine, Col.Green));

						result.Add(new RichText("Start of maker note dump <<" + Environment.NewLine, Col.Red));
						int len = (Data.Length - pos).LimitedOn(2048);
						ByteString rest = new ByteString(len);
						for (int i = 0; i < len; i++)
						{
							rest[i] = Data[pos + i];
						}
						rest.GetRichTextDump(result);
						result.Add(new RichText(Environment.NewLine + ">> end of unknown dump" + Environment.NewLine, Col.Red));
					}
				}
				catch (Exception e)
				{
					result.Add(new RichText("--> Exception catched:" + e.Message + Environment.NewLine, Col.Red));
				}
			}

			return result;
		}

		private static int InterpretIDF(ByteString Data, IList<RichText> result, int pos, int basePos, ref int newPos, ref int lastPositionRead)
		{
			UInt16 count = Data.GetShort(pos);
			pos += 2;
			result.Add(new RichText(string.Format("Count = {0:X4}", count) + Environment.NewLine, Col.Blue));

			result.Add(new RichText(string.Format("IDF Array: Tag, Type, Count, Offset") + Environment.NewLine, Col.Green));
			for (int j = 0; j < count; j++)
			{
				UInt16 idfTag = Data.GetShort(pos);
				pos += 2;
				UInt16 idfType = Data.GetShort(pos);
				pos += 2;
				UInt32 idfCount = Data.GetLong(pos);
				pos += 4;
				UInt32 idfOffset = Data.GetLong(pos);
				pos += 4;
				result.Add(new RichText(string.Format("\t[{0:X2}] {1:X4}, {2:X4}, {3:X8}, {4:X8}", j, idfTag, idfType, idfCount, idfOffset) + Environment.NewLine, Col.Gray));

				string more = "\t\t" + ExifTags.GetDescription(idfTag) + " = ";
				switch (idfType)
				{
					case 0x0001: // BYTE
					case 0x0007: // UNDEFINED An 8-bit byte that may contain anything, depending on the definition of the field.
						{
							byte b = Data.GetByte(pos - 4);
							more += string.Format("{0}", b);
						}
						break;
					case 0x0002: // ASCII
						{
							ByteString extra = Data.GetByteString(basePos + (int)idfOffset, (int)idfCount);
							more += extra.ToString();
							int lpr = basePos + (int)idfOffset + (int)idfCount;
							if (lpr > lastPositionRead)
							{
								lastPositionRead = lpr;
							}
						}
						break;
					case 0x0003: // SHORT
						{
							UInt16 s = Data.GetShort(pos - 4);
							more += string.Format("{0}", s);
						}
						break;
					case 0x0004: // LONG
						{
							more += string.Format("{0}", idfOffset);
							if (idfTag == 0x8769)
							{
								newPos = (int)idfOffset;
							}
						}
						break;
					case 0x0005: // RATIONAL
						{
							UInt32 numerator = Data.GetShort(basePos + (int)idfOffset);
							UInt32 denominator = Data.GetShort(basePos + (int)idfOffset + 4);
							more += string.Format("{0}/{1}", numerator, denominator);
						}
						break;
					case 0x0009: // SLONG
						{
							int l = Data.GetSignedLong(pos - 4);
							more += string.Format("{0}", l);
						}
						break;
					case 0x000A: // SRATIONAL
						{
							int numerator = Data.GetSignedLong(basePos + (int)idfOffset);
							int denominator = Data.GetSignedLong(basePos + (int)idfOffset + 4);
							more += string.Format("{0}/{1}", numerator, denominator);
						}
						break;
					default:
						{
							more += string.Format("Unknown type");
						}
						break;
				}
				result.Add(new RichText(more + Environment.NewLine, Col.Blue));
			}

			return pos;
		}

		// -----------------------------------------------------------------------
		// Properties view: curated EXIF tags formatted for human reading
		// -----------------------------------------------------------------------

		public static IList<RichText> GetPropertiesRich(ByteString data)
		{
			var result = new List<RichText>();
			if (data == null || data.Length < 6) return result;

			ByteString tag = data.GetByteString(0, 4);
			if (!tag.Equals("Exif")) return result;

			try
			{
				int basePos = 6; // skip "Exif\0\0"

				UInt16 endianness = data.GetByteString(basePos, 2).GetShort(0);
				if (endianness == 0x4D4D)
					data.SetBigEndian();
				else if (endianness == 0x4949)
					data.SetLittleEndian();
				else
					return result;

				// Skip endianness(2) + magic(2) — IFD offset is at basePos+4
				UInt32 ifdOffset = data.GetLong(basePos + 4);
				int pos = basePos + (int)ifdOffset;

				var tags = new Dictionary<UInt16, string>();
				int exifSubIfdOffset = -1;

				CollectIfdTags(data, pos, basePos, tags, ref exifSubIfdOffset);

				if (exifSubIfdOffset > 0)
					CollectIfdTags(data, basePos + exifSubIfdOffset, basePos, tags, ref exifSubIfdOffset);

				FormatExifProperties(tags, result);
			}
			catch
			{
				// silently swallow — binary parsing can fail on malformed files
			}

			return result;
		}

		private static void CollectIfdTags(ByteString data, int pos, int basePos,
			Dictionary<UInt16, string> tags, ref int exifSubIfdOffset)
		{
			if (pos + 2 > data.Length) return;

			UInt16 count = data.GetShort(pos);
			pos += 2;

			for (int j = 0; j < count && pos + 12 <= data.Length; j++, pos += 12)
			{
				UInt16 idfTag    = data.GetShort(pos);
				UInt16 idfType   = data.GetShort(pos + 2);
				UInt32 idfCount  = data.GetLong(pos + 4);
				UInt32 idfOffset = data.GetLong(pos + 8);

				// Follow ExifSubIFD pointer
				if (idfTag == 0x8769 && idfType == 0x0004)
				{
					exifSubIfdOffset = (int)idfOffset;
					continue;
				}

				if (!IsInterestingTag(idfTag)) continue;

				string value = ReadTagValue(data, idfTag, idfType, idfCount, idfOffset, basePos, pos + 8);
				if (value != null)
					tags[idfTag] = value;
			}
		}

		private static bool IsInterestingTag(UInt16 tag)
		{
			switch (tag)
			{
				case 0x010F: // Make
				case 0x0110: // Model
				case 0x0112: // Orientation
				case 0x011A: // XResolution
				case 0x011B: // YResolution
				case 0x0128: // ResolutionUnit
				case 0x0132: // DateTime
				case 0x8298: // Copyright
				case 0x829A: // ExposureTime
				case 0x829D: // FNumber
				case 0x8822: // ExposureProgram
				case 0x8827: // ISOSpeedRatings
				case 0x9003: // DateTimeOriginal
				case 0x9004: // DateTimeDigitized
				case 0x920A: // FocalLength
				case 0x9207: // MeteringMode
				case 0x9209: // Flash
				case 0xA002: // PixelXDimension
				case 0xA003: // PixelYDimension
					return true;
				default:
					return false;
			}
		}

		private static string ReadTagValue(ByteString data, UInt16 tag, UInt16 type,
			UInt32 count, UInt32 offsetField, int basePos, int offsetFieldPos)
		{
			try
			{
				switch (type)
				{
					case 0x0001: // BYTE
					case 0x0007: // UNDEFINED
						return data.GetByte(offsetFieldPos).ToString();

					case 0x0002: // ASCII
					{
						int dataPos = (count <= 4) ? offsetFieldPos : basePos + (int)offsetField;
						int len = (int)count;
						if (dataPos + len > data.Length) return null;
						var sb = new StringBuilder(len);
						for (int i = 0; i < len; i++)
						{
							byte b = data.GetByte(dataPos + i);
							if (b == 0) break;
							sb.Append((char)b);
						}
						return sb.ToString().Trim();
					}

					case 0x0003: // SHORT
						return FormatShortTag(tag, data.GetShort(offsetFieldPos));

					case 0x0004: // LONG
						return idfOffset_ToString(tag, offsetField);

					case 0x0005: // RATIONAL (two UInt32: numerator / denominator)
					{
						int dataPos = basePos + (int)offsetField;
						if (dataPos + 8 > data.Length) return null;
						UInt32 num = data.GetLong(dataPos);
						UInt32 den = data.GetLong(dataPos + 4);
						return FormatRational(tag, num, den);
					}

					case 0x0009: // SLONG
						return data.GetSignedLong(offsetFieldPos).ToString();

					case 0x000A: // SRATIONAL
					{
						int dataPos = basePos + (int)offsetField;
						if (dataPos + 8 > data.Length) return null;
						int num = data.GetSignedLong(dataPos);
						int den = data.GetSignedLong(dataPos + 4);
						if (den == 0) return null;
						return string.Format("{0:F2}", (double)num / den);
					}

					default:
						return null;
				}
			}
			catch
			{
				return null;
			}
		}

		private static string idfOffset_ToString(UInt16 tag, UInt32 value)
		{
			return value.ToString();
		}

		private static string FormatShortTag(UInt16 tag, UInt16 value)
		{
			switch (tag)
			{
				case 0x0112: // Orientation
					switch (value)
					{
						case 1: return "Horizontal (normal)";
						case 2: return "Mirror horizontal";
						case 3: return "Rotate 180°";
						case 4: return "Mirror vertical";
						case 5: return "Mirror horizontal, rotate 270°";
						case 6: return "Rotate 90°";
						case 7: return "Mirror horizontal, rotate 90°";
						case 8: return "Rotate 270°";
						default: return value.ToString();
					}
				case 0x0128: // ResolutionUnit
					switch (value)
					{
						case 1: return "No unit";
						case 2: return "inch";
						case 3: return "cm";
						default: return value.ToString();
					}
				case 0x8822: // ExposureProgram
					switch (value)
					{
						case 0: return "Not defined";
						case 1: return "Manual";
						case 2: return "Normal program";
						case 3: return "Aperture priority";
						case 4: return "Shutter priority";
						case 5: return "Creative";
						case 6: return "Action";
						case 7: return "Portrait";
						case 8: return "Landscape";
						default: return value.ToString();
					}
				case 0x9207: // MeteringMode
					switch (value)
					{
						case 0: return "Unknown";
						case 1: return "Average";
						case 2: return "Center-weighted";
						case 3: return "Spot";
						case 4: return "Multi-spot";
						case 5: return "Multi-segment";
						case 6: return "Partial";
						default: return value.ToString();
					}
				case 0x9209: // Flash
					return (value & 0x01) != 0 ? "Fired" : "Did not fire";
				default:
					return value.ToString();
			}
		}

		private static string FormatRational(UInt16 tag, UInt32 num, UInt32 den)
		{
			if (den == 0) return null;
			switch (tag)
			{
				case 0x829A: // ExposureTime
					if (num == 0) return "0 s";
					if (num >= den)
						return string.Format("{0:F1} s", (double)num / den);
					UInt32 simpleDen = den / num;
					return string.Format("1/{0} s", simpleDen);

				case 0x829D: // FNumber
					return string.Format("f/{0:F1}", (double)num / den);

				case 0x920A: // FocalLength
					return string.Format("{0:F0} mm", (double)num / den);

				case 0x011A: // XResolution
				case 0x011B: // YResolution
					return string.Format("{0}", num / den);

				default:
					if (num % den == 0)
						return (num / den).ToString();
					return string.Format("{0:F2}", (double)num / den);
			}
		}

		private static void FormatExifProperties(Dictionary<UInt16, string> tags, IList<RichText> result)
		{
			// Camera section
			bool hasCamera = tags.ContainsKey(0x010F) || tags.ContainsKey(0x0110);
			if (hasCamera)
			{
				result.Add(new RichText("Camera" + Environment.NewLine, Col.Green));
				AddExifProp(result, tags, 0x010F, "  Make");
				AddExifProp(result, tags, 0x0110, "  Model");
				AddExifProp(result, tags, 0x0112, "  Orientation");
				result.Add(new RichText(Environment.NewLine, Col.White));
			}

			// Dimensions / resolution (if not already provided by SOF)
			bool hasDims = tags.ContainsKey(0xA002) || tags.ContainsKey(0xA003);
			if (hasDims)
			{
				result.Add(new RichText("Image" + Environment.NewLine, Col.Green));
				if (tags.TryGetValue(0xA002, out string w) && tags.TryGetValue(0xA003, out string h))
					AddExifLine(result, "  Dimensions", string.Format("{0} × {1} px", w, h));
				else
				{
					AddExifProp(result, tags, 0xA002, "  Width");
					AddExifProp(result, tags, 0xA003, "  Height");
				}
				if (tags.TryGetValue(0x011A, out string xres) && tags.TryGetValue(0x011B, out string yres))
				{
					string unit = tags.TryGetValue(0x0128, out string ru) ? ru : "inch";
					AddExifLine(result, "  Resolution", string.Format("{0} × {1} dpi ({2})", xres, yres, unit));
				}
				result.Add(new RichText(Environment.NewLine, Col.White));
			}

			// Date/time
			bool hasDate = tags.ContainsKey(0x9003) || tags.ContainsKey(0x0132);
			if (hasDate)
			{
				result.Add(new RichText("Date" + Environment.NewLine, Col.Green));
				AddExifProp(result, tags, 0x9003, "  Taken");
				AddExifProp(result, tags, 0x9004, "  Digitized");
				AddExifProp(result, tags, 0x0132, "  Modified");
				result.Add(new RichText(Environment.NewLine, Col.White));
			}

			// Capture settings
			bool hasCapture = tags.ContainsKey(0x829A) || tags.ContainsKey(0x829D)
				|| tags.ContainsKey(0x8827) || tags.ContainsKey(0x920A);
			if (hasCapture)
			{
				result.Add(new RichText("Capture" + Environment.NewLine, Col.Green));
				AddExifProp(result, tags, 0x829A, "  Exposure");
				AddExifProp(result, tags, 0x829D, "  Aperture");
				AddExifProp(result, tags, 0x8827, "  ISO");
				AddExifProp(result, tags, 0x920A, "  Focal length");
				AddExifProp(result, tags, 0x8822, "  Program");
				AddExifProp(result, tags, 0x9207, "  Metering");
				AddExifProp(result, tags, 0x9209, "  Flash");
				result.Add(new RichText(Environment.NewLine, Col.White));
			}

			// Other
			AddExifProp(result, tags, 0x8298, "Copyright");
		}

		private static void AddExifProp(IList<RichText> result, Dictionary<UInt16, string> tags,
			UInt16 tag, string label)
		{
			if (tags.TryGetValue(tag, out string value) && value != null && value.Length > 0)
				AddExifLine(result, label, value);
		}

		private static void AddExifLine(IList<RichText> result, string label, string value)
		{
			result.Add(new RichText(string.Format("{0,-18}: ", label), Col.White));
			result.Add(new RichText(value + Environment.NewLine, Col.Cyan));
		}
	}
}
