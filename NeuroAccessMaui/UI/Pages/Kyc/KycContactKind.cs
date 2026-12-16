namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What a code confirms right before an application for an ID is sent.
	/// </summary>
	public enum KycContactKind
	{
		/// <summary>
		/// The phone number, with a code by text message.
		/// </summary>
		Phone,

		/// <summary>
		/// The email address, with a code by email.
		/// </summary>
		EMail
	}
}
