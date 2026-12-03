using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	public enum Col
	{
		White,
		Red,
		Green,
		Blue,
		Brown,
		Cyan,
		Gray
	};

	public class RichText
	{
		public string Text
		{
			get;
			set;
		}

		public Col Color
		{
			get;
			set;
		}

		public RichText()
		{
			Text = string.Empty;
			Color = Col.Blue;
		}

		public RichText(string t, Col c)
		{
			Text = t;
			Color = c;
		}
	}
}
