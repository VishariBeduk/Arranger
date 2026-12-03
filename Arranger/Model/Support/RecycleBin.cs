using System;
using System.IO;

namespace Arranger.Model.Support
{
	public static class RecycleBin
	{
		/// <summary>
		/// Sends a file to the Recycle Bin, without confirmation dialogs. Returns true when the file is gone.
		/// </summary>
		public static bool Send(string fullPath)
		{
			var op = new NativeMethods.SHFILEOPSTRUCT
			{
				wFunc = NativeMethods.FO_DELETE,
				pFrom = fullPath + '\0', // list must end with a double null; the marshaller adds the second one
				fFlags = (ushort)(NativeMethods.FOF_ALLOWUNDO | NativeMethods.FOF_NOCONFIRMATION | NativeMethods.FOF_SILENT | NativeMethods.FOF_NOERRORUI)
			};

			int result = NativeMethods.SHFileOperation(ref op);
			if (result != 0 || op.fAnyOperationsAborted || File.Exists(fullPath))
			{
				ErrorCollector.Instance.Write("Unable to move " + fullPath + " to the Recycle Bin (code 0x" + result.ToString("X") + ")");
				return false;
			}
			return true;
		}
	}
}
