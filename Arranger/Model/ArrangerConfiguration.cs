using System.Collections.Generic;

namespace Arranger.Model
{
	/// <summary>
	/// The pre-defined destination folder structure, relative to &lt;disk&gt;:\Structured.
	/// Folders without children are categories: files go into a year folder below them.
	/// </summary>
	public class ArrangerConfiguration
	{
		public List<ConfigurationFolder> Folders { get; set; } = new List<ConfigurationFolder>();
	}

	public class ConfigurationFolder
	{
		public string Name { get; set; }
		public List<ConfigurationFolder> Children { get; set; } = new List<ConfigurationFolder>();
	}
}
