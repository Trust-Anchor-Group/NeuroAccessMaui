using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.FieldTypes;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// An image that came inside a form. Only images carried in the form itself are shown; the page never fetches an image
	/// from an address.
	/// </summary>
	public sealed class FormMediaItem : FormElementItem
	{
		private readonly byte[] bytes;

		private FormMediaItem(string Var, string Caption, byte[] Bytes, int? Height)
		{
			this.Var = Var;
			this.Caption = Caption;
			this.bytes = Bytes;
			this.Height = FormMediaRules.DisplayHeight(Height);
			this.Source = ImageSource.FromStream(() => new MemoryStream(this.bytes));
		}

		/// <summary>
		/// The key of the image's automation id: the variable name of its field, or, for an image the form parser split off a
		/// field, that field's variable name, which stays the same each time the form is read.
		/// </summary>
		public string Var { get; }

		/// <summary>
		/// The caption above the image, or an empty string.
		/// </summary>
		public string Caption { get; }

		/// <summary>
		/// If the image has a caption.
		/// </summary>
		public bool HasCaption => this.Caption.Length > 0;

		/// <summary>
		/// The image.
		/// </summary>
		public ImageSource Source { get; }

		/// <summary>
		/// The height the image is drawn at.
		/// </summary>
		public double Height { get; }

		/// <summary>
		/// Makes the item for a media field, when it carries an image the page shows.
		/// </summary>
		/// <param name="Field">The media field.</param>
		/// <param name="Key">The key of the image's automation id, or null to use the field's variable name.</param>
		/// <returns>The item, or null when the field has no image inside the form, or one too large in bytes or pixels.</returns>
		public static FormMediaItem? TryCreate(MediaField Field, string? Key = null)
		{
			Media? Content = Field.Media;
			byte[]? Bytes = Content?.Binary;

			if (Content is null || Bytes is null || !FormMediaRules.IsShownInline(Content.ContentType, Bytes))
				return null;

			return new FormMediaItem(Key ?? Field.Var ?? string.Empty, Field.Label?.Trim() ?? string.Empty, Bytes, Content.Height);
		}
	}
}
