using Arranger.ViewModel;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Arranger.View.Converters
{
	/// <summary>
	/// Functions used from x:Bind in MainWindow.xaml.
	/// </summary>
	public static class BindingHelpers
	{
		private static readonly SolidColorBrush newerBrush = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x6C, 0xCB, 0x8A));
		private static readonly SolidColorBrush olderBrush = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xF2, 0xB4, 0x5C));
		private static readonly SolidColorBrush equalBrush = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xA8, 0xB0, 0xBC));
		private static readonly SolidColorBrush noneBrush = new SolidColorBrush(Colors.Transparent);

		public static SolidColorBrush ComparisonBrush(DateComparison comparison)
		{
			switch (comparison)
			{
				case DateComparison.SourceNewer:
					return newerBrush;
				case DateComparison.SourceOlder:
					return olderBrush;
				case DateComparison.Equal:
					return equalBrush;
				default:
					return noneBrush;
			}
		}

		/// <summary>
		/// Returns Visibility directly: a bool-returning function binding to Visibility makes
		/// the XAML compiler emit an implicit cast referencing an undefined 'obj' (CS0103).
		/// </summary>
		public static Visibility IsVisible(DateComparison comparison)
		{
			return comparison != DateComparison.None ? Visibility.Visible : Visibility.Collapsed;
		}

		/// <summary>
		/// Colours of StartVista's GetTextBoxPresentationColor, softened for the dark theme.
		/// </summary>
		public static SolidColorBrush RichTextBrush(Arranger.Model.Binary.Col color)
		{
			switch (color)
			{
				case Arranger.Model.Binary.Col.White:
					return Rgb(0xE6, 0xE8, 0xEB);
				case Arranger.Model.Binary.Col.Red:
					return Rgb(0xFF, 0x7B, 0x72);
				case Arranger.Model.Binary.Col.Green:
					return Rgb(0x7E, 0xE7, 0x87);
				case Arranger.Model.Binary.Col.Blue:
					return Rgb(0x79, 0xC0, 0xFF);
				case Arranger.Model.Binary.Col.Brown:
					return Rgb(0xE3, 0xA0, 0x5B);
				case Arranger.Model.Binary.Col.Cyan:
					return Rgb(0x56, 0xD4, 0xDD);
				case Arranger.Model.Binary.Col.Gray:
					return Rgb(0xB1, 0xBA, 0xC4);
				default:
					return Rgb(0x6E, 0x76, 0x81);
			}
		}

		private static SolidColorBrush Rgb(byte r, byte g, byte b)
		{
			return new SolidColorBrush(ColorHelper.FromArgb(0xFF, r, g, b));
		}
	}
}
