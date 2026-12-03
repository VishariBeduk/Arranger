using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Arranger.Model.Binary;

namespace Arranger.Model.Binary.LossyCompressedImage
{
	class StartOfScan
	{
		public static void Interpret(ByteString data, IList<RichText> result)
		{
			try
			{
				string t = string.Format("\tComponents in scan = {0}", data.GetByte(0));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tComponent selector = {0}", data.GetByte(1));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tHuffman table selector = {0}", data.GetByte(2));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tComponent selector = {0}", data.GetByte(3));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tHuffman table selector = {0}", data.GetByte(4));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tComponent selector = {0}", data.GetByte(5));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tHuffman table selector = {0}", data.GetByte(6));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tScan start position in block = {0}", data.GetByte(7));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tScan end position in block = {0}", data.GetByte(8));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
				t = string.Format("\tSuccessive approximation = {0}", data.GetByte(9));
				result.Add(new RichText(t + Environment.NewLine, Col.Green));
			}
			catch (Exception)
			{
			}
		}
	}
}
