namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// The icon on an alert's mark, next to its title. The colour comes from the alert's <see cref="AlertKind"/>.
	/// </summary>
	public enum AlertMark
	{
		/// <summary>
		/// The kind's own icon: a warning for a confirm or an error, a question mark for a question, an info sign for a
		/// notice, and a speech bubble for a prompt.
		/// </summary>
		Default,

		/// <summary>
		/// A bin, before something is deleted or removed.
		/// </summary>
		Delete,

		/// <summary>
		/// A chain link, before a link is opened.
		/// </summary>
		Link,

		/// <summary>
		/// A document with a pen, before something is signed.
		/// </summary>
		Sign,

		/// <summary>
		/// A padlock, for the PIN and the app's lock.
		/// </summary>
		Lock
	}
}
