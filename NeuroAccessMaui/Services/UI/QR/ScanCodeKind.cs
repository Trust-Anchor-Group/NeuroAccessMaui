namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// What a scanned code is, told from its scheme, the part before the first colon.
	/// </summary>
	public enum ScanCodeKind
	{
		/// <summary>
		/// Text that is not a link, or a link with a scheme the app does not know.
		/// </summary>
		Other,

		/// <summary>
		/// A web page link (<c>http</c> or <c>https</c>).
		/// </summary>
		WebLink,

		/// <summary>
		/// An e-mail link (<c>mailto</c>).
		/// </summary>
		Email,

		/// <summary>
		/// A request to sign in to a website with the app (<c>tagsign</c>).
		/// </summary>
		SignIn,

		/// <summary>
		/// A person's ID (<c>iotid</c>).
		/// </summary>
		Person,

		/// <summary>
		/// A contract (<c>iotsc</c>).
		/// </summary>
		Contract,

		/// <summary>
		/// A thing to claim, find or open (<c>iotdisco</c>).
		/// </summary>
		Thing,

		/// <summary>
		/// A payment (<c>edaler</c>).
		/// </summary>
		Payment,

		/// <summary>
		/// A token (<c>nfeat</c>).
		/// </summary>
		Token,

		/// <summary>
		/// A chat address (<c>xmpp</c>).
		/// </summary>
		Chat,

		/// <summary>
		/// An invitation to set up the app, or to move an account to this phone (<c>obinfo</c>).
		/// </summary>
		Invitation,

		/// <summary>
		/// A link that returns the user to the app from a payment page (<c>neuroaccess</c>).
		/// </summary>
		AppReturn,

		/// <summary>
		/// Encrypted data (<c>aes256</c>).
		/// </summary>
		Encrypted
	}
}
