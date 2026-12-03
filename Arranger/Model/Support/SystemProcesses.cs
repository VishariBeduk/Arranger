using System;
using System.Diagnostics;


namespace Arranger.Model.Support
{
	public class SystemProcesses
	{
		static public void LaunchStandardApplication(string applicationName, string workingDirectory, string arguments)
		{
			try
			{
				var pr = new Process();
				pr.StartInfo.FileName = applicationName;
				pr.StartInfo.UseShellExecute = true;
				if (!String.IsNullOrEmpty(workingDirectory))
				{
					pr.StartInfo.WorkingDirectory = workingDirectory;
				}
				if (!String.IsNullOrEmpty(arguments))
				{
					pr.StartInfo.Arguments = arguments;
				}
				pr.Start();
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write(e.Message);

			}
		}

		static public void LaunchFileWithAssociateApplication(string fileName)
		{
			try
			{
				var psi = new System.Diagnostics.ProcessStartInfo(fileName) { UseShellExecute = true };
				System.Diagnostics.Process.Start(psi);
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write(e.Message);
			}
		}
	}
}
