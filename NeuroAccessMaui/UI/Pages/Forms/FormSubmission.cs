using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// What the form page sends: the form with the user's values set, and the fields the user changed.
	/// </summary>
	/// <remarks>
	/// The form is ready to serialize with <see cref="DataForm.SerializeSubmit(System.Text.StringBuilder)"/>: changed answers
	/// are set, unchanged answers are excluded when only changes are sent, and hidden fields go back as they came.
	/// </remarks>
	public sealed class FormSubmission
	{
		/// <summary>
		/// Creates what the form page sends.
		/// </summary>
		/// <param name="Form">The form with the user's values set.</param>
		/// <param name="ChangedVars">The variable names of the fields the user changed.</param>
		/// <param name="Cancellation">Cancelled when the user leaves the page while sending.</param>
		public FormSubmission(DataForm Form, IReadOnlyList<string> ChangedVars, CancellationToken Cancellation)
		{
			this.Form = Form;
			this.ChangedVars = ChangedVars;
			this.Cancellation = Cancellation;
		}

		/// <summary>
		/// The form with the user's values set.
		/// </summary>
		public DataForm Form { get; }

		/// <summary>
		/// The variable names of the fields the user changed.
		/// </summary>
		public IReadOnlyList<string> ChangedVars { get; }

		/// <summary>
		/// Cancelled when the user leaves the page while sending.
		/// </summary>
		public CancellationToken Cancellation { get; }
	}
}
