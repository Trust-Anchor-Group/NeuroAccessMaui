using System.Globalization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// The page an answer belongs to: how the form is sent, the culture numbers and dates are shown in, and what happens when
	/// the user changes the answer.
	/// </summary>
	public interface IFormFieldHost
	{
		/// <summary>
		/// How the form is sent.
		/// </summary>
		FormSendMode SendMode { get; }

		/// <summary>
		/// The app's culture, for reading and showing numbers and dates.
		/// </summary>
		CultureInfo Culture { get; }

		/// <summary>
		/// The time budget for pattern checks on the main thread while the page lays out a form, shared by all its answers, or
		/// null when the page isn't laying one out.
		/// </summary>
		FormCheckBudget? LayoutBudget { get; }

		/// <summary>
		/// Called after the user changed an answer and it was checked again.
		/// </summary>
		/// <param name="Field">The answer.</param>
		void FieldEdited(FormFieldItem Field);

		/// <summary>
		/// Called on the main thread when a check of an answer that ran off the main thread has finished and the answer shows
		/// its result.
		/// </summary>
		/// <param name="Field">The answer.</param>
		void FieldChecked(FormFieldItem Field);

		/// <summary>
		/// Lets the user pick a contact, or scan their code, and gives their chat address.
		/// </summary>
		/// <returns>The chat address, or null when the user picked no one.</returns>
		Task<string?> PickChatAddressAsync();
	}
}
