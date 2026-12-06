using Arranger.Model;
using Arranger.Model.Indexing;
using Arranger.Model.Support;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Arranger.ViewModel
{
	public enum DateComparison
	{
		None,
		SourceNewer,
		SourceOlder,
		Equal
	}

	public class MainViewModel : ObservableObject
	{
		public MainViewModel()
		{
			SourceRoots = new ObservableCollection<SourceNode>();
			DestinationRoots = new ObservableCollection<DestinationNode>();
			Preview = new PreviewViewModel();

			MoveCommand = new RelayCommand(OnMove, CanMove);
			ReplaceCommand = new RelayCommand(OnReplace, CanReplace);
			DeleteCommand = new RelayCommand(OnDelete, HasFile);
			ForkCommand = new RelayCommand(OnFork, HasFile);
			CheckCommand = new RelayCommand(OnCheck, CanCheck);
			RefreshCommand = new RelayCommand(Refresh);
		}

		public StartupContext Context { get; private set; }
		public PreviewViewModel Preview { get; }
		public ObservableCollection<SourceNode> SourceRoots { get; }
		public ObservableCollection<DestinationNode> DestinationRoots { get; }

		public RelayCommand MoveCommand { get; }
		public RelayCommand ReplaceCommand { get; }
		public RelayCommand DeleteCommand { get; }
		public RelayCommand ForkCommand { get; }
		public RelayCommand CheckCommand { get; }
		public RelayCommand RefreshCommand { get; }

		/// <summary>
		/// Raised when the view model changes the source selection (after M / R / D), so the view selects that node.
		/// </summary>
		public event Action<SourceNode> SourceSelectionRequested;

		/// <summary>
		/// Raised on the UI thread when C has found the registrations of the selected file, so the view shows them.
		/// </summary>
		public event Action<FileCheckResult> CheckCompleted;

		public string Title => Context == null ? "Arranger" : "Arranger - " + Context.SourceFolder;
		public string SourceHeader => Context == null ? "Source" : "Source  " + Context.SourceFolder;
		public string DestinationHeader => Context == null ? "Destination" : "Destination  " + Context.StructuredRoot;

		public void Start(StartupContext context)
		{
			Context = context;
			OnPropertyChanged(nameof(Title));
			OnPropertyChanged(nameof(SourceHeader));
			OnPropertyChanged(nameof(DestinationHeader));
			LoadTrees();
		}

		private void LoadTrees()
		{
			SourceRoots.Clear();
			DestinationRoots.Clear();
			SelectedSourceNode = null;
			SelectedDestinationNode = null;

			SourceRoots.Add(SourceNode.CreateRoot(Context.SourceFolder));
			DestinationRoots.Add(DestinationNode.CreateRoot(Context.StructuredRoot, ConfigurationHandler.Instance.Configuration));
		}

		/// <summary>
		/// F5: reread Arranger.json and the destination tree; in the source tree only the
		/// selected folder (or the folder of the selected file) and everything below it.
		/// </summary>
		public void Refresh()
		{
			if (Context == null)
			{
				return;
			}
			ConfigurationHandler.Instance.Reload();
			SelectedDestinationNode = null;
			DestinationRoots.Clear();
			DestinationRoots.Add(DestinationNode.CreateRoot(Context.StructuredRoot, ConfigurationHandler.Instance.Configuration));

			RefreshSource();
		}

		private void RefreshSource()
		{
			SourceNode root = SourceRoots.FirstOrDefault();
			if (root == null)
			{
				return;
			}
			if (!Directory.Exists(root.FullPath))
			{
				ErrorCollector.Instance.Write("The source folder " + root.FullPath + " no longer exists.");
				return;
			}

			SourceNode current = selectedSourceNode;
			SourceNode start = current ?? root;
			if (!start.IsFolder)
			{
				start = start.Parent;
			}
			// the folder itself may have been deleted or renamed outside the app
			while (start.Parent != null && (!start.IsAttachedTo(root) || !Directory.Exists(start.FullPath)))
			{
				start = start.Parent;
			}

			start.Refresh();

			if (current == null)
			{
				return;
			}
			if (current.IsAttachedTo(root))
			{
				Reselect(); // the file may have changed: update preview and target
			}
			else
			{
				SelectedSourceNode = start;
				SourceSelectionRequested?.Invoke(start);
			}
		}

		#region Selection

		private SourceNode selectedSourceNode;
		public SourceNode SelectedSourceNode
		{
			get => selectedSourceNode;
			set
			{
				if (SetProperty(ref selectedSourceNode, value))
				{
					OnPropertyChanged(nameof(SelectedFile));
					OnPropertyChanged(nameof(SelectedFileText));
					if (SelectedFile != null)
					{
						Preview.Show(SelectedFile);
					}
					else
					{
						Preview.Clear();
					}
					_ = UpdateTargetAsync();
				}
			}
		}

		public FileInfo SelectedFile => selectedSourceNode != null && !selectedSourceNode.IsFolder ? selectedSourceNode.File : null;

		public string SelectedFileText => SelectedFile?.FullName ?? "Select a file in the source tree";

		private DestinationNode selectedDestinationNode;
		public DestinationNode SelectedDestinationNode
		{
			get => selectedDestinationNode;
			set
			{
				if (SetProperty(ref selectedDestinationNode, value))
				{
					_ = UpdateTargetAsync();
				}
			}
		}

		private DestinationNode Category => selectedDestinationNode?.Category;

		#endregion

		#region Target and date comparison

		private int targetRequest;

		private string targetPath;
		public string TargetPath
		{
			get => targetPath;
			private set
			{
				if (SetProperty(ref targetPath, value))
				{
					OnPropertyChanged(nameof(TargetText));
				}
			}
		}

		private string targetMessage = string.Empty;

		public string TargetText => targetPath ?? targetMessage;

		private bool targetExists;
		public bool TargetExists
		{
			get => targetExists;
			private set => SetProperty(ref targetExists, value);
		}

		private string yearText = string.Empty;
		public string YearText
		{
			get => yearText;
			private set => SetProperty(ref yearText, value);
		}

		private string sourceDateText = string.Empty;
		public string SourceDateText
		{
			get => sourceDateText;
			private set => SetProperty(ref sourceDateText, value);
		}

		private string destinationDateText = string.Empty;
		public string DestinationDateText
		{
			get => destinationDateText;
			private set => SetProperty(ref destinationDateText, value);
		}

		/// <summary>
		/// Shown only when the dates are equal: then the size decides, bigger is better.
		/// </summary>
		private string sizeText = string.Empty;
		public string SizeText
		{
			get => sizeText;
			private set => SetProperty(ref sizeText, value);
		}

		private static string DescribeSizes(long source, long destination)
		{
			string verdict = source > destination ? "source is BIGGER"
				: source < destination ? "destination is BIGGER"
				: "same size";
			return "Size  source " + source.ToString("N0") + "    destination " + destination.ToString("N0")
				+ " bytes    " + verdict;
		}

		private DateComparison comparison = DateComparison.None;
		public DateComparison Comparison
		{
			get => comparison;
			private set
			{
				if (SetProperty(ref comparison, value))
				{
					OnPropertyChanged(nameof(ComparisonText));
				}
			}
		}

		public string ComparisonText
		{
			get
			{
				switch (comparison)
				{
					case DateComparison.SourceNewer:
						return "Source is NEWER";
					case DateComparison.SourceOlder:
						return "Source is OLDER";
					case DateComparison.Equal:
						return "EQUAL";
					default:
						return string.Empty;
				}
			}
		}

		private OriginalDate originalDate;

		private async Task UpdateTargetAsync()
		{
			int request = ++targetRequest;
			FileInfo fi = SelectedFile;
			DestinationNode category = Category;

			originalDate = null;
			targetMessage = string.Empty;
			TargetPath = null;
			TargetExists = false;
			YearText = string.Empty;
			SourceDateText = string.Empty;
			DestinationDateText = string.Empty;
			SizeText = string.Empty;
			Comparison = DateComparison.None;

			if (fi != null)
			{
				fi.Refresh();
				SourceDateText = "Source created  " + fi.CreationTime.ToString("yyyy/MM/dd  HH:mm:ss")
					+ "    modified  " + fi.LastWriteTime.ToString("yyyy/MM/dd  HH:mm:ss");
			}

			if (fi == null)
			{
				targetMessage = "Select a file in the source tree";
			}
			else if (category == null)
			{
				targetMessage = "Select a destination category (a configured folder without sub folders)";
			}
			else
			{
				OriginalDate od = await FileDating.GetOriginalDateAsync(fi);
				if (request != targetRequest)
				{
					return; // selection changed meanwhile
				}

				originalDate = od;
				YearText = "Year " + od.Year + "  (" + od.Source + " " + od.Date.ToString("yyyy/MM/dd") + ")";
				string path = FileOperations.BuildTargetPath(category.FullPath, od.Year, fi.Name);
				var target = new FileInfo(path);
				TargetExists = target.Exists;

				if (TargetExists)
				{
					DestinationDateText = "Destination created  " + target.CreationTime.ToString("yyyy/MM/dd  HH:mm:ss")
						+ "    modified  " + target.LastWriteTime.ToString("yyyy/MM/dd  HH:mm:ss");
					// LastWriteTime: CreationTime only tells which copy was made last
					Comparison = Compare(fi.LastWriteTime, target.LastWriteTime);
					if (Comparison == DateComparison.Equal)
					{
						SizeText = DescribeSizes(fi.Length, target.Length);
					}
				}
				TargetPath = path;
			}

			OnPropertyChanged(nameof(TargetText));
			NotifyCommands();
		}

		private static DateComparison Compare(DateTime source, DateTime destination)
		{
			// File systems differ in precision: FAT/exFAT store modified times in 2-second steps
			TimeSpan difference = source - destination;
			if (difference >= TimeSpan.FromSeconds(2))
			{
				return DateComparison.SourceNewer;
			}
			if (difference <= TimeSpan.FromSeconds(-2))
			{
				return DateComparison.SourceOlder;
			}
			return DateComparison.Equal;
		}

		#endregion

		#region Commands

		private void NotifyCommands()
		{
			MoveCommand.NotifyCanExecuteChanged();
			ReplaceCommand.NotifyCanExecuteChanged();
			DeleteCommand.NotifyCanExecuteChanged();
			ForkCommand.NotifyCanExecuteChanged();
			CheckCommand.NotifyCanExecuteChanged();
		}

		private bool HasFile()
		{
			return SelectedFile != null;
		}

		private bool CanMove()
		{
			return SelectedFile != null && TargetPath != null && originalDate != null && !TargetExists;
		}

		private bool CanReplace()
		{
			return SelectedFile != null && TargetPath != null && originalDate != null && TargetExists;
		}

		private void OnMove()
		{
			if (!CanMove())
			{
				return;
			}
			DestinationNode category = Category;
			int year = originalDate.Year;
			string source = SelectedFile.FullName;
			string target = TargetPath;

			Preview.Release();
			if (FileOperations.Move(source, target))
			{
				category.RegisterYearFolder(year);
				RemoveSelectedAndAdvance();
			}
			else
			{
				Reselect();
			}
		}

		private void OnReplace()
		{
			if (!CanReplace())
			{
				return;
			}
			string source = SelectedFile.FullName;
			string target = TargetPath;

			Preview.Release();
			if (FileOperations.Replace(source, target))
			{
				RemoveSelectedAndAdvance();
			}
			else
			{
				Reselect();
			}
		}

		private void OnDelete()
		{
			if (!HasFile())
			{
				return;
			}
			Preview.Release();
			if (FileOperations.Delete(SelectedFile.FullName))
			{
				RemoveSelectedAndAdvance();
			}
			else
			{
				Reselect();
			}
		}

		private void OnFork()
		{
			if (HasFile())
			{
				FileOperations.Fork(SelectedFile.FullName);
			}
		}

		private bool checking;

		private bool CanCheck()
		{
			return HasFile() && !checking;
		}

		/// <summary>
		/// C: checksum of the selected file and lookup of all its registrations in the FileIndexer database.
		/// </summary>
		private async void OnCheck()
		{
			if (!CanCheck())
			{
				return;
			}
			string path = SelectedFile.FullName;
			checking = true;
			CheckCommand.NotifyCanExecuteChanged();
			try
			{
				FileCheckResult result = await Task.Run(() => FileIndexRepository.Check(path));
				CheckCompleted?.Invoke(result);
			}
			catch (Exception ex)
			{
				ErrorCollector.Instance.Write("Check of " + path + " failed: " + ex.Message);
			}
			finally
			{
				checking = false;
				CheckCommand.NotifyCanExecuteChanged();
			}
		}

		private void RemoveSelectedAndAdvance()
		{
			SourceNode next = selectedSourceNode?.RemoveAndGetNext();
			SelectedSourceNode = next;
			SourceSelectionRequested?.Invoke(next);
		}

		private void Reselect()
		{
			// refresh preview and target after a failed operation
			SourceNode current = selectedSourceNode;
			selectedSourceNode = null;
			SelectedSourceNode = current;
		}

		#endregion

		#region Context menu

		public void CopyPath(string path)
		{
			ClipboardSupport.SetText(path);
		}

		public void OpenInExplorer(string path)
		{
			if (Directory.Exists(path))
			{
				SystemProcesses.LaunchStandardApplication("Explorer.exe", null, "/e,\"" + path + "\"");
			}
		}

		#endregion
	}
}
