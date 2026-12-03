using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Arranger.Model.Binary
{
	public class ByteString
	{
		private byte[] Value;
		private bool EndianSwap;

		public int Length
		{
			get;
			private set;
		}

		public void SetBigEndian()
		{
			EndianSwap = true;
		}

		public void SetLittleEndian()
		{
			EndianSwap = false;
		}

		public ByteString()
		{
			Length = 0;
			EndianSwap = true;
		}

		public ByteString(int length)
		{
			Value = new byte [length];
			Length = length;
			EndianSwap = true;
		}

		public ByteString(byte [] buffer, int offset, int length, bool endianSwap = true)
		{
			Value = new byte [length];
			Length = length;
			for (int i = 0; i < length; i++)
			{
				Value[i] = buffer[offset + i];
			}
			this.EndianSwap = endianSwap;
		}

		public void Create(byte[] buffer, int offset, int length)
		{
			Value = new byte [length];
			Length = length;
			for (int i = 0; i < length; i++)
			{
				Value[i] = buffer[offset + i];
			}
		}

		public byte this[int index]
		{
			get
			{
				return (Value[index]);
			}
			set
			{
				Value[index] = (byte)value;
			}
		}

		public byte GetByte(int position)
		{
			return Value[position];
		}

		public UInt16 GetShort(int position)
		{
			byte[] word = new byte[2];
			if (EndianSwap)
			{
				word[1] = Value[position];		// read as big endian
				word[0] = Value[position + 1];
			}
			else
			{
				word[0] = Value[position];		// read as little endian on this little endian PC
				word[1] = Value[position + 1];
			}

			return BitConverter.ToUInt16(word, 0);
		}

		public UInt32 GetLong(int position)
		{
			byte[] word = new byte[4];
			if (EndianSwap)
			{
				word[3] = Value[position];		// read as big endian
				word[2] = Value[position + 1];
				word[1] = Value[position + 2];
				word[0] = Value[position + 3];
			}
			else
			{
				word[0] = Value[position];		// read as big endian on this little endian PC
				word[1] = Value[position + 1];
				word[2] = Value[position + 2];
				word[3] = Value[position + 3];
			}

			return BitConverter.ToUInt32(word, 0);
		}

		public int GetSignedLong(int position)
		{
			byte[] word = new byte[4];
			if (EndianSwap)
			{
				word[3] = Value[position];		// read as big endian
				word[2] = Value[position + 1];
				word[1] = Value[position + 2];
				word[0] = Value[position + 3];
			}
			else
			{
				word[0] = Value[position];		// read as big endian on this little endian PC
				word[1] = Value[position + 1];
				word[2] = Value[position + 2];
				word[3] = Value[position + 3];
			}

			return BitConverter.ToInt32(word, 0);
		}

		public ByteString GetByteString(int position, int length)
		{
			ByteString bs = new ByteString(Value, position, length);
			return bs;
		}

		public override string ToString()
		{
			var sb = new StringBuilder(Length * 2);
			for (int i = 0; i < Length; i++)
			{
				byte c = Value[i];
				if (c < 0x20 || c > 0x7E)
				{
					sb.Append(string.Format("[{0:X2}]", Value[i]));
				}
				else
				{
					char ch = (char)c;
					sb.Append(string.Format("{0}", ch));
				}
			}
			return sb.ToString();
		}

		public void GetRichTextDump(IList<RichText> result, bool narrow = true)
		{
			Col color = Col.White;
			var s = new StringBuilder();
			int i = 0;
			while (i < Length)
			{
				byte c = Value[i];
				if (c == 0x00 || c == 0x20)
				{
					int num = 1;
					while ((i + num < Length) && (c == Value[i + num]))
					{
						num++;
					}
					if (num > 5)
					{
						result.Add(new RichText(s.ToString(), color));
						color = Col.Blue;
						s.Clear();
						s.Append(Environment.NewLine + string.Format("{0} x {1}", num, (c == 0x00 ? "NULL" : "SPACE")) + Environment.NewLine);
						i += num;
						continue;
					}
					else if (num > 1)
					{
						if (color != Col.Brown)
						{
							result.Add(new RichText(s.ToString(), color));
							color = Col.Brown;
							s.Clear();
						}
						s.Append(string.Format("{0:X2}", Value[i]));
						i += num;
						continue;
					}
				}
				if (IsCrap(c, narrow))
				{
					if (color != Col.Brown)
					{
						result.Add(new RichText(s.ToString(), color));
						color = Col.Brown;
						s.Clear();
					}
					s.Append(string.Format("{0:X2}", Value[i]));
				}
				else
				{
					if (color != Col.Cyan)
					{
						result.Add(new RichText(s.ToString(), color));
						color = Col.Cyan;
						s.Clear();
					}
					char ch = (char)c;
					s.Append(string.Format("{0}", ch));
				}

				i++;
			}
			result.Add(new RichText(s.ToString(), color));
		}

		private bool IsCrap(byte c, bool narrow)
		{
			if (narrow)
			{
				if (c < 0x30 || c > 0x7A)
					return true;
				// Due to actual implementation in CRL, the use of switch is highly efficient
				switch (c)
				{
					case 0x3A:
					case 0x3B:
					//				case 0x3C:
					case 0x3D:
					//				case 0x3E:
					case 0x3F:
					case 0x40:
					case 0x5B:
					case 0x5C:
					case 0x5D:
					case 0x5E:
					case 0x5F:
					case 0x60:
						return true;
					default:
						return false;
				}
			}
			else
			{
				return (c < 0x20);
			}
		}

		public string GetPresentation(int discard)
		{
			var sb = new StringBuilder(Length * 2);
			for (int i = 0; i < Length - discard; i++)
			{
				sb.Append(string.Format("{0:X2}", Value[i]));
			}
			return sb.ToString();
		}

		public bool Equals(string text)
		{
			bool equal = true;
			for (int i = 0; i < text.Length; i++)
			{
				char l = (char)Value[i];
				char r = text[i];
				if (l != r)
				{
					equal = false;
					break;
				}
			}

			return equal;
		}

		public string GetExtractedText()
		{
			StringBuilder content = new StringBuilder();
			const int threshold = 5;

			bool textMode = false;
			StringBuilder line = new StringBuilder();
			int found = 0;

			for (int i = 0; i < Length; i++)
			{
				byte b = Value[i];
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
							line.Append(" | ");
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

			return content.ToString();
		}

	}
}
