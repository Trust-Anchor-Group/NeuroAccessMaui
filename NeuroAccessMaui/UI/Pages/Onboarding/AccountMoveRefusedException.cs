using System;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Tells <see cref="AccountMoveRunner"/> that the provider refused a request of a move, as opposed to not answering.
	/// </summary>
	public sealed class AccountMoveRefusedException : Exception
	{
		/// <summary>
		/// Creates the exception.
		/// </summary>
		/// <param name="Message">What was refused.</param>
		/// <param name="InnerException">The provider's answer.</param>
		public AccountMoveRefusedException(string Message, Exception InnerException)
			: base(Message, InnerException)
		{
		}
	}
}
