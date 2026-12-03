using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.Formats
{
	class ShellLinkFile : BinaryFileParser
	{
		public ShellLinkFile(FileInfo fi)
		{
			fileInfo = fi;
			SetLittleEndian();
		}

		static List<BinaryStructure> ShellLinkHeader = new List<BinaryStructure>()
		{
			new BinaryStructure("Header Size", DataType.SystemUInt32),
			new BinaryStructure("Link CLSID", DataType.ByteArray, 16),
			new BinaryStructure("Link Flags", DataType.ByteArray, 4),
			new BinaryStructure("File Attributes", DataType.ByteArray, 4),
			new BinaryStructure("Creation Time", DataType.Filetime),
			new BinaryStructure("Access Time", DataType.Filetime),
			new BinaryStructure("Write Time", DataType.Filetime),
			new BinaryStructure("File Size", DataType.SystemUInt32),
			new BinaryStructure("Icon Index", DataType.SystemInt32),
			new BinaryStructure("Show Command", DataType.SystemUInt32),
			new BinaryStructure("Hot Key", DataType.ByteArray, 2),
			new BinaryStructure("Reserved", DataType.ByteArray, 10)
		};

		static List<string> LinkFlags = new List<string>()
		{
			"HasLinkTargetIDList",
			"HasLinkInfo",
			"HasName",
			"HasRelativePath",
			"HasWorkingDir",
			"HasArguments",
			"HasIconLocation",
			"IsUnicode",
			"ForceNoLinkInfo",
			"HasExpString",
			"RunInSeparateProcess",
			"Unused1",
			"HasDarwinID",
			"RunAsUser",
			"HasExpIcon",
			"NoPidlAlias",
			"Unused2",
			"RunWithShimLayer",
			"ForceNoLinkTrack",
			"EnableTargetMetadata",
			"DisableLinkPathTracking",
			"DisableKnownFolderTracking",
			"DisableKnownFolderAlias",
			"AllowLinkToLink",
			"UnaliasOnSave",
			"PreferEnvironmentPath",
			"KeepLocalIDListForUNCTarget"
		};

		public override IList<RichText> GetInterpretation()
		{
			var result = new List<RichText>();

			result.AddRange(Parse(ShellLinkHeader, null));

			BitString linkFlags = ReadBitString(4);
			linkFlags.Parse(LinkFlags);
			result.Add(new RichText(string.Format(format, "LinkFlags", linkFlags.ToString()), Col.White));
			
			return result;
		}
	}
}
