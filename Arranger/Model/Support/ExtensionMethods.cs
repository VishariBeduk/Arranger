using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Support
{
	public static class ExtensionMethods
	{
		public static int LimitedOn(this int value, int maximum)
		{
			if (value > maximum)
				return maximum;
			else
				return value;
		}
	}
}
