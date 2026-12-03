using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	//public class BitStructure
	//{
	//	public string Description { get; set; }
	//	public bool Value { get; set; }
	//}

	
	class BitString
	{
		private List<KeyValuePair<string, bool>> Content;
		private byte[] Raw;
		private bool Valid;

		public int Length
		{
			get;
			private set;
		}

		public BitString(int length)
		{
			Content = new List<KeyValuePair<string, bool>>();
			Raw = new byte[length];
			Length = length;

		}

		public object this[int index]
		{
			get
			{
				return (Raw[index]);
			}
			set
			{
				Raw[index] = (byte)value;
			}
		}

		public bool Parse (List<string> content)
		{
			Valid = (Content.Count() <= 8 * Raw.Count());

			if (Valid)
			{
				int byteCount = Raw.Count();
				int bytePosition = 0;
				int mask = 7;

				foreach (string description in content)
				{
					if (mask == 0)
					{
						mask = 7;
						bytePosition += 1;
					}
					else
					{
						mask -= 1;
					}
					bool val = ((Raw[bytePosition] & (0x01 << mask)) > 0);
					Content.Add(new KeyValuePair<string, bool>(description, val));
				}
			}

			return Valid;
		}

		public override string ToString()
		{
			string [] sa = Content.Where(x => x.Value == true).Select(x => x.Key).ToArray();
			return string.Join(", ", sa);

			//	var sb = new StringBuilder();
			//	foreach (KeyValuePair<string, bool> kvp in Content)
			//	{
			//		if (kvp.Value)
			//		{
			//			sb.AppendLine(string.Format("{0} = {1}}", kvp.Key, kvp.Value));
			//		}
			//	}
			//	return sb.ToString();
		}
	}
}
