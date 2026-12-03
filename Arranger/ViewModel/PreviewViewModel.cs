using Arranger.Model;
using Arranger.Model.Binary;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.ViewModel
{
	public enum ContentViewModes
	{
		PreviewMode,
		BinaryMode,
		FullTextMode,
		TextMode,
		PropertiesMode
	}

	public enum ContentPresentationModes
	{
		None,
		MonochromeText,
		ColoredText,
		Image
	}

	/// <summary>
	/// Middle pane. Ported from StartVista FileExplorerViewModel.PreparePreview, with the same 5 modes.
	/// </summary>
	public class PreviewViewModel : ObservableObject
	{
		private const int MaxTextLength = 1_000_000;

		private FileInfo file;
		private int requestNumber; // drops results of a file that is no longer selected

		/// <summary>
		/// Raised with coloured lines for Binary and Properties mode; the view fills its RichTextBlock
		/// (a RichTextBlock's content cannot be bound).
		/// </summary>
		public event Action<IList<RichText>, double, bool> RichContentReady;

		public void Show(FileInfo fi)
		{
			file = fi;
			_ = PrepareAsync();
		}

		public void Clear()
		{
			file = null;
			requestNumber++;
			TextPreview = string.Empty;
			ImagePreview = null;
			PresentationMode = ContentPresentationModes.None;
		}

		/// <summary>
		/// Release the image before the file is moved or deleted.
		/// </summary>
		public void Release()
		{
			Clear();
		}

		private ContentViewModes viewMode = ContentViewModes.PreviewMode;
		public ContentViewModes ViewMode
		{
			get => viewMode;
			set
			{
				if (SetProperty(ref viewMode, value))
				{
					OnPropertyChanged(nameof(ViewModeIndex));
					_ = PrepareAsync();
				}
			}
		}

		/// <summary>
		/// For the Segmented control: Preview, Binary, Full text, Extracted text, Properties.
		/// </summary>
		public int ViewModeIndex
		{
			get => (int)viewMode;
			set
			{
				if (value >= 0 && value <= (int)ContentViewModes.PropertiesMode)
				{
					ViewMode = (ContentViewModes)value;
				}
			}
		}

		private ContentPresentationModes presentationMode = ContentPresentationModes.None;
		public ContentPresentationModes PresentationMode
		{
			get => presentationMode;
			private set
			{
				if (SetProperty(ref presentationMode, value))
				{
					OnPropertyChanged(nameof(ShowMonochromeText));
					OnPropertyChanged(nameof(ShowColoredText));
					OnPropertyChanged(nameof(ShowImage));
				}
			}
		}

		public bool ShowMonochromeText => presentationMode == ContentPresentationModes.MonochromeText;
		public bool ShowColoredText => presentationMode == ContentPresentationModes.ColoredText;
		public bool ShowImage => presentationMode == ContentPresentationModes.Image;

		private string textPreview = string.Empty;
		public string TextPreview
		{
			get => textPreview;
			private set => SetProperty(ref textPreview, value ?? string.Empty);
		}

		private BitmapImage imagePreview;
		public BitmapImage ImagePreview
		{
			get => imagePreview;
			private set => SetProperty(ref imagePreview, value);
		}

		private bool useProportionalFont = true;
		public bool UseProportionalFont
		{
			get => useProportionalFont;
			private set
			{
				if (SetProperty(ref useProportionalFont, value))
				{
					OnPropertyChanged(nameof(Font));
					OnPropertyChanged(nameof(TextSize));
				}
			}
		}

		private static readonly FontFamily proportionalFont = new FontFamily("Segoe UI");
		private static readonly FontFamily nonProportionalFont = new FontFamily("Lucida Console");

		public FontFamily Font => useProportionalFont ? proportionalFont : nonProportionalFont;
		public double TextSize => useProportionalFont ? 13 : 11;

		private bool isBusy;
		public bool IsBusy
		{
			get => isBusy;
			private set => SetProperty(ref isBusy, value);
		}

		private async Task PrepareAsync()
		{
			int request = ++requestNumber;
			FileInfo fi = file;
			if (fi == null)
			{
				return;
			}

			try
			{
				IsBusy = true;
				var fp = new FileProcessing(fi);

				switch (viewMode)
				{
					case ContentViewModes.PreviewMode:
						if (fp.IsImageFile)
						{
							BitmapImage image = fp.GetImageContent(); // UI thread
							if (request == requestNumber)
							{
								ImagePreview = image;
								PresentationMode = ContentPresentationModes.Image;
							}
						}
						else
						{
							string text = await Task.Run(() => fp.GetTextContent());
							ShowText(request, text, true);
						}
						break;

					case ContentViewModes.BinaryMode:
						if (fp.BinaryParserAvailable)
						{
							var (result, dump, valid) = await Task.Run(() =>
							{
								if (!fp.ValidContent)
								{
									return ((IList<RichText>)null, (string)null, false);
								}
								return (fp.GetInterpretation(), fp.GetDump(), true);
							});

							var lines = new List<RichText>();
							if (valid)
							{
								if (result != null)
								{
									lines.AddRange(result);
								}
								lines.Add(new RichText(dump ?? string.Empty, Col.Green));
							}
							else
							{
								lines.Add(new RichText("Invalid content", Col.Red));
							}
							ShowRich(request, lines, 11, false);
						}
						else
						{
							string dump = await Task.Run(() =>
							{
								var sb = new StringBuilder();
								foreach (string line in fp.GetBinaryDump())
								{
									sb.AppendLine(line);
								}
								return sb.ToString();
							});
							ShowText(request, dump, false);
						}
						break;

					case ContentViewModes.FullTextMode:
						ShowText(request, await Task.Run(() => fp.GetFullTextContent()), true);
						break;

					case ContentViewModes.TextMode:
						ShowText(request, await Task.Run(() => fp.GetTextContent()), true);
						break;

					case ContentViewModes.PropertiesMode:
						IList<RichText> props = await Task.Run(() => fp.GetRichProperties());
						ShowRich(request, props, 13, true);
						break;
				}
			}
			catch (Exception e)
			{
				Model.Support.ErrorCollector.Instance.Write(e.Message);
			}
			finally
			{
				if (request == requestNumber)
				{
					IsBusy = false;
				}
			}
		}

		private void ShowText(int request, string text, bool proportional)
		{
			if (request != requestNumber)
			{
				return;
			}
			text = text ?? string.Empty;
			if (text.Length > MaxTextLength)
			{
				text = text.Substring(0, MaxTextLength) + Environment.NewLine + Environment.NewLine + "  preview break ...";
			}
			ImagePreview = null;
			UseProportionalFont = proportional;
			TextPreview = text;
			PresentationMode = ContentPresentationModes.MonochromeText;
		}

		private void ShowRich(int request, IList<RichText> lines, double fontSize, bool proportional)
		{
			if (request != requestNumber)
			{
				return;
			}
			ImagePreview = null;
			RichContentReady?.Invoke(lines ?? new List<RichText>(), fontSize, proportional);
			PresentationMode = ContentPresentationModes.ColoredText;
		}
	}
}
