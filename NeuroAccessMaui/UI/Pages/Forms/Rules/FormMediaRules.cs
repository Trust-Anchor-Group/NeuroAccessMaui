namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides which images in a form are shown. Only images that come inside the form itself are shown; the page never
	/// fetches an image from an address. An image is shown only when its size can be read from its first bytes and it is
	/// within <see cref="MaxSide"/> and <see cref="MaxPixels"/>, so a small file can't make the phone decode a huge picture.
	/// </summary>
	public static class FormMediaRules
	{
		/// <summary>
		/// The largest image, in bytes, the page shows from inside a form.
		/// </summary>
		public const int MaxInlineBytes = 1024 * 1024;

		/// <summary>
		/// The widest or tallest image, in pixels, the page shows from inside a form.
		/// </summary>
		public const int MaxSide = 4096;

		/// <summary>
		/// The most pixels an image the page shows from inside a form may have: 16 megapixels.
		/// </summary>
		public const long MaxPixels = 16_000_000;

		/// <summary>
		/// The tallest an image from a form is drawn, in device-independent units.
		/// </summary>
		public const double MaxHeight = 240;

		/// <summary>
		/// Tells if an image that came inside the form is shown.
		/// </summary>
		/// <param name="ContentType">The image's content type, such as image/png.</param>
		/// <param name="Bytes">The bytes that came inside the form; empty when only an address came.</param>
		/// <returns>If the image is shown.</returns>
		public static bool IsShownInline(string? ContentType, ReadOnlySpan<byte> Bytes)
		{
			if (Bytes.Length <= 0 || Bytes.Length > MaxInlineBytes || string.IsNullOrWhiteSpace(ContentType))
				return false;

			string Type = ContentType.Trim().ToLowerInvariant();

			if (!Type.StartsWith("image/", StringComparison.Ordinal) || Type.StartsWith("image/svg", StringComparison.Ordinal))
				return false;

			return FormImageSize.TryRead(Bytes, out int Width, out int Height) && FitsPixelCap(Width, Height);
		}

		/// <summary>
		/// Tells if an image's size is within the page's limits.
		/// </summary>
		/// <param name="Width">The width in pixels.</param>
		/// <param name="Height">The height in pixels.</param>
		/// <returns>If neither side is over <see cref="MaxSide"/> and the image has at most <see cref="MaxPixels"/> pixels.</returns>
		public static bool FitsPixelCap(int Width, int Height)
		{
			if (Width <= 0 || Height <= 0 || Width > MaxSide || Height > MaxSide)
				return false;

			return (long)Width * Height <= MaxPixels;
		}

		/// <summary>
		/// The height an image is drawn at, from the height the form gives, at most <see cref="MaxHeight"/>.
		/// </summary>
		/// <param name="Height">The height the form gives, or null.</param>
		/// <returns>The height to draw the image at.</returns>
		public static double DisplayHeight(int? Height)
		{
			if (Height is null || Height.Value <= 0)
				return MaxHeight;

			return Math.Min(Height.Value, MaxHeight);
		}

		/// <summary>
		/// Tells if an image field is one the form parser split off the field before it. The parser gives such an image a new
		/// random name each time it reads the form, no label, and marks it read-only.
		/// </summary>
		/// <param name="Var">The image field's variable name.</param>
		/// <param name="Label">The image field's label.</param>
		/// <param name="ReadOnly">If the image field is marked read-only.</param>
		/// <param name="FollowsImage">If the field before it is an image field too, which the parser never splits an image off.</param>
		/// <param name="OwnerVar">The variable name of the field before it.</param>
		/// <returns>If the image belongs to the field before it.</returns>
		public static bool IsSplitOff(string? Var, string? Label, bool ReadOnly, bool FollowsImage, string? OwnerVar)
		{
			return !FollowsImage && ReadOnly && string.IsNullOrEmpty(Label) && !string.IsNullOrEmpty(OwnerVar) &&
				Guid.TryParse(Var, out _);
		}
	}
}
