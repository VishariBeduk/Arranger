using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.Formats
{
	class PortableExecutable : BinaryFileParser
	{
		public PortableExecutable(FileInfo fi)
		{
			fileInfo = fi;
			SetLittleEndian();
		}

		static List<BinaryStructure> ImageHeader = new List<BinaryStructure>()
		{
				new BinaryStructure("Bytes on last page of file", DataType.SystemUInt16),
				new BinaryStructure("Pages in file", DataType.SystemUInt16),
				new BinaryStructure("Relocations", DataType.SystemUInt16),
				new BinaryStructure("Size of header in paragraphs", DataType.SystemUInt16),
				new BinaryStructure("Minimum extra paragraphs needed", DataType.SystemUInt16),
				new BinaryStructure("Maximum extra paragraphs needed", DataType.SystemUInt16),
				new BinaryStructure("Initial (relative) SS value", DataType.SystemUInt16),
				new BinaryStructure("Initial SP value", DataType.SystemUInt16),
				new BinaryStructure("Checksum", DataType.SystemUInt16),
				new BinaryStructure("Initial IP value", DataType.SystemUInt16),
				new BinaryStructure("Initial (relative) CS value", DataType.SystemUInt16),
				new BinaryStructure("File address of relocation table", DataType.SystemUInt16),
				new BinaryStructure("Overlay number", DataType.SystemUInt16),
				new BinaryStructure("Reserved words", DataType.ByteArray, 2*4),
				new BinaryStructure("OEM identifier", DataType.SystemUInt16),
				new BinaryStructure("OEM information", DataType.SystemUInt16),
				new BinaryStructure("Reserved words", DataType.ByteArray, 2*10)
		};

		public override IList<RichText> GetInterpretation()
		{
			List<RichText> result = UnitOfDeployment.GetInterpretation(fileInfo.FullName);
			if (result.Count > 0)
			{
				result.Add(new RichText(Environment.NewLine + Environment.NewLine, Col.White));

				return result;
			}
			result = new List<RichText>();

			if (!buffered)
			{
				Read();
			}

			UInt16 signature = ReadShort();
			if (signature == 0x5A4D) // IMAGE_DOS_SIGNATURE
			{
				result.Add(new RichText("Image DOS signature found" + Environment.NewLine, Col.White));

				result.AddRange(Parse(ImageHeader, null));

				UInt32 pe = ReadInteger();
				result.Add(new RichText(string.Format("{0,32} = {1:X4}" + Environment.NewLine, "File address of new exe header", pe), Col.White));
				int dosStubLength = (int)pe - 64;

				result.AddRange(ReadByteStringAsRichText("MS-DOS stub", dosStubLength));

				signature = ReadShort();
				if (signature == 0x4550) // 'PE'
				{
					result.Add(new RichText("PE header found" + Environment.NewLine, Col.White));
				}

			}
			else
			{
				result.Add(new RichText(string.Format("Unknown signature {0:X4} found", signature) + Environment.NewLine, Col.White));
			}

			return result;
		}
	}
}
