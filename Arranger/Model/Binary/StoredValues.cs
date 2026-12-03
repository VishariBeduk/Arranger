using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary
{
	class StoredValues
	{
		private Dictionary<string, int> memory;

		public StoredValues()
		{
			memory = new Dictionary<string, int>();
		}

		public void Add(string key, int value)
		{
			memory.Add(key, value);
		}

		public int this[string key]
		{
			get
			{
				return (memory[key]);
			}
			set
			{
				memory[key] = value;
			}
		}

		public override string ToString()
		{
			var sb = new StringBuilder();

			foreach (KeyValuePair<string, int> kvp in memory)
			{
				sb.AppendLine(string.Format("{0} = {1}", kvp.Key, kvp.Value));
			}

			return sb.ToString();
		}
	}
}
