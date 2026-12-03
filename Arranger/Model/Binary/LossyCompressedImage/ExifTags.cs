using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.LossyCompressedImage
{
	class ExifTags
	{
		static private IDictionary<UInt32, string> descriptions = new Dictionary<UInt32, string>()
		{
			// Nikon specific

			{ 0x0001, "MakerNoteVersion" },
			{ 0x0002, "ISO" },
			{ 3, "Colour Mode" },
			{ 4, "Quality" },
			{ 5, "White Balance" },
			{ 6, "Sharpening" },
			{ 7, "Focus Mode" },
			{ 8, "Flash Setting" },
			{ 9, "Auto Flash Mode" },
			{ 11, "White Balance Bias Value" },
			{ 12, "White Balance Red, Blue Coefficients" },
			{ 0x000e, "ExposureDifference" },
			{ 15, "ISO Selection?" },
			{ 0x0011, "NikonPreview" },
			{ 0x0012, "FlashExposureComp" },
			{ 19, "ISO Speed Requested" },
			{ 22, "Photo corner coordinates" },
			{ 24, "Flash Bracket Compensation Applied" },
			{ 25, "AE Bracket Compensation Applied" },
			{ 0x001d, "SerialNumber" },
			{ 128, "Image Adjustment?" },
			{ 129, "Tone Compensation (Contrast)" },
			{ 130, "Auxiliary Lens (Adapter)" },
			{ 131, "Lens Type" },
			{ 132, "Lens Min/Max Focal Length, Max Aperture" },
			{ 133, "Manual Focus Distance" },
			{ 134, "Digital Zoom Factor" },
			{ 135, "Flash Used" },
			{ 136, "Auto Focus Area" },
			{ 137, "Bracketing & Shooting Mode" },
			{ 141, "Colour Mode" },
			{ 143, "Scene Mode" },
			{ 144, "Lighting Type" },
			{ 146, "Hue Adjustment" },
			{ 0x0093, " NEF Compression" },
			{ 148, "Saturation" },
			{ 149, "Noise Reduction" },
			{ 0x0096, "Linearization table" },
			{ 0x0097, "Color Balance" },
			{ 0x00a7, "ShutterCount" },
			{ 169, "Image optimisation" },
			{ 170, "Saturation" },
			{ 171, "Digital Vari-Program" }, 

			// TIFF
			{ 0x0100, "Image width" },
			{ 0x0101, "Image length" },
			{ 0x0102, "Bits per sample" },
			{ 0x0103, "Compression" },
			{ 0x0106, "Photometric" },
			{ 0x0107, "Thresh holding" },
			{ 0x0108, "Cell width" },
			{ 0x0109, "Cell length" },
			{ 0x010A, "Fill order" },
			{ 0x0111, "Strip offsets" },
			{ 0x0115, "Samples per pixel" },
			{ 0x0116, "Rows per strip" },
			{ 0x0117, "Strip byte counts" },
			{ 0x0118, "Min sample value" },
			{ 0x0119, "Max sample value" },
			{ 0x011C, "Planar config" },
			{ 0x0120, "Free offsets" },
			{ 0x0121, "Free byte counts" },
			{ 0x0122, "Gray response unit" },
			{ 0x0123, "Gray response curve" },
			{ 0x013C, "Host computer" },
			{ 0x0140, "Color map" },
			{ 0x0152, "Extra samples" },

			// Tags used by IFD0 (main image)
			{ 0x010e, "ImageDescription" },
			{ 0x010f, "Make" },
			{ 0x0110, "Model" },
			{ 0x0112, "Orientation" },
			{ 0x011a, "XResolution" },
			{ 0x011b, "YResolution" },
			{ 0x0128, "ResolutionUnit" },
			{ 0x0131, "Software" },
			{ 0x0132, "DateTime" },
			{ 0x013e, "WhitePoint" },
			{ 0x013f, "PrimaryChromaticities" },
			{ 0x0211, "YCbCrCoefficients" },
			{ 0x0213, "YCbCrPositioning" },
			{ 0x0214, "ReferenceBlackWhite" },
			{ 0x8298, "Copyright" },
			{ 0x8769, "ExifOffset" },

			// Tags used by Exif SubIFD
			{ 0x829a, "ExposureTime" },
			{ 0x829d, "FNumber" },
			{ 0x8822, "ExposureProgram" },
			{ 0x8827, "ISOSpeedRatings" },
			{ 0x9000, "ExifVersion" },
			{ 0x9003, "DateTimeOriginal" },
			{ 0x9004, "DateTimeDigitized" },
			{ 0x9101, "ComponentsConfiguration" },
			{ 0x9102, "CompressedBitsPerPixel" },
			{ 0x9201, "ShutterSpeedValue" },
			{ 0x9202, "ApertureValue" },
			{ 0x9203, "BrightnessValue" },
			{ 0x9204, "ExposureBiasValue" },
			{ 0x9205, "MaxApertureValue" },
			{ 0x9206, "SubjectDistance" },
			{ 0x9207, "MeteringMode" },
			{ 0x9208, "LightSource" },
			{ 0x9209, "Flash" },
			{ 0x920a, "FocalLength" },
			{ 0x927c, "MakerNote" },
			{ 0x9286, "UserComment" },
			{ 0x9290, "SubsecTime" },
			{ 0x9291, "SubsecTimeOriginal" },
			{ 0x9292, "SubsecTimeDigitized" },
			{ 0xa000, "FlashPixVersion" },
			{ 0xa001, "ColorSpace" },
			{ 0xa002, "ExifImageWidth" },
			{ 0xa003, "ExifImageHeight" },
			{ 0xa004, "RelatedSoundFile" },
			{ 0xa005, "ExifInteroperabilityOffset" },
			{ 0xa20e, "FocalPlaneXResolution" },
			{ 0xa20f, "FocalPlaneYResolution" },
			{ 0xa210, "FocalPlaneResolutionUnit" },
			{ 0xa215, "ExposureIndex" },
			{ 0xa217, "SensingMethod" },
			{ 0xa300, "FileSource" },
			{ 0xa301, "SceneType" },
			{ 0xa302, "CFAPattern" },


			// Misc Tags
			{ 0x00fe, "NewSubfileType" },
			{ 0x00ff, "SubfileType" },
			{ 0x012d, "TransferFunction" },
			{ 0x013b, "Artist" },
			{ 0x013d, "Predictor" },
			{ 0x0142, "TileWidth" },
			{ 0x0143, "TileLength" },
			{ 0x0144, "TileOffsets" },
			{ 0x0145, "TileByteCounts" },
			{ 0x014a, "SubIFDs" },
			{ 0x015b, "JPEGTables" },
			{ 0x828d, "CFARepeatPatternDim" },
			{ 0x828e, "CFAPattern" },
			{ 0x828f, "BatteryLevel" },
			{ 0x83bb, "IPTC/NAA" },
			{ 0x8773, "InterColorProfile" },
			{ 0x8824, "SpectralSensitivity" },
			{ 0x8825, "GPSInfo" },
			{ 0x8828, "OECF" },
			{ 0x8829, "Interlace" },
			{ 0x882a, "TimeZoneOffset" },
			{ 0x882b, "SelfTimerMode" },
			{ 0x920b, "FlashEnergy" },
			{ 0x920c, "SpatialFrequencyResponse" },
			{ 0x920d, "Noise" },
			{ 0x9211, "ImageNumber" },
			{ 0x9212, "SecurityClassification" },
			{ 0x9213, "ImageHistory" },
			{ 0x9214, "SubjectLocation" },
			{ 0x9215, "ExposureIndex" },
			{ 0x9216, "TIFF/EPStandardID" },
			{ 0xa20b, "FlashEnergy" },
			{ 0xa20c, "SpatialFrequencyResponse" },
			{ 0xa214, "SubjectLocation" },

			{ 0xA401, "CustomRendered" },
			{ 0xA402, "ExposureMode" },
			{ 0xA403, "WhiteBalance" },
			{ 0xA404, "DigitalZoomRatio" },
			{ 0xA405, "FocalLengthIn35mmFilm" },
			{ 0xA406, "SceneCaptureType" },
			{ 0xA407, "GainControl" },
			{ 0xA408, "Contrast" },
			{ 0xA409, "Saturation" },
			{ 0xA40A, "Sharpness" },
			{ 0xA40B, "DeviceSettingDescription" },
			{ 0xA40C, "SubjectDistanceRange" },
			{ 0xA420, "ImageUniqueID" }
		};

		static public string GetDescription(UInt32 tag)
		{
			string desc;

			if (!descriptions.TryGetValue(tag, out desc))
			{
				desc = string.Format("Unknown tag {0:X8} ", tag);
			}
			Debug.Assert(desc != null, "Descriptor null");

			return desc;
		}

	}
}
