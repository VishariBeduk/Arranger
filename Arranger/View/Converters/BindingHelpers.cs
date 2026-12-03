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
		private static readonly SolidColorBrush newerBrush = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x4C, 0xD9, 0x64));
		private static readonly SolidColorBrush olderBrush = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xFF, 0x9F, 0x0A));
		private static readonly SolidColorBrush equalBrush = new SolidColorBrush(Colors.LightGray);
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
		/// Colours of StartVista's GetTextBoxPresentationColor.
		/// </summary>
		public static SolidColorBrush RichTextBrush(Arranger.Model.Binary.Col color)
		{
			switch (color)
			{
				case Arranger.Model.Binary.Col.White:
					return new SolidColorBrush(Colors.White);
				case Arranger.Model.Binary.Col.Red:
					return new SolidColorBrush(Colors.Red);
				case Arranger.Model.Binary.Col.Green:
					return new SolidColorBrush(Colors.LightGreen);
				case Arranger.Model.Binary.Col.Blue:
					return new SolidColorBrush(Colors.LightBlue);
				case Arranger.Model.Binary.Col.Brown:
					return new SolidColorBrush(Colors.Chocolate);
				case Arranger.Model.Binary.Col.Cyan:
					return new SolidColorBrush(Colors.DarkCyan);
				case Arranger.Model.Binary.Col.Gray:
					return new SolidColorBrush(Colors.LightGray);
				default:
					return new SolidColorBrush(Colors.DarkGray);
			}
		}
	}
}
