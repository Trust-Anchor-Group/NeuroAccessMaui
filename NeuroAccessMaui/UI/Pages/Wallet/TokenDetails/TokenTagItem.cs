using NeuroAccessMaui.UI.Popups.Files;

namespace NeuroAccessMaui.UI.Pages.Wallet.TokenDetails
{
	/// <summary>
	/// A tag the token's creator attached to the token, or its reference. Web addresses open on a tap, and every value
	/// is copied on a long press. A file tag, such as a photo, shows its picture or its type, and opens the file on a tap.
	/// </summary>
	public class TokenTagItem : TokenPropertyItem
	{
		/// <summary>
		/// Creates a tag with a value.
		/// </summary>
		/// <param name="Name">Name of the tag.</param>
		/// <param name="Value">Value of the tag.</param>
		public TokenTagItem(string Name, string Value)
			: base(Name, Value, IsWebLink(Value) ? TokenPropertyKind.Link : TokenPropertyKind.Text)
		{
		}

		/// <summary>
		/// Creates a tag that holds a file. A long press copies the file's name.
		/// </summary>
		/// <param name="Name">Name of the tag.</param>
		/// <param name="File">The file, from the bytes the token holds.</param>
		public TokenTagItem(string Name, EmbeddedFile File)
			: base(Name, File.FileName.Length > 0 ? File.FileName : File.TypeText, TokenPropertyKind.File)
		{
			this.File = File;
		}

		/// <summary>
		/// If the value is a web address that can be opened.
		/// </summary>
		public bool IsLink => this.Kind == TokenPropertyKind.Link;

		/// <summary>
		/// The file the tag holds, or null for a tag with a value.
		/// </summary>
		public EmbeddedFile? File { get; }

		/// <summary>
		/// If the tag holds a file.
		/// </summary>
		public bool IsFile => this.File is not null;

		/// <summary>
		/// If the tag has a value shown as text.
		/// </summary>
		public bool IsTextTag => !this.IsFile;

		/// <summary>
		/// If the file is a picture the app shows itself.
		/// </summary>
		public bool IsImageFile => this.File?.IsImage ?? false;

		/// <summary>
		/// If the file opens in another app.
		/// </summary>
		public bool IsOtherFile => this.IsFile && !this.IsImageFile;

		/// <summary>
		/// The small picture on the row of a picture, or null.
		/// </summary>
		public ImageSource? Thumbnail => this.File?.Image;

		/// <summary>
		/// The text on the tile of a file that isn't a picture, such as "PDF". Empty otherwise.
		/// </summary>
		public string TileText => this.IsOtherFile ? this.File!.TypeText : string.Empty;

		/// <summary>
		/// The line under a file that opens in another app, such as "PDF, opens in another app". Empty otherwise.
		/// </summary>
		public string OpensText => this.File?.OpensText ?? string.Empty;

		/// <summary>
		/// What screen readers say about the row: the label and the value, or for a file, what a tap opens, such as
		/// "Photo, opens the photo".
		/// </summary>
		public string SpokenText => this.File?.SpokenText(this.Label) ?? this.AccessibleDescription;

		/// <summary>
		/// Checks if a value is an http or https address.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If the value is a web address.</returns>
		public static bool IsWebLink(string? Value)
		{
			return Uri.TryCreate(Value, UriKind.Absolute, out Uri? Parsed) &&
				(Parsed.Scheme == Uri.UriSchemeHttp || Parsed.Scheme == Uri.UriSchemeHttps);
		}

		/// <inheritdoc/>
		protected override Task OpenFileAsync()
		{
			return this.File is EmbeddedFile Current ? Current.OpenAsync(this.Label, Current.Subtitle) : Task.CompletedTask;
		}
	}
}
