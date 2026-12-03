using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.LossyCompressedMusic
{
	class MpegFile : FileReader
	{
		public MpegFile(FileInfo fi)
		{
			fileInfo = fi;
		}

		public override IList<RichText> GetInterpretation()
		{
			if (!buffered)
			{
				Read();
			}

			IList<RichText> result = new List<RichText>();

			ByteString first = ReadByteString(3);
			if (first.Equals("ID3"))
			{
				result.Add(new RichText("ID3 marker found" + Environment.NewLine, Col.Green));
				byte majorVersion = ReadByte();
				byte minorVersion = ReadByte();
				byte flagByte = ReadByte();
				UInt32 lengthOfFrame = ReadLong();
				result.Add(new RichText(string.Format("Version = {0}.{1}, flag = {2:X2}, length = {3}", majorVersion, minorVersion, flagByte, lengthOfFrame) + Environment.NewLine, Col.Red));

				if (majorVersion < 0x03)
				{
					result = ReadFrameId3(result);
				}
				else
				{
					result = ReadFrameId4(result);
				}
			}

			result.Add(new RichText(Environment.NewLine + "Dump:" + Environment.NewLine, Col.Green));
			return result;
		}

		private IList<RichText> ReadFrameId3(IList<RichText> result)
		{
			bool frameIdFound;
			do
			{
				frameIdFound = false;

				int idSize = 3;
				ByteString frameIdByte = ReadByteString(idSize);
				string frameIdText = frameIdByte.ToString();

				string knownFrameDescription = FrameIdentifications.GetDescription(frameIdText);
				if (knownFrameDescription.Length > 0)
				{
					string longStory = "Frame ID " + frameIdText + " found = " + knownFrameDescription + Environment.NewLine;
					result.Add(new RichText(longStory, Col.Blue));

					int length = (int)ReadLong() - 1;
					if (length > 200)
					{
						result.Add(new RichText(string.Format("Unpossible lenght = {0}, reposition! ", length) + Environment.NewLine, Col.Red));
						length = findOffsetToNextNull();
					}

					frameIdFound = true;

					result.Add(new RichText(string.Format("Lenght = {0}", length) + ", content = ", Col.Blue));

					if (frameIdText.Equals("APIC"))
					{
						// "image/jpg" + 00 + 03 + 00
						ByteString apicHeader = ReadByteString(12);
						apicHeader.GetRichTextDump(result);

						ByteString apic = ReadByteString((int)length - 12);
						ByteString bs = new ByteString(100);
						for (int i = 0; i < 100; i++)
						{
							bs[i] = apic[i];
						}
						bs.GetRichTextDump(result);

						result.Add(new RichText(Environment.NewLine + Environment.NewLine, Col.Red));
					}
					else
					{
						ByteString content = ReadByteString((int)length);
						content.GetRichTextDump(result);
						result.Add(new RichText(Environment.NewLine + Environment.NewLine, Col.Red));
					}
				}
				else if (frameIdText.Equals("[00][00][00][00]"))
				{
					result.Add(new RichText("End of ID3" + Environment.NewLine, Col.Green));
				}
				else
				{
					result.Add(new RichText("Unknown frame ID " + frameIdText + Environment.NewLine, Col.Red));
				}
			} while (frameIdFound);

			return result;
		}

		private IList<RichText> ReadFrameId4(IList<RichText> result)
		{
			bool frameIdFound;
			do
			{
				frameIdFound = false;

				int idSize = 4;
				ByteString frameIdByte = ReadByteString(idSize);
				string frameIdText = frameIdByte.ToString();

				string knownFrameDescription = FrameIdentifications.GetDescription(frameIdText);
				if (knownFrameDescription.Length > 0)
				{
					string longStory = frameIdText + " " + knownFrameDescription;
					result.Add(new RichText(longStory, Col.Blue));

					UInt32 length = ReadLong() - 1;
					if (length > 99999)
					{
						result.Add(new RichText(string.Format(" Lenght = {0}, SKIPPED! ", length) + Environment.NewLine, Col.Red));
					}
					else
					{
						frameIdFound = true;

						ByteString padding = ReadByteString(3);
						string paddingText = padding.GetPresentation(0);
						if (paddingText.Equals("000000"))
						{
							result.Add(new RichText(string.Format(" [{0}]", length) + " = ", Col.Blue));
						}
						else
						{
							result.Add(new RichText(string.Format(" [{0} + ", length) + paddingText + "] = ", Col.Blue));
						}

						if (frameIdText.Equals("APIC"))
						{
							// "image/jpg" + 00 + 03 + 00
							ByteString apicHeader = ReadByteString(12);
							apicHeader.GetRichTextDump(result);

							ByteString apic = ReadByteString((int)length - 12);
							ByteString bs = new ByteString(100);
							for (int i = 0; i < 100; i++)
							{
								bs[i] = apic[i];
							}
							bs.GetRichTextDump(result);

							result.Add(new RichText(Environment.NewLine + Environment.NewLine, Col.Red));
						}
						else if (frameIdText.Equals("GEOB"))
						{
							ByteString content = ReadByteString((int)length);
							content.GetRichTextDump(result);
							result.Add(new RichText(Environment.NewLine, Col.Red));
						}
						else
						{
							ByteString content = ReadByteString((int)length);
							content.GetRichTextDump(result);
							result.Add(new RichText(Environment.NewLine, Col.Red));
						}
					}
				}
				else if (frameIdText.Equals("[00][00][00][00]"))
				{
					result.Add(new RichText("End of ID3" + Environment.NewLine, Col.Green));
				}
				else
				{
					result.Add(new RichText("Unknown frame ID " + frameIdText + Environment.NewLine, Col.Red));
				}
			} while (frameIdFound);
			return result;
		}

	}
}
