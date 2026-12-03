using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	public enum DataType
	{
		SystemByte,		// 8 bit unsigned
		SystemChar,		// UTF-16
		SystemInt16,
		SystemUInt16,
		SystemUInt32,
		SystemInt32,
		SystemInt64,

		ByteArray,		// byte[]
		Filetime			// MS-DTYP Windows Data Type FILETIME
	}

	public class BinaryStructure
	{
		public string Description { get; set; }
		public DataType DataType { get; set; }
		public int Length { get; set; }
		public string Formula { get; set; }

		public BinaryStructure(string description, DataType type, int lenght = 0)
		{
			Description = description;
			DataType = type;
			switch (type)
			{
				case Binary.DataType.Filetime:
					Length = 8;
					break;
				default:
					Length = lenght;
					break;
			}
			Formula = string.Empty;
		}

		public BinaryStructure(string description, string formula)
		{
			Description = description;
			DataType = DataType.SystemInt32;
			Length = 0;
			Formula = formula;
		}
	}

}
