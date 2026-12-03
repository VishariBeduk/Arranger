using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Support
{
	public interface IErrorPresenter
	{
		void Write(string message);
	}
}
