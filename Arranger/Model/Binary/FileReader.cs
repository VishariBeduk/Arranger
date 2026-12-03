using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

//	Integral Types Table
//	sbyte		Signed 8-bit integer
//	byte		Unsigned 8-bit integer			<-- supported as byte
//	char		Unicode 16-bit character
//	short		Signed 16-bit integer
//	ushort	Unsigned 16-bit integer			<-- supported as word
//	int		Signed 32-bit integer
//	uint		Unsigned 32-bit integer
//	long		Signed 64-bit integer
//	ulong		Unsigned 64-bit integer

namespace Arranger.Model.Binary
{
	public class Limits
	{
		private const int maxFileLength = 100000;
		public static int MaxFileLength(long x)
		{
			if (x > maxFileLength)
			{
				return maxFileLength;
			}
			return (int)x;
		}
	}

	public class FileReader
	{
		protected FileInfo fileInfo;
		protected bool buffered = false;

		private byte[] Buffer;
		private int Size;
		protected int Index { get; private set; }					// current read position
		private int ValidatorPosition;	// position for validator

		protected int Marker { get; private set; }

		protected bool EndianSwap {get; private set;}
	
		public FileReader(FileInfo fi)
		{
			fileInfo = fi;
			Size = 0;
			Index = 0;
			ValidatorPosition = 0;
			Marker = 0;
			EndianSwap = true;
		}

		public FileReader()
		{
			Size = 0;
			Index = 0;
			ValidatorPosition = 0;
			EndianSwap = true;
		}

		public void SetMarker()
		{
			Marker = Index;
		}

		protected void SetBigEndian()
		{
			EndianSwap = true;
		}

		protected void SetLittleEndian()
		{
			EndianSwap = false;
		}

		public bool ValidContent()
		{
			if (!buffered)
			{
				Read();
			}
			return (Buffer != null && Size > 0);
		}

		public int Length()
		{
			return Size;
		}

		protected void Read()
		{
			try
			{
				using (FileStream fs = new FileStream(fileInfo.FullName, FileMode.Open, FileAccess.Read))
				{
					using (BinaryReader binReader = new BinaryReader(fs))
					{
						Size = Limits.MaxFileLength(fileInfo.Length);

						Buffer = new byte[Size];
						int count = binReader.Read(Buffer, 0, Size);
						buffered = true;
					}
				}
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write(e.Message);
			}
		}

		public string GetDump()
		{
			if (!buffered)
			{
				Read();
			}

			const int maxDumpSize = 1024 * 64;
			int dumpSize = Size - Index;
			bool finished = true;
			if (dumpSize > maxDumpSize)
			{
				dumpSize = maxDumpSize;
				finished = false;
			}

			var content = new StringBuilder();
			const int linelength = 32;
			int last = dumpSize / linelength;
			for (int j = 0; j < last; j++)
			{
				int pos = Index + j * linelength;

				var line = new StringBuilder(84);
				line.Append(string.Format("{0:X6}  ", pos));

				for (int i = 0; i < linelength; i++)
				{
					line.Append(string.Format("{0:X2}", Buffer[i + pos]));
				}

				line.Append("  ");

				for (int i = 0; i < linelength; i++)
				{
					byte c = Buffer[i + pos];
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

				content.Append(line.ToString());
				content.Append(Environment.NewLine);
			}
			if (finished)
			{
				int remainder = dumpSize % linelength;
				if (remainder > 0)
				{
					int pos = Index + last * linelength;

					StringBuilder line = new StringBuilder(84);
					line.Append(string.Format("{0:X6}  ", pos));

					for (int i = 0; i < linelength; i++)
					{
						if (i < remainder)
						{
							line.Append(string.Format("{0:X2}", Buffer[i + pos]));
						}
						else
						{
							line.Append("  ");
						}
					}

					line.Append("  ");

					for (int i = 0; i < remainder; i++)
					{
						byte c = Buffer[i + pos];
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

					content.Append(line.ToString());
					content.Append(Environment.NewLine);
				}
			}
			else
			{
				content.Append("  dump break ..." + Environment.NewLine);
			}

			return content.ToString();
		}

		public string GetExtractedText()
		{
			if (!buffered)
			{
				Read();
			}

			StringBuilder content = new StringBuilder();
			const int threshold = 5;

			if (ValidContent())
			{
				bool textMode = false;
				StringBuilder line = new StringBuilder();
				int found = 0;

				for (int i = 0; i < Length(); i++)
				{
					byte b = ReadByte();
					if (b != 0x00)		// lazy unicode interpretation
					{
						if ((b >= 'a' && b <= 'z') || (b >= 'A' && b <= 'Z'))
						{
							if (found == 0)
							{
								line.Remove(0, line.Length);
							}
							textMode = true;
							found += 1;
							line.Append((char)b);
						}
						else if (textMode && (found > threshold))
						{
							if (b >= 0x20 && b < 0x7F)
							{
								found += 1;
								line.Append((char)b);
							}
							else if (b == 0x0A) // || b == 0x0D)
							{
								found += 1;
								line.Append(Environment.NewLine);
							}
							else
							{
								textMode = false;
								line.Append(" ");
								content.Append(line);
								found = 0;
								line.Remove(0, line.Length);
							}
						}
						else
						{
							found = 0;
						}
					}
				}
				if (found > threshold)
				{
					content.Append(line);
				}
			}

			return content.ToString();
		}

	
		public virtual IList<RichText> GetInterpretation()
		{
			throw new NotImplementedException();
		}

		public virtual IList<RichText> GetPropertiesRich()
		{
			return new List<RichText>();
		}

		public virtual string CreateCleanCopy()
		{
			return string.Empty;
		}
		
		protected byte ReadByte()
		{
			byte b = Buffer[Index++];
			return b;
		}

		//	This used to be so simple:
		//	return (buffer[index++] << 4 | buffer[index++])
		protected UInt16 ReadShort()
		{
			byte [] word = new byte[2];

			if (EndianSwap)
			{
				word[1] = Buffer[Index++];		// read as big endian
				word[0] = Buffer[Index++];
			}
			else
			{
				word[0] = Buffer[Index++];		// read as little endian on this little endian PC
				word[1] = Buffer[Index++];
			}

			return BitConverter.ToUInt16(word, 0);
		}

		protected UInt32 ReadLong()
		{
			byte[] word = new byte[4];

			if (EndianSwap)
			{
				word[3] = Buffer[Index++];		// read as big endian
				word[2] = Buffer[Index++];
				word[1] = Buffer[Index++];
				word[0] = Buffer[Index++];
			}
			else
			{
				word[0] = Buffer[Index++];		// read as big endian on this little endian PC
				word[1] = Buffer[Index++];
				word[2] = Buffer[Index++];
				word[3] = Buffer[Index++];
			}

			return BitConverter.ToUInt32(word, 0);
		}

		protected string ReadString(int length)
		{
			var sb = new StringBuilder(length);
			for (int i = 1; i < length; i++)
			{
				char c = (char)Buffer[Index++];
				if (c < 0x20 || c > 0x7E)
				{
					sb.Append(".");
				}
				else
				{
					sb.Append(string.Format("{0}", c));
				}
			}
			Index += 1;		// inDictionary last null byte

			return sb.ToString();
}

		protected ByteString ReadByteString(int length)
		{
			var bs = new ByteString(Buffer, Index, length);
			Index += length;
			return bs;
		}

		protected ByteString ReadByteStringAt(int pos, int length)
		{
			if (Marker + pos + length > Size)
			{
				return null;
			}
			var bs = new ByteString(Buffer, Marker + pos, length, EndianSwap);
			return bs;
		}

		protected ByteString ReadByteStringUntill(int position)
		{
			if (position < Index)
			{
				return new ByteString();
			}
			var bs = new ByteString(Buffer, Index, position - Index);
			Index = position;
			return bs;
		}

		protected void SetPositionValidator(int offset)
		{
			ValidatorPosition = Index + offset;
		}

		protected void CheckPositionValidator()
		{
			if (Index != ValidatorPosition)
			{
				string message = string.Format("Read error binary file position should be {0} instead of {1}", ValidatorPosition, Index);
				Model.Support.ErrorCollector.Instance.Write(message);
				Index = ValidatorPosition;		// continue on the corrected position
			}
		}

		protected void Reposition(int offset)
		{
			Index += offset;
		}

		protected void RepositionAbsolute(int absolute)
		{
			Index = absolute;
		}

		protected byte[] ReadRemainder()
		{
			int length = Size - Index;
			byte[] blob = new byte[length];
			for (int i = 0; i < length; i++)
			{
				blob[i] = ReadByte();
			}

			return blob;
		}

		protected int findOffsetToNextNull()
		{
			int offset = 1;

			for (int i = Index; i < Size; i++)
			{
				if (Buffer[i] == 0x00 /* && buffer[i + 1] != 0x00 */)
				{
					break;
				}
				else
				{
					offset += 1;
				}
			}

			return offset;
		}

		protected static byte GetByteFromWord(UInt32 word)
		{
			byte [] array = BitConverter.GetBytes(word);
			return array[0];
		}

		protected static UInt16 GetShortFromWord(UInt32 word)
		{
			byte[] array = BitConverter.GetBytes(word);
			byte[] half = new byte[2];
			half[0] = array[0];
			half[1] = array[1];
			return BitConverter.ToUInt16(half, 0);
		}

		public int SearchString(byte [] lost)
		{
			for (int i = 0; i < 1024; i++)
			{
				if (Buffer[Index + i] == lost[0])
				{
					bool found = true;
					for (int j = 1; j < lost.Count(); j++)
					{
						if (Buffer[Index + i + j] != lost[j])
						{
							found = false;
							break;
						}
					}
					if (found)
					{
						return Index + i;
					}
				}
			}

			return -1;
		}

		public virtual string SuggestName()
		{
			return string.Empty;
		}
	}

}
