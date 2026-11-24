using NeuroAccessMaui.Services.UI;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// What a form page shows and how it sends.
	/// </summary>
	public sealed class FormNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as navigation needs for its argument types. A form page that gets them closes at once.
		/// </summary>
		public FormNavigationArgs()
			: this(new DataForm(null, FormType.Form, string.Empty, string.Empty), new FormHeader(), NothingToSendAsync)
		{
			this.IsEmpty = true;
		}

		/// <summary>
		/// Creates what a form page shows and how it sends.
		/// </summary>
		/// <param name="Form">The form, already parsed.</param>
		/// <param name="Header">The top of the page.</param>
		/// <param name="SubmitAsync">Sends the form and says what the page does next. It is called on the main thread's behalf
		/// and may run long; it handles its own time limit.</param>
		public FormNavigationArgs(DataForm Form, FormHeader Header, Func<FormSubmission, Task<FormResult>> SubmitAsync)
		{
			this.Form = Form;
			this.Header = Header;
			this.SubmitAsync = SubmitAsync;
		}

		/// <summary>
		/// The form, already parsed.
		/// </summary>
		public DataForm Form { get; }

		/// <summary>
		/// The top of the page.
		/// </summary>
		public FormHeader Header { get; }

		/// <summary>
		/// Sends the form and says what the page does next.
		/// </summary>
		public Func<FormSubmission, Task<FormResult>> SubmitAsync { get; }

		/// <summary>
		/// How the page sends the form: the whole form for services, only changes for things.
		/// </summary>
		public FormSendMode SendMode { get; init; } = FormSendMode.WholeForm;

		/// <summary>
		/// Reads the form again after <see cref="FormResultKind.DoneAndReload"/>, or null. It returns null when the form
		/// couldn't be read.
		/// </summary>
		public Func<Task<DataForm?>>? ReloadAsync { get; init; }

		/// <summary>
		/// The most forms the page shows in a row, the first included, when sends give <see cref="FormResultKind.NextForm"/>.
		/// </summary>
		public int MaxSteps { get; init; } = 5;

		/// <summary>
		/// If these are empty arguments made for navigation, with no form to show.
		/// </summary>
		internal bool IsEmpty { get; }

		private static Task<FormResult> NothingToSendAsync(FormSubmission Submission)
		{
			return Task.FromResult(FormResult.Done());
		}
	}
}
