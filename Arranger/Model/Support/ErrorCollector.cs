using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Support
{
		public enum ErrorType
		{
			Always,
			Error,
			Warning,	// problem
			Calc,
			Info,		// user
			Pre,
			Post,
			Debug
		}

	public sealed class ErrorCollector
	{
		private static volatile ErrorCollector instance;
		private static object syncRoot = new Object();
		private IErrorPresenter errorPresenter = null;

		private ErrorCollector()
		{
		}

		public static ErrorCollector Instance
		{
			get
			{
				if (instance == null)
				{
					lock (syncRoot)
					{
						if (instance == null)
						{
							instance = new ErrorCollector();
						}
					}
				}

				return instance;
			}
		}

		private readonly List<string> pending = new List<string>();

		public void Configurate(IErrorPresenter ep)
		{
			errorPresenter = ep;
			List<string> queued;
			lock (syncRoot)
			{
				queued = new List<string>(pending);
				pending.Clear();
			}
			foreach (string message in queued)
			{
				errorPresenter?.Write(message);
			}
		}

		public void Write(string message)
		{
			if (errorPresenter != null)
			{
				errorPresenter.Write(message);
			}
			else
			{
				// No presenter yet (e.g. during startup): keep the message until one is configured
				lock (syncRoot)
				{
					pending.Add(message);
				}
				System.Diagnostics.Debug.WriteLine(message);
			}
		}
	}
}
