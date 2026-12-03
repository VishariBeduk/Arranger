using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.InteropServices;
using Arranger.Model.Binary;

namespace Arranger.Model.Binary.LossyCompressedImage
{

	class JpegFile : FileReader
	{
		public JpegFile(FileInfo fi)
		{
			fileInfo = fi;
		}

		public override IList<RichText> GetInterpretation()
		{
			IList<RichText> result = new List<RichText>();

			bool it_is_good = true;
			do
			{
				UInt16 JpegMarker = ReadShort();
				switch (JpegMarker)
				{
					case 0xFFD8:	// SOI Start Of Image
						{
							result.Add(new RichText("JPEG marker = Start Of Image", Col.Green));
						}
						break;
					case 0xFFD9:	// EOI End Of Image
						{
							result.Add(new RichText("JPEG marker = Start Of Image", Col.Green));
							it_is_good = false;
						}
						break;
					case 0xFFDD:	// DRI Define Restart Interval
						{
							result.Add(new RichText("JPEG marker = Define Restart Interval", Col.Green));
							UInt16 macroblocks = ReadShort();
							result.Add(new RichText(string.Format("Interval between markers = {0}", macroblocks) + Environment.NewLine, Col.Green));
							UInt16 unknown = ReadShort();
							result.Add(new RichText(string.Format("<unknown> = {0:X4}", unknown) + Environment.NewLine, Col.Green));
						}
						break;
					case 0xFFC0:	// SOF0 Start Of Frame (Baseline DCT)
						{
							result.Add(new RichText("JPEG marker = Start Of Frame (Baseline DCT)" + Environment.NewLine, Col.Green));
							Block b = ReadBlock(JpegMarker);
							b.GetRichTextDump(result);
						}
						break;
					case 0xFFC2:	// SOF2 Start Of Frame (Progressive DCT)
						{
							result.Add(new RichText("JPEG marker = Start Of Frame (Progressive DCT)" + Environment.NewLine, Col.Green));
							Block b = ReadBlock(JpegMarker);
							b.GetRichTextDump(result);
						}
						break;
					case 0xFFC4:	// DHT Define Huffman Table
						{
							result.Add(new RichText("JPEG marker = Define Huffman Table" + Environment.NewLine, Col.Green));
							DefineHuffmanTable t = ReadDefineHuffmanTable();
							t.GetRichTextDump(result);
						}
						break;
					case 0xFFDB:	// DQT Define Quantization Table
						{
							result.Add(new RichText("JPEG marker = Define Quantization Table" + Environment.NewLine, Col.Green));
							DefineQuantizationTable t = ReadDefineQuantizationTable();
							t.GetRichTextDump(result);
						}
						break;
					case 0xFFDA:	// SOS Start Of Scan
						{
							result.Add(new RichText("JPEG marker = Start Of Scan" + Environment.NewLine, Col.Green));
							Block b = ReadBlock(JpegMarker);
							b.GetRichTextHeader(result);
							StartOfScan.Interpret(b.Data, result);

							result.Add(new RichText(Environment.NewLine + "Image data:", Col.Green));
							it_is_good = false;
						}
						break;
					case 0xFFD0:
					case 0xFFD1:
					case 0xFFD2:
					case 0xFFD3:
					case 0xFFD4:
					case 0xFFD5:
					case 0xFFD6:
					case 0xFFD7:	// RSTn Restart
						{
							UInt16 restartInterval = ReadShort();
							string t = string.Format("JPEG marker = {0:X4}, Define Restart Interval {1} ", JpegMarker, restartInterval);
							result.Add(new RichText(t, Col.Green));
						}
						break;
					case 0xFFE0:	// APP0
						{
							JfifSegment APP0 = ReadJfifSegment(JpegMarker);
							APP0.GetRichTextDump(result);
						}
						break;
					case 0xFFE1:	// EXIF
						{
							Block b = ReadBlock(JpegMarker);
							IList<RichText> exifInfo = ExchangeableImageFileFormat.Interpret(b.Data);
							if (exifInfo.Count > 0)
							{
								foreach (RichText line in exifInfo)
								{
									result.Add(line);
								}
							}
							else
							{
								b.GetRichTextDump(result);
							}
						}
						break;
					case 0xFFFE:	// COM Comment
						{
							Block comment = ReadBlock(JpegMarker);
							comment.GetRichTextDump(result);
						}
						break;
					default:
						if (JpegMarker > 0xFFE1 && JpegMarker <= 0xFFEF)
						{
							string t = string.Format("Application specific JPEG marker = {0:X4}", JpegMarker) + Environment.NewLine;
							result.Add(new RichText(t, Col.Green));
							Block unknown = ReadBlock(JpegMarker);
							unknown.GetRichTextDump(result);
						}
						else
						{
							string t = string.Format("Unknown JPEG marker = {0:X4}", JpegMarker);
							result.Add(new RichText(t, Col.Red));
							it_is_good = false;
						}
						break;
				}
				result.Add(new RichText(Environment.NewLine, Col.White));
			}
			while (it_is_good);

			return result;
		}

		public override IList<RichText> GetPropertiesRich()
		{
			RepositionAbsolute(0);
			if (!buffered) Read();

			var result = new List<RichText>();
			int width = 0, height = 0;
			int hRes = 0, vRes = 0;
			string resUnit = null;
			bool it_is_good = true;

			result.Add(new RichText("Image" + Environment.NewLine, Col.Green));

			try
			{
				do
				{
					UInt16 marker = ReadShort();
					switch (marker)
					{
						case 0xFFD8: // SOI — no data
							break;

						case 0xFFD9: // EOI
							it_is_good = false;
							break;

						case 0xFFC0: // SOF0 Baseline DCT
						case 0xFFC2: // SOF2 Progressive DCT
						{
							Block b = ReadBlock(marker);
							height = b.Data.GetShort(1);
							width  = b.Data.GetShort(3);
							break;
						}

						case 0xFFE0: // APP0 JFIF
						{
							JfifSegment jfif = ReadJfifSegment(marker);
							hRes = jfif.HorizontalResolution;
							vRes = jfif.VerticalResolution;
							resUnit = jfif.UnitsUsedForResolution switch
							{
								1 => "dpi",
								2 => "dpcm",
								_ => null
							};
							break;
						}

						case 0xFFE1: // APP1 EXIF
						{
							Block b = ReadBlock(marker);
							IList<RichText> exif = ExchangeableImageFileFormat.GetPropertiesRich(b.Data);
							foreach (var r in exif)
								result.Add(r);
							break;
						}

						case 0xFFDA: // SOS — image data starts, stop
							it_is_good = false;
							break;

						case 0xFFDD: // DRI — fixed size, no variable block
							ReadShort(); // length (always 4)
							ReadShort(); // restart interval
							break;

						default:
							if (marker >= 0xFFD0 && marker <= 0xFFD7) break; // RSTn — no data
							// All other markers: skip via length field
							UInt16 len = ReadShort();
							for (int i = 0; i < len - 2; i++) ReadByte();
							break;
					}
				}
				while (it_is_good);
			}
			catch
			{
				// stop on any read error
			}

			// Insert image size at the top (after the "Image" header we already added)
			int insertAt = 1;
			if (width > 0 && height > 0)
			{
				result.Insert(insertAt++, new RichText(string.Format("  {0,-18}: ", "Dimensions"), Col.White));
				result.Insert(insertAt++, new RichText(string.Format("{0} × {1} px", width, height) + Environment.NewLine, Col.Cyan));
			}
			if (hRes > 0 && vRes > 0 && resUnit != null)
			{
				result.Insert(insertAt++, new RichText(string.Format("  {0,-18}: ", "Resolution"), Col.White));
				result.Insert(insertAt++, new RichText(string.Format("{0} × {1} {2}", hRes, vRes, resUnit) + Environment.NewLine, Col.Cyan));
			}
			result.Insert(insertAt, new RichText(Environment.NewLine, Col.White));

			return result;
		}

		public override string CreateCleanCopy()
		{
			string filePath = fileInfo.FullName;
			int pos = filePath.LastIndexOf('.');
			string newFilePath = filePath.Substring(0, pos) + "C" + filePath.Substring(pos, filePath.Length - pos);
			using (BinaryWriter binWriter = new BinaryWriter(File.Open(newFilePath, FileMode.CreateNew)))
			{
				bool it_is_good = true;
				do
				{
					UInt16 JpegMarker = ReadShort();
					switch (JpegMarker)
					{
						case 0xFFD8:	// SOI Start Of Image
							binWriter.Write((byte)0xFF);
							binWriter.Write((byte)0xD8);
							break;

						case 0xFFD9:	// EOI End Of Image
							binWriter.Write((byte)0xFF);
							binWriter.Write((byte)0xD9);
							it_is_good = false;
							break;

						case 0xFFDD:	// DRI Define Restart Interval
							// 2 shorts
							byte[] bsob = new byte[6];
							Reposition(-2);
							for (int i = 0; i < 6; i++)
							{
								bsob[i] = ReadByte();
							}
							binWriter.Write(bsob);
							break;

						case 0xFFC0:	// SOF0 Start Of Frame (Baseline DCT)
						case 0xFFC2:	// SOF2 Start Of Frame (Progressive DCT)
						case 0xFFC4:	// DHT Define Huffman Table
						case 0xFFDB:	// DQT Define Quantization Table
							binWriter.Write(ReadData());
							break;

						case 0xFFDA:	// SOS Start Of Scan
							binWriter.Write(ReadData());
							binWriter.Write(ReadRemainder());
							it_is_good = false;
							break;

						case 0xFFD0:
						case 0xFFD1:
						case 0xFFD2:
						case 0xFFD3:
						case 0xFFD4:
						case 0xFFD5:
						case 0xFFD6:
						case 0xFFD7:	// RSTn Restart
							binWriter.Write(JpegMarker);
							UInt16 restartInterval = ReadShort();
							break;

						default:
							// Yeah, inDictionary this
							int length = ReadShort();
							Reposition(length - 2);
							break;
					}
				}
				while (it_is_good);
			}

			return fileInfo.Name + " --> " + newFilePath;
		}

		class JfifSegment
		{
			public UInt16 ApplicationUseMarker;
			public UInt16 Length;
			public string Identifier;
			public byte FormatVersionMajor;
			public byte FormatVersionMinor;
			public byte UnitsUsedForResolution;
			public UInt16 HorizontalResolution;
			public UInt16 VerticalResolution;
			public UInt16 HorizontalPixel;
			public UInt16 VerticalPixel;
			public byte[] Data;

			public void GetRichTextDump(IList<RichText> result)
			{
				StringBuilder t = new StringBuilder();
				t.AppendLine("JFIF segment:");

				t.AppendLine(string.Format("\tApplication use marker = {0:X4}", ApplicationUseMarker));
				t.AppendLine(string.Format("\tLength of APP field = {0}", Length));
				t.AppendLine("\tIdentifier = " + Identifier);
				t.AppendLine(string.Format("\tFormat version = {0}.{1}", FormatVersionMajor, FormatVersionMinor));
				t.AppendLine(string.Format("\tUnits used for resolution = {0}", UnitsUsedForResolution));
				t.AppendLine(string.Format("\tResolution: horizontal = {0}, vertical = {1}", HorizontalResolution, VerticalResolution));
				t.AppendLine(string.Format("\tPixel count: horizontal = {0}, vertical = {1}", HorizontalPixel, VerticalPixel));

				result.Add(new RichText(t.ToString(), Col.Blue));
			}

		}

		private JfifSegment ReadJfifSegment(UInt16 JpegMarker)
		{
			JfifSegment s = new JfifSegment();

			s.ApplicationUseMarker = JpegMarker;
			s.Length = ReadShort();
			SetPositionValidator(s.Length - 2);
			s.Identifier = ReadString(5);
			s.FormatVersionMajor = ReadByte();
			s.FormatVersionMinor = ReadByte();
			s.UnitsUsedForResolution = ReadByte();
			s.HorizontalResolution = ReadShort();
			s.VerticalResolution = ReadShort();
			s.HorizontalPixel = ReadByte();
			s.VerticalPixel = ReadByte();
			int thumbNailSize = 3 * s.HorizontalPixel * s.VerticalPixel;
			if (thumbNailSize == 0)
			{
				s.Data = null;
			}
			else
			{
				s.Data = new byte[thumbNailSize];
				for (int i = 0; i < thumbNailSize; i++)
				{
					s.Data[i] = ReadByte();
				}
			}
			CheckPositionValidator();

			return s;
		}

		class DefineHuffmanTable
		{
			public UInt16 Length;
			public ByteString Table;

			public void GetRichTextDump(IList<RichText> result)
			{
				result.Add(new RichText("Define Huffman Table:" + Environment.NewLine, Col.Green));
				string t = string.Format("\tLength of field = {0}", Length) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
				result.Add(new RichText("\tTable = ", Col.Green));
				Table.GetRichTextDump(result);
				result.Add(new RichText(Environment.NewLine, Col.Green));
			}
		}

		private DefineHuffmanTable ReadDefineHuffmanTable()
		{
			DefineHuffmanTable t = new DefineHuffmanTable();

			t.Length = ReadShort();
			int length = t.Length - 2;
			SetPositionValidator(length);
			t.Table = ReadByteString(length);
			CheckPositionValidator();

			return t;
		}

		class DefineQuantizationTable
		{
			public UInt16 Length;
			public ByteString Table;

			public void GetRichTextDump(IList<RichText> result)
			{
				result.Add(new RichText("Define Quantization Table:" + Environment.NewLine, Col.Green));
				string t = string.Format("\tLength of field = {0}", Length) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
				result.Add(new RichText("\tTable = ", Col.Green));
				Table.GetRichTextDump(result);
				result.Add(new RichText(Environment.NewLine, Col.Green));
			}
		}

		private DefineQuantizationTable ReadDefineQuantizationTable()
		{
			DefineQuantizationTable t = new DefineQuantizationTable();

			t.Length = ReadShort();
			int length = t.Length - 2;
			SetPositionValidator(length);
			t.Table = ReadByteString(length);
			CheckPositionValidator();

			return t;
		}

		public class Block
		{
			public UInt16 ApplicationUseMarker;
			public UInt16 Length;
			public ByteString Data;

			public void GetRichTextDump(IList<RichText> result)
			{
				string t = string.Format("\tApplication use marker = {0:X4}", ApplicationUseMarker) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
				t = string.Format("\tLength of APP field = {0}", Length) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
				result.Add(new RichText("\tData = ", Col.Green));
				Data.GetRichTextDump(result, false);
				result.Add(new RichText(Environment.NewLine, Col.Green));
			}

			public void GetRichTextHeader(IList<RichText> result)
			{
				string t = string.Format("\tApplication use marker = {0:X4}", ApplicationUseMarker) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
				t = string.Format("\tLength of APP field = {0}", Length) + Environment.NewLine;
				result.Add(new RichText(t, Col.Green));
			}
		}

		private Block ReadBlock(UInt16 JpegMarker)
		{
			var b = new Block();

			b.ApplicationUseMarker = JpegMarker;
			b.Length = ReadShort();
			int length = b.Length - 2;
			SetPositionValidator(length);
			b.Data = ReadByteString(length);
			CheckPositionValidator();

			return b;
		}

		private byte [] ReadData()
		{
			int length = ReadShort() + 2;		// include JPEG marker
			byte[] blob = new byte[length];
			// move read pointer back to JPEG marker
			SetPositionValidator(length - 4);
			Reposition(-4);
			for (int i = 0; i < length; i++)
			{
				blob[i] = ReadByte();
			}
			CheckPositionValidator();

			return blob;
		}
	}
}

