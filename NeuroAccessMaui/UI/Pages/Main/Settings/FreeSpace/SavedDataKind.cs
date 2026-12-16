namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// The kinds of data the app saves on the phone, as Free up space tells them apart. <see cref="FreeSpaceRules"/> decides
	/// which of them Free up space removes.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum SavedDataKind
	{
		/// <summary>
		/// Pictures and attachments from chats, contracts, tokens and other people's IDs. They download again when they are
		/// opened.
		/// </summary>
		ImagesAndFiles,

		/// <summary>
		/// The pictures of the user's own ID and of the ID application in use. Show my ID needs them also without a connection,
		/// when they could not be downloaded again.
		/// </summary>
		OwnIdPictures,

		/// <summary>
		/// The look of the app from the provider of the user's ID: its colours, logo and banner. The app refreshes it on its
		/// own.
		/// </summary>
		Branding,

		/// <summary>
		/// The forms for applying for an ID, downloaded from the provider. The app refreshes them on its own.
		/// </summary>
		IdForms,

		/// <summary>
		/// An application for an ID that is saved on the phone. Only the user can delete it, one application at a time.
		/// </summary>
		IdApplication
	}
}
