using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using SkiaSharp;
using Waher.Content;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Lets the user choose a file on the phone for a contract's file parameter, and checks it against what the parameter
	/// and the user's server take before anything is sent.
	/// </summary>
	public static class ContractFilePicker
	{
		/// <summary>
		/// The most bytes read from a file when neither the parameter nor the server limits the size.
		/// </summary>
		private const long fallbackReadLimit = 50L * 1024 * 1024;

		/// <summary>
		/// Gets what a file parameter takes, together with the largest file the user's server takes.
		/// </summary>
		/// <param name="ContentType">The content type the parameter takes, or null.</param>
		/// <param name="MinSize">The smallest size, or null.</param>
		/// <param name="MaxSize">The largest size, or null.</param>
		/// <param name="MinWidth">The smallest width of a picture, or null.</param>
		/// <param name="MaxWidth">The largest width of a picture, or null.</param>
		/// <param name="MinHeight">The smallest height of a picture, or null.</param>
		/// <param name="MaxHeight">The largest height of a picture, or null.</param>
		/// <returns>The limits.</returns>
		public static ContractFileLimits LimitsOf(string? ContentType, int? MinSize, int? MaxSize, int? MinWidth, int? MaxWidth,
			int? MinHeight, int? MaxHeight)
		{
			long ServerMax = ServiceRef.TagProfile.HttpFileUploadMaxSize;

			return new ContractFileLimits(string.IsNullOrWhiteSpace(ContentType) ? null : ContentType.Trim(), MinSize, MaxSize,
				MinWidth, MaxWidth, MinHeight, MaxHeight, ServerMax > 0 ? ServerMax : null);
		}

		/// <summary>
		/// Lets the user choose a file, reads it, and checks it against the limits.
		/// </summary>
		/// <param name="Limits">What the parameter and the server take.</param>
		/// <returns>The file, or null when the user chose none.</returns>
		public static async Task<PickedContractFile?> PickAsync(ContractFileLimits Limits)
		{
			FileResult? Picked = await FilePicker.Default.PickAsync(new PickOptions()
			{
				PickerTitle = ServiceRef.Localizer[nameof(AppResources.ContractFileChoose)]
			});

			if (Picked is null)
				return null;

			string FileName = Path.GetFileName(Picked.FileName);
			string ContentType = ContentTypeOf(FileName, Picked.ContentType);
			long ReadLimit = Limits.ReadLimit ?? fallbackReadLimit;

			(byte[] Bytes, bool IsComplete, long? KnownLength) = await ReadAsync(Picked, ReadLimit);
			long Size = IsComplete ? Bytes.LongLength : KnownLength ?? Bytes.LongLength;

			int? Width = null;
			int? Height = null;

			if (IsComplete && ContractIdFileRules.IsImageType(ContentType))
				(Width, Height) = ReadPictureSize(Bytes);

			ContractFileFit Fit = ContractFileRules.Check(ContentType, Size, Width, Height, Limits);

			// A file read only in part is larger than anything taken, so it can't fit.
			if (!IsComplete && Fit == ContractFileFit.Fits)
				Fit = ContractFileFit.TooLarge;

			return new PickedContractFile(FileName, ContentType, IsComplete ? Bytes : null, Size, Width, Height, Fit);
		}

		/// <summary>
		/// Gets a file's content type from its extension, as the Neuron reads it when it checks the file parameter and the
		/// upload, or else the one the phone gives it.
		/// </summary>
		/// <param name="FileName">The file's name.</param>
		/// <param name="PhoneContentType">The content type the phone gives the file, or null.</param>
		/// <returns>The content type.</returns>
		public static string ContentTypeOf(string FileName, string? PhoneContentType)
		{
			string Extension = Path.GetExtension(FileName);

			if (!string.IsNullOrEmpty(Extension) && InternetContent.TryGetContentType(Extension, out string ContentType) &&
				!string.IsNullOrEmpty(ContentType))
			{
				return ContentType;
			}

			return string.IsNullOrWhiteSpace(PhoneContentType) ? "application/octet-stream" : PhoneContentType.Trim();
		}

		/// <summary>
		/// Reads a chosen file, at most up to a limit.
		/// </summary>
		/// <param name="Picked">The chosen file.</param>
		/// <param name="Limit">The most bytes to read.</param>
		/// <returns>The bytes read, if they are the whole file, and the file's length when the phone tells it.</returns>
		private static async Task<(byte[] Bytes, bool IsComplete, long? KnownLength)> ReadAsync(FileResult Picked, long Limit)
		{
			using Stream Input = await Picked.OpenReadAsync();
			long? KnownLength = null;

			try
			{
				if (Input.CanSeek)
					KnownLength = Input.Length;
			}
			catch (NotSupportedException)
			{
				KnownLength = null;
			}

			if (KnownLength is long Length && Length > Limit)
				return ([], false, Length);

			using MemoryStream Output = new();
			byte[] Chunk = new byte[81920];
			int Read;

			while ((Read = await Input.ReadAsync(Chunk)) > 0)
			{
				if (Output.Length + Read > Limit)
					return (Output.ToArray(), false, KnownLength);

				Output.Write(Chunk, 0, Read);
			}

			return (Output.ToArray(), true, KnownLength);
		}

		/// <summary>
		/// Gets the hint under a file parameter, such as "XML, 1 KB to 128 KB": the type it takes and the sizes, or an empty
		/// string when it limits neither.
		/// </summary>
		/// <param name="Limits">What the parameter takes.</param>
		/// <returns>The hint.</returns>
		public static string HintOf(ContractFileLimits Limits)
		{
			string Type = AllowedTypeText(Limits.ContentType);
			string Sizes = SizesText(Limits.MinSize, Limits.MaxSize);

			if (Type.Length > 0 && Sizes.Length > 0)
				return Type + ", " + Sizes;

			string Text = Type.Length > 0 ? Type : Sizes;
			return Text.Length > 0 ? char.ToUpper(Text[0], CultureInfo.CurrentCulture) + Text[1..] : string.Empty;
		}

		/// <summary>
		/// Says why a chosen file doesn't fit its parameter, or an empty string when it fits.
		/// </summary>
		/// <param name="File">The chosen file.</param>
		/// <param name="Limits">What the parameter and the server take.</param>
		/// <returns>The text.</returns>
		public static string FitText(PickedContractFile File, ContractFileLimits Limits)
		{
			CultureInfo Culture = CultureInfo.CurrentCulture;

			return File.Fit switch
			{
				ContractFileFit.Fits => string.Empty,
				ContractFileFit.Empty => ServiceRef.Localizer[nameof(AppResources.ContractFileEmpty)],
				ContractFileFit.WrongType => ServiceRef.Localizer[nameof(AppResources.ContractFileWrongType),
					AllowedTypeText(Limits.ContentType)],
				ContractFileFit.TooLargeToSend => ServiceRef.Localizer[nameof(AppResources.ContractFileTooLargeToSend),
					ContractFileRules.FormatSize(Limits.ServerMaxSize ?? 0, Culture)],
				ContractFileFit.TooLarge => ServiceRef.Localizer[nameof(AppResources.ContractFileTooLarge),
					ContractFileRules.FormatSize(Limits.MaxSize ?? Limits.ServerMaxSize ?? 0, Culture)],
				ContractFileFit.TooSmall => ServiceRef.Localizer[nameof(AppResources.ContractFileTooSmall),
					ContractFileRules.FormatSize(File.Size, Culture), ContractFileRules.FormatSize(Limits.MinSize ?? 0, Culture)],
				ContractFileFit.PictureUnreadable => ServiceRef.Localizer[nameof(AppResources.ContractFilePictureUnreadable)],
				ContractFileFit.TooNarrow => ServiceRef.Localizer[nameof(AppResources.ContractFileTooNarrow), File.Width ?? 0,
					Limits.MinWidth ?? 0],
				ContractFileFit.TooWide => ServiceRef.Localizer[nameof(AppResources.ContractFileTooWide), File.Width ?? 0,
					Limits.MaxWidth ?? 0],
				ContractFileFit.TooShort => ServiceRef.Localizer[nameof(AppResources.ContractFileTooShort), File.Height ?? 0,
					Limits.MinHeight ?? 0],
				ContractFileFit.TooTall => ServiceRef.Localizer[nameof(AppResources.ContractFileTooTall), File.Height ?? 0,
					Limits.MaxHeight ?? 0],
				_ => string.Empty
			};
		}

		/// <summary>
		/// Names the type a file parameter takes, such as "XML", or "Picture" for any picture, or the content type itself
		/// when it has no short name. An empty string when it takes any type.
		/// </summary>
		/// <param name="ContentType">The content type the parameter takes.</param>
		/// <returns>The name.</returns>
		private static string AllowedTypeText(string? ContentType)
		{
			if (string.IsNullOrWhiteSpace(ContentType))
				return string.Empty;

			string Type = ContractIdFileRules.TypeText(ContentType, null);
			if (Type.Length > 0)
				return Type;

			return ContractIdFileRules.IsImageType(ContentType)
				? ServiceRef.Localizer[nameof(AppResources.ContractFileAnyPicture)]
				: ContentType.Trim();
		}

		/// <summary>
		/// Writes the sizes a file parameter takes, such as "1 KB to 128 KB" or "at most 128 KB", or an empty string.
		/// </summary>
		/// <param name="MinSize">The smallest size, or null.</param>
		/// <param name="MaxSize">The largest size, or null.</param>
		/// <returns>The text.</returns>
		private static string SizesText(int? MinSize, int? MaxSize)
		{
			CultureInfo Culture = CultureInfo.CurrentCulture;

			if (MinSize is int Min && MaxSize is int Max)
			{
				return ServiceRef.Localizer[nameof(AppResources.ContractFileSizeRange), ContractFileRules.FormatSize(Min, Culture),
					ContractFileRules.FormatSize(Max, Culture)];
			}

			if (MaxSize is int OnlyMax)
				return ServiceRef.Localizer[nameof(AppResources.ContractFileSizeAtMost), ContractFileRules.FormatSize(OnlyMax, Culture)];

			if (MinSize is int OnlyMin)
				return ServiceRef.Localizer[nameof(AppResources.ContractFileSizeAtLeast), ContractFileRules.FormatSize(OnlyMin, Culture)];

			return string.Empty;
		}

		/// <summary>
		/// Reads a picture's size from its header, upright, without decoding the picture.
		/// </summary>
		/// <param name="Bytes">The picture's bytes.</param>
		/// <returns>The width and height as shown, or nulls when the picture can't be read.</returns>
		private static (int? Width, int? Height) ReadPictureSize(byte[] Bytes)
		{
			try
			{
				using SKData Data = SKData.CreateCopy(Bytes);
				using SKCodec? Codec = SKCodec.Create(Data);

				if (Codec is null)
					return (null, null);

				SKImageInfo Info = Codec.Info;
				bool IsQuarterTurn = Codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or
					SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

				return IsQuarterTurn ? (Info.Height, Info.Width) : (Info.Width, Info.Height);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return (null, null);
			}
		}
	}
}
