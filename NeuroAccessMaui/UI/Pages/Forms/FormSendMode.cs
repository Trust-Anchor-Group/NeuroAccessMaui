namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// How a form page sends the form back.
	/// </summary>
	public enum FormSendMode
	{
		/// <summary>
		/// Every field goes back as the form serializes it, as a service expects.
		/// </summary>
		WholeForm,

		/// <summary>
		/// Only the fields the user changed go back, as a thing expects when it is controlled.
		/// </summary>
		ChangedOnly
	}
}
