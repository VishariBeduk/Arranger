using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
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


	/// <summary>
	/// Replacement of FileReader and ByteString
	/// </summary>
	class BinaryFileParser
	{
		protected FileInfo fileInfo;
		protected bool buffered = false;

		private byte[] Buffer;
		private int Size;
		private int Index;					// current read position
		private int ValidatorPosition;	// position for validator

		private bool EndianSwap = true;

		protected string format = @"{0,32} = {1}" + Environment.NewLine;

		public BinaryFileParser(FileInfo fi)
		{
			fileInfo = fi;
			Size = 0;
			Index = 0;
			ValidatorPosition = 0;
		}

		public BinaryFileParser()
		{
			Size = 0;
			Index = 0;
			ValidatorPosition = 0;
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
			const int maxDumpSize = 1024 * 64;
			const int linelength = 32;

			if (!buffered)
			{
				Read();
			}

			int dumpSize = Size - Index;
			bool finished = true;
			if (dumpSize > maxDumpSize)
			{
				dumpSize = maxDumpSize;
				finished = false;
			}

			var content = new StringBuilder();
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
			const int threshold = 5;
			if (!buffered)
			{
				Read();
			}

			var content = new StringBuilder();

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
			byte[] word = new byte[2];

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

		protected Int16 ReadSignedShort()
		{
			byte[] word = new byte[2];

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

			return BitConverter.ToInt16(word, 0);
		}

		protected UInt32 ReadInteger()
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

		protected Int32 ReadSignedInteger()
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

			return BitConverter.ToInt32(word, 0);
		}
		protected Int64 ReadSignedLong()
		{
			byte[] word = new byte[8];

			if (EndianSwap)
			{
				word[7] = Buffer[Index++];		// read as big endian
				word[6] = Buffer[Index++];
				word[5] = Buffer[Index++];
				word[4] = Buffer[Index++];
				word[3] = Buffer[Index++];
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
				word[4] = Buffer[Index++];
				word[5] = Buffer[Index++];
				word[6] = Buffer[Index++];
				word[7] = Buffer[Index++];
			}

			return BitConverter.ToInt64(word, 0);
		}

		protected ByteString2 ReadByteString(int length)
		{
			var bs = new ByteString2(length);

			for (int i = 0; i < length; i++)
			{
				bs[i] = Buffer[Index++];
			}

			return bs;
		}

		protected List<RichText> ReadByteStringAsRichText(string description, int length)
		{
			var result = new List<RichText>();
			result.Add(new RichText(string.Format("{0,32} = ", description), Col.White));
			var bs = ReadByteString(length);
			result.AddRange(bs.ToRichTextDump());
			result.Add(new RichText(Environment.NewLine, Col.White));

			return result;
		}

		protected BitString ReadBitString(int length)
		{
			var bs = new BitString(length);

			for (int i = 0; i < length; i++)
			{
				bs[i] = Buffer[Index++];
			}

			return bs;
		}


		//protected string ReadString(int length) <-- use ReadByteString instead
		//{
		//	var sb = new StringBuilder(length);
		//	for (int i = 1; i < length; i++)
		//	{
		//		char c = (char)Buffer[Index++];
		//		if (c < 0x20 || c > 0x7E)
		//		{
		//			sb.Append(".");
		//		}
		//		else
		//		{
		//			sb.Append(string.Format("{0}", c));
		//		}
		//	}
		//	Index += 1;		// inDictionary last null byte

		//	return sb.ToString();
		//}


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

		// ------------------------------------------------------------------------------------
		public virtual List<RichText> Parse(List<BinaryStructure> content, StoredValues stored)
		{
			var result = new List<RichText>();

			foreach (BinaryStructure bs in content)
			{
				switch (bs.DataType)
				{
					case DataType.SystemByte:
						result.Add(new RichText(string.Format(format, bs.Description, ReadByte().ToString("X2")), Col.White));
						break;
					case DataType.SystemUInt16:
						{
							UInt16 value = ReadShort();
							result.Add(new RichText(string.Format(format, bs.Description, value), Col.White));
							if (stored != null)
							{
								stored.Add(bs.Description, (int)value);
							}
						}
						break;
					case DataType.SystemInt16:
						{
							Int16 value = ReadSignedShort();
							result.Add(new RichText(string.Format(format, bs.Description, value), Col.White));
							if (stored != null)
							{
								stored.Add(bs.Description, (int)value);
							}
						}
						break;
					case DataType.SystemUInt32:
						{
							UInt32 value = ReadInteger();
							result.Add(new RichText(string.Format(format, bs.Description, value), Col.White));
							if (stored != null)
							{
								if (value > 0xFFFF)
								{
									// delete high order bytes
									value = value % 0xFFFF;
								}
								stored.Add(bs.Description, (int)value);
							}
						}
						break;
					case DataType.SystemInt32:
						{
							Int32 value = ReadSignedInteger();
							result.Add(new RichText(string.Format(format, bs.Description, value), Col.White));
							if (stored != null)
							{
								stored.Add(bs.Description, value);
							}
						}
						break;
					case DataType.SystemInt64:
						result.Add(new RichText(string.Format(format, bs.Description, ReadSignedLong()), Col.White));
						break;
					case DataType.ByteArray:
						{
							var byteString = ReadByteString(bs.Length);
							result.Add(new RichText(string.Format(format, bs.Description, byteString.ToString()), Col.White));
						}
						break;

					case DataType.Filetime:
						{
							long fileTime = ReadSignedLong();
							result.Add(new RichText(string.Format(format, bs.Description, WindowsDataTypes.ConvertFileTime(fileTime)), Col.White));
						}
						break;

					default:
						throw new NotFiniteNumberException(bs.DataType.ToString());
				}
			}

			return result;
		}

		private void Present(IList<RichText> result, string description, int length)
		{
			if (length == 2)
			{
				result.Add(new RichText(string.Format("{0,32} = {1}" + Environment.NewLine, description, ReadSignedShort()), Col.White));
			}
			else if (length == 4)
			{
				result.Add(new RichText(string.Format("{0,32} = {1}" + Environment.NewLine, description, ReadSignedInteger()), Col.White));
			}
			//else
			//{
			//	result.Add(new RichText(string.Format("{0,32} = ", description), Col.White));
			//	var bs = ReadByteString(length);
			//	bs.GetRichTextDump(result);
			//	result.Add(new RichText(Environment.NewLine, Col.White));
			//}
		}
		
		private string Calculation()
		{
			var stored = new Dictionary<string, int>();
			stored.Add("HorizontalPixel", 40);
			stored.Add("VerticalPixel", 30);

			string formule = "3 * HorizontalPixel * VerticalPixel ";

			bool firstValuePresent = false;
			bool rightValuePresent = false;
			bool variableFound = false;
			int leftValue = 0;
			int rightValue = 0;
			char operand = ' ';
			var sb = new StringBuilder();

			int maxLen = formule.Length;
			for (int i = 0; i < maxLen; i++)
			{
				char c = formule[i];
				if (Char.IsDigit(c))
				{
					if (firstValuePresent)
					{
						rightValue = 10 * rightValue + (int)(c - '0');
						rightValuePresent = true;
					}
					else
					{
						leftValue = 10 * leftValue + (int)(c - '0');
					}
				}
				else if (Char.IsLetter(c))
				{
					variableFound = true;
					sb.Append(c);
				}
				else if (Char.IsWhiteSpace(c))
				{
					if (firstValuePresent == false)
					{
						firstValuePresent = true;
					}
					if (variableFound)
					{
						string variableName = sb.ToString();
						int variable;

						if (!stored.TryGetValue(variableName, out variable))
						{
							throw new NotImplementedException(variableName);
						}
						if (firstValuePresent)
						{
							rightValue = variable;
							rightValuePresent = true;
						}
						else
						{
							leftValue = variable;
						}
						sb.Clear();
						variableFound = false;
					}
					if (rightValuePresent)
					{
						switch (operand)
						{
							case '+': leftValue += rightValue; break;
							case '-': leftValue += rightValue; break;
							case '*': leftValue *= rightValue; break;
							case '/': leftValue /= rightValue; break;
						}
						rightValue = 0;
						rightValuePresent = false;
					}
				}
				else if (c == '+' || c == '-' || c == '*' || c == '/')
				{
					operand = c;
				}
				else
				{
					throw new NotImplementedException();
				}
			}

			return leftValue.ToString();
		}

	}

}
