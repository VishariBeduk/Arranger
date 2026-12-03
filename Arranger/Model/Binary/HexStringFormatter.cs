using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	class HexStringFormatter
	{
		private const int lineSize = 32;

		public static string Print(byte[] byteContent)
		{
			var result = new StringBuilder();

			int linePos = 0;
			int bufferPos = 0;
			var hexData = new StringBuilder();
			var textData = new StringBuilder();
			foreach (byte c in byteContent)
			{
				if (linePos == 0)
				{
					result.Append($"{bufferPos:X8}  ");
				}

				hexData.Append($"{c:X2} ");
				textData.Append(c < 32 ? "." : Encoding.GetEncoding(1252).GetString(new[] { c }));
				linePos++;
				bufferPos++;

				if (linePos == lineSize)
				{
					result.AppendLine(hexData + " " + textData);
					hexData.Clear();
					textData.Clear();
					linePos = 0;
				}
			}

			for (int i = linePos; i < lineSize; i++)
			{
				hexData.Append("   ");
			}

			result.AppendLine(hexData + " " + textData);

			return result.ToString();
		}
	}
}
