namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The colour families of the app's tints: a light background with a darker colour on it. Avatars, icon tiles, status
	/// chips and banners use them, and <see cref="TintKeys"/> gives the theme keys of each.
	/// </summary>
	public enum Tint
	{
		/// <summary>
		/// The app's own teal, for verified and positive things, and for tokens, as their symbol on the app's QR codes.
		/// </summary>
		Teal,

		/// <summary>
		/// Blue, for information and things in preview.
		/// </summary>
		Blue,

		/// <summary>
		/// Orange, for things that are being checked or need attention.
		/// </summary>
		Orange,

		/// <summary>
		/// Purple, for people, groups and things, as the symbol of things on the app's QR codes.
		/// </summary>
		Purple,

		/// <summary>
		/// Grey, for neutral things.
		/// </summary>
		Grey,

		/// <summary>
		/// Red, for danger and errors.
		/// </summary>
		Red,

		/// <summary>
		/// Red, for IDs, as the symbol of ID codes on the app's QR codes. It has keys of its own, with the same colours as
		/// <see cref="Red"/> for now, so it can change apart from the colour of errors.
		/// </summary>
		Identity,

		/// <summary>
		/// Gold, for credits, as the symbol of payment codes on the app's QR codes.
		/// </summary>
		Gold,

		/// <summary>
		/// Action icons that follow the provider's accent independently of verified and positive states.
		/// </summary>
		Brand
	}
}
