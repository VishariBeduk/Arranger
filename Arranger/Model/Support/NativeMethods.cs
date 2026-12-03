using System;
using System.Runtime.InteropServices;

namespace Arranger.Model.Support
{
	internal static class NativeMethods
	{
		internal const uint FO_DELETE = 0x0003;
		internal const ushort FOF_SILENT = 0x0004;
		internal const ushort FOF_NOCONFIRMATION = 0x0010;
		internal const ushort FOF_ALLOWUNDO = 0x0040;
		internal const ushort FOF_NOERRORUI = 0x0400;

		// x64 only (see csproj), so default packing is correct
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		internal struct SHFILEOPSTRUCT
		{
			public IntPtr hwnd;
			public uint wFunc;
			public string pFrom;
			public string pTo;
			public ushort fFlags;
			[MarshalAs(UnmanagedType.Bool)]
			public bool fAnyOperationsAborted;
			public IntPtr hNameMappings;
			public string lpszProgressTitle;
		}

		[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
		internal static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);
	}
}
