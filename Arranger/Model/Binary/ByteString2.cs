using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	public class ByteString2
	{
		private byte[] Value;

		public int Length
		{
			get;
			private set;
		}

		public ByteString2(int length)
		{
			Value = new byte [length];
			Length = length;
		}
	
		public object this[int index]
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

		public List<RichText> ToRichTextDump()
		{
			var result = new List<RichText>();

			Col color = Col.White;
			var s = new StringBuilder();
			for (int i = 0; i < Length; i++)
			{
				byte c = Value[i];
				if (c < 0x20 || c > 0x7E)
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
			}
			result.Add(new RichText(s.ToString(), color));

			return result;
		}

		public override string ToString()
		{
			var sb = new StringBuilder(Length * 2);
			for (int i = 0; i < Length; i++)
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
	}
}
