using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.Formats
{
	class OutlookMessage : WindowsCompoundBinaryFile
	{
		public OutlookMessage(FileInfo fi)
		{
			fileInfo = fi;
		}

		public override IList<RichText> GetInterpretation()
		{
			var result = new List<RichText>();

			result.Add(new RichText("Outlook message file" + Environment.NewLine, Col.White));

			result.AddRange(base.GetInterpretation());

			return result;
		}
	}
}
