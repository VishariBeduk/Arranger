using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	/// <summary>
	/// Standard Numeric Format Strings
	/// http://msdn.microsoft.com/en-us/library/dwhawy9k.aspx
	/// 
	/// Custom Numeric Format Strings
	/// http://msdn.microsoft.com/en-us/library/0c899ak8.aspx
	/// </summary>
	class WindowsDataTypes
	{
		/// <summary>
		/// [MS-DTYP].pdf
		/// 2.3.3 FILETIME
		/// http://msdn.microsoft.com/en-us/library/System.Runtime.InteropServices.ComTypes.FILETIME.aspx
		/// </summary>
		/// <param name="dwLowDateTime"></param>
		/// <param name="dwHighDateTime"></param>
		/// <returns></returns>
		public static String ConvertFileTime(long fileTime)
		{
			DateTime dte = DateTime.FromFileTime(fileTime);

			return dte.ToString("yyyy-MM-dd HH:mm:ss");
		} 
	}
}
