using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model
{

	public class FileExtensions
	{
		static List<string> ImageFileExtensions = new List<string>()
		{
			"jpg",
			"jpeg",
			"png",
			"gif",
			"bmp",
			"tif",
			"cr2",
			"nef",
			"rw2",
			"orf"
		};
		static List<string> TextFileExtensions = new List<string>()
		{
			"txt",
			"cs",
			"cpp",
			"h",
			"url",
			"ini",
			"log",
			"bat",
			"sql",
			"cmd",
			"inf",
			"js",
			"json",
			"reg",
			"xaml",
			"aspx",
			"php",
			"css",
			"rb",
			"xml",
			"config",
			"xsd",
			"xsx",
			"htm",
			"html",
			"mht",
			"xml",
			"config",
			"manifest",
			"edi",
			"ts",
			"scss",
			"ps1"
		};

		static public bool IsImageFile(string fileExtension)
		{
			if (fileExtension.Length < 3)
			{
				return false;
			}
			string raw = fileExtension.Substring(1).ToLower();
			return ImageFileExtensions.Contains(raw);
		}

		static public bool IsTextFile(string fileExtension)
		{
			if (fileExtension.Length < 2)
			{
				return false;
			}
			string raw = fileExtension.Substring(1).ToLower();
			return TextFileExtensions.Contains(raw);
		}
	}
}
