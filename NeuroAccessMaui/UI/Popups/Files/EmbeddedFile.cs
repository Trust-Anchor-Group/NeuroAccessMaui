using System.Security.Cryptography;
using System.Text;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts;
using SkiaSharp;
using Waher.Content;

namespace NeuroAccessMaui.UI.Popups.Files
{
	/// <summary>
	/// A file carried inside a contract or a token as bytes, such as the photo a signer's ID added to a contract when they
	/// signed, or a file tag of a token. It is shown from those bytes only, and never fetched from where it came from.
	/// </summary>
	/// <remarks>
	/// An image within the limits of <see cref="ImageLimits"/>, at most <see cref="ImageLimits.MaxFileBytes"/> bytes and
	/// <see cref="ImageLimits.MaxReadPixels"/> pixels, is shown in the app, in <see cref="EmbeddedFileSheet"/>. The phone
	/// reads it at a size the app doesn't choose, so a picture that could be read at a smaller scale gets no more pixels
	/// here. Any other file, and an image that is larger or can't be read, opens in another app.
	/// </remarks>
	public sealed class EmbeddedFile
	{
		/// <summary>
		/// The folder in the app's cache where files are put for other apps to open.
		/// </summary>
		private const string folderName = "EmbeddedFiles";

		/// <summary>
		/// The longest file name given to another app.
		/// </summary>
		private const int maxFileNameLength = 100;

		/// <summary>
		/// The picture, made the first time it is asked for.
		/// </summary>
		private ImageSource? image;

		/// <summary>
		/// Creates a file from its bytes. An image's header is read to check it against the limits.
		/// </summary>
		/// <param name="Bytes">The file's bytes.</param>
		/// <param name="ContentType">The file's content type, such as <c>image/jpeg</c>.</param>
		/// <param name="FileName">The file's name, such as <c>ProfilePhoto.jpg</c>.</param>
		public EmbeddedFile(byte[] Bytes, string? ContentType, string? FileName)
		{
			this.Bytes = Bytes;
			this.ContentType = ContentType?.Trim() ?? string.Empty;
			this.FileName = FileName?.Trim() ?? string.Empty;

			(this.Width, this.Height) = ReadImageSize(Bytes, this.ContentType);

			string Type = ContractIdFileRules.TypeText(this.ContentType, this.FileName);
			this.TypeText = Type.Length > 0 ? Type : ServiceRef.Localizer[nameof(AppResources.FileGeneric)];
		}

		/// <summary>
		/// The file's bytes.
		/// </summary>
		public byte[] Bytes { get; }

		/// <summary>
		/// The file's content type, or an empty string.
		/// </summary>
		public string ContentType { get; }

		/// <summary>
		/// The file's name, or an empty string.
		/// </summary>
		public string FileName { get; }

		/// <summary>
		/// The width of an image as it is shown, upright, in pixels. Zero for a file that isn't shown in the app.
		/// </summary>
		public int Width { get; }

		/// <summary>
		/// The height of an image as it is shown, upright, in pixels. Zero for a file that isn't shown in the app.
		/// </summary>
		public int Height { get; }

		/// <summary>
		/// If the file is an image the app shows itself.
		/// </summary>
		public bool IsImage => this.Width > 0 && this.Height > 0;

		/// <summary>
		/// The file's short type, such as "PDF", or "File" when it has none to show.
		/// </summary>
		public string TypeText { get; }

		/// <summary>
		/// Where the file comes from, for the line under the title when it is opened, such as "From Elin Berg's ID, added when
		/// they signed on 30 Nov 2026", or null.
		/// </summary>
		public string? Subtitle { get; init; }

		/// <summary>
		/// The picture of an image, or null for a file the app doesn't show itself.
		/// </summary>
		public ImageSource? Image
		{
			get
			{
				if (!this.IsImage)
					return null;

				// Each view that shows the picture reads it from the bytes again, so the source can be shared.
				return this.image ??= ImageSource.FromStream(() => new MemoryStream(this.Bytes, false));
			}
		}

		/// <summary>
		/// The line that says a file opens in another app, such as "PDF, opens in another app", or an empty string for an
		/// image the app shows itself.
		/// </summary>
		public string OpensText => this.IsImage
			? string.Empty
			: ServiceRef.Localizer[nameof(AppResources.FileOpensInAnotherApp), this.TypeText];

		/// <summary>
		/// What screen readers say for a row or chip that opens the file, such as "Seller's photo of face, opens the photo" or
		/// "Club's article of association, PDF, opens in another app".
		/// </summary>
		/// <param name="Label">What the file is.</param>
		/// <returns>The text.</returns>
		public string SpokenText(string Label)
		{
			return this.IsImage
				? ServiceRef.Localizer[nameof(AppResources.FileOpensPhotoSpoken), Label]
				: ServiceRef.Localizer[nameof(AppResources.FileOpensInAnotherAppSpoken), Label, this.TypeText];
		}

		/// <summary>
		/// Opens the file: an image in a sheet in the app, and any other file in another app, through a copy in the app's
		/// cache.
		/// </summary>
		/// <param name="Title">What the file is, such as "Seller's photo of face".</param>
		/// <param name="Subtitle">Where it comes from, for the line under the title, or null for none.</param>
		/// <returns>A task that completes when the file has been opened.</returns>
		public async Task OpenAsync(string Title, string? Subtitle)
		{
			try
			{
				if (this.IsImage)
				{
					await EmbeddedFileSheet.ShowAsync(this, Title, Subtitle);
					return;
				}

				string FilePath = await this.SaveForOtherAppsAsync();
				string Type = this.ContentType.Length > 0 ? this.ContentType : "application/octet-stream";

				await Launcher.Default.OpenAsync(new OpenFileRequest(Title, new ReadOnlyFile(FilePath, Type)));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertFileOpenFailedTitle)]);
			}
		}

		/// <summary>
		/// Puts the file in the app's cache under its own name, in a folder named after its contents, so another app can open
		/// it.
		/// </summary>
		/// <returns>The file's path.</returns>
		private async Task<string> SaveForOtherAppsAsync()
		{
			string Hash = Convert.ToHexString(SHA256.HashData(this.Bytes));
			string Folder = Path.Combine(FileSystem.CacheDirectory, folderName, Hash);
			Directory.CreateDirectory(Folder);

			string FilePath = Path.Combine(Folder, this.SafeFileName());
			if (!File.Exists(FilePath))
			{
				string Temporary = FilePath + ".tmp";
				await File.WriteAllBytesAsync(Temporary, this.Bytes);
				File.Move(Temporary, FilePath, true);
			}

			return FilePath;
		}

		/// <summary>
		/// Gets a name the file can be saved under on any platform: its own name with only letters, digits and a few signs
		/// kept, and an extension from its content type when it has none.
		/// </summary>
		/// <returns>The name.</returns>
		private string SafeFileName()
		{
			StringBuilder Name = new();

			foreach (char Character in this.FileName)
			{
				if (Name.Length >= maxFileNameLength)
					break;

				bool Keep = char.IsLetterOrDigit(Character) || Character is '.' or '-' or '_' or ' ' or '(' or ')';
				Name.Append(Keep ? Character : '_');
			}

			string Result = Name.ToString().Trim().Trim('.');
			if (Result.Length == 0)
				Result = "file";

			if (Path.GetExtension(Result).Length == 0 &&
				InternetContent.TryGetFileExtension(this.ContentType, out string Extension) &&
				!string.IsNullOrEmpty(Extension))
			{
				Result += "." + Extension;
			}

			return Result;
		}

		/// <summary>
		/// Reads the size of an image from its header, upright, when it is within the limits. Only the header is read, and
		/// only an image's content type is tried.
		/// </summary>
		/// <param name="Bytes">The file's bytes.</param>
		/// <param name="ContentType">The file's content type.</param>
		/// <returns>The width and height as shown, or (0, 0) when the file isn't an image the app shows.</returns>
		private static (int Width, int Height) ReadImageSize(byte[] Bytes, string ContentType)
		{
			if (!ContractIdFileRules.IsImageType(ContentType) || Bytes.Length == 0 || !ImageLimits.IsAcceptableFileSize(Bytes.Length))
				return (0, 0);

			try
			{
				using SKData Data = SKData.CreateCopy(Bytes);
				using SKCodec? Codec = SKCodec.Create(Data);

				if (Codec is null)
					return (0, 0);

				SKImageInfo Info = Codec.Info;
				if (!ImageLimits.IsAcceptableSourcePixels(Info.Width, Info.Height, false))
					return (0, 0);

				// The platforms' decoders turn a photo upright by its EXIF orientation.
				bool IsQuarterTurn = Codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or
					SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

				return IsQuarterTurn ? (Info.Height, Info.Width) : (Info.Width, Info.Height);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return (0, 0);
			}
		}
	}
}
