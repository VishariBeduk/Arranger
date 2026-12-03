using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.Formats
{
	/// <summary>
	/// Windows Compound Binary File Format
	/// http://www.digitalpreservation.gov/formats/digformatspecs/WindowsCompoundBinaryFileFormatSpecification.pdf
	/// </summary>
	class WindowsCompoundBinaryFile : BinaryFileParser
	{
		public WindowsCompoundBinaryFile(FileInfo fi)
		{
			fileInfo = fi;
			SetLittleEndian();
		}

		public WindowsCompoundBinaryFile()
		{
			SetLittleEndian();
		}

		static List<BinaryStructure> StorageHeader = new List<BinaryStructure>()
		{
			new BinaryStructure("Sig", DataType.ByteArray, 8),
			new BinaryStructure("CLSID", DataType.ByteArray, 16),
			new BinaryStructure("Minor Version", DataType.SystemUInt16),
			new BinaryStructure("Dll Version", DataType.SystemUInt16),
			new BinaryStructure("Byte Order", DataType.ByteArray, 2),
			new BinaryStructure("Sector Shift", DataType.SystemUInt16),
			new BinaryStructure("Mini Sector Shift", DataType.SystemUInt16),
			new BinaryStructure("Reserved zero's", DataType.ByteArray, 10),
			new BinaryStructure("SECTs in the FAT chain", DataType.SystemUInt32),
			new BinaryStructure("first SECT in the Directory", DataType.SystemUInt32),
			new BinaryStructure("Signature zero's", DataType.ByteArray, 4),
			new BinaryStructure("Mini Sector Cutoff", DataType.SystemUInt32),
			new BinaryStructure("first SECT in the mini-FAT", DataType.SystemUInt32),
			new BinaryStructure("SECTs in the mini-FAT chain", DataType.SystemUInt32),
			new BinaryStructure("first SECT in the DIF", DataType.SystemUInt32),
			new BinaryStructure("SECTs in the DIF chain", DataType.SystemUInt32)
 	};

		public override IList<RichText> GetInterpretation()
		{
			var result = new List<RichText>();

			var headerValues = new StoredValues();
			result.AddRange(Parse(StorageHeader, headerValues));

//			result.Add(new RichText(headerValues.ToString(), 'r'));

			string special = string.Empty;
			int firstSectInDif = headerValues["first SECT in the DIF"];
			switch (firstSectInDif)
			{
				case 0xFFFE: special = "Chain terminator"; break; // ENDOFCHAIN
				case 0xFFFF: special = "Free sector"; break; // FREESECT
				case 0xFFFD: special = "Fat Sector"; break; // FATSECT
				case 0xFFFC: special = "DIF Sector"; break; // DIFSECT
			}
			if (!string.IsNullOrWhiteSpace(special))
			{
				result.Add(new RichText("first SECT in the DIF --> " + special + Environment.NewLine, Col.Red));
			}

			result.Add(new RichText("Outlook message file" + Environment.NewLine, Col.White));

			return result;
		}
	}
}
