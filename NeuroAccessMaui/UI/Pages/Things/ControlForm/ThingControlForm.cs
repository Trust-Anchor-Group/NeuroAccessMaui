using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Forms;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.Events;
using Waher.Things;

namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// A thing's controls on the form page: fetches the thing's control form, opens it with the thing's name on top, sends only
	/// the values the user changed, and tells the user what came of them.
	/// </summary>
	/// <remarks>
	/// After the changes are applied, the form is read back from the thing, since a thing can say a value was set when it was
	/// not. Cancel does nothing on the thing's side, so the page only closes.
	/// </remarks>
	public sealed class ThingControlForm
	{
		/// <summary>
		/// How long the app waits for the thing's control form when the controls are opened.
		/// </summary>
		private static readonly TimeSpan formTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// How long the app waits for the thing's answer to the changes, and for the form read back after them, while the page
		/// shows the changes being applied.
		/// </summary>
		private static readonly TimeSpan setTimeout = TimeSpan.FromSeconds(15);

		private readonly string fullJid;
		private readonly ThingReference? node;
		private readonly string name;
		private readonly string address;

		/// <summary>
		/// Creates a thing's controls.
		/// </summary>
		/// <param name="FullJid">The full address the thing is online at.</param>
		/// <param name="Node">The node behind the thing, or null for the thing itself.</param>
		/// <param name="Name">The thing's name, or empty if it has none.</param>
		/// <param name="Address">The thing's address, named in texts when it has no name.</param>
		public ThingControlForm(string FullJid, ThingReference? Node, string? Name, string Address)
		{
			this.fullJid = FullJid;
			this.node = Node;
			this.name = Name ?? string.Empty;
			this.address = Address;
		}

		/// <summary>
		/// The thing's name in texts: its name, or its address when it has none.
		/// </summary>
		private string ThingName => string.IsNullOrWhiteSpace(this.name) ? this.address : this.name;

		/// <summary>
		/// Asks the thing for its control form, in the app's language.
		/// </summary>
		/// <returns>The thing's answer, or null if none came in time.</returns>
		public Task<DataFormEventArgs?> FetchAsync()
		{
			return this.FetchAsync(formTimeout);
		}

		/// <summary>
		/// Asks the thing for its control form, in the app's language, through the client connected now.
		/// </summary>
		/// <param name="Timeout">How long to wait for the form.</param>
		/// <returns>The thing's answer, or null if none came in time.</returns>
		private async Task<DataFormEventArgs?> FetchAsync(TimeSpan Timeout)
		{
			TaskCompletionSource<DataFormEventArgs> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
			string Language = App.SelectedLanguage.Name;

			Task Callback(object? Sender, DataFormEventArgs Args)
			{
				Done.TrySetResult(Args);
				return Task.CompletedTask;
			}

			if (this.node is null)
				ServiceRef.XmppService.GetControlForm(this.fullJid, Language, Callback, null);
			else
				ServiceRef.XmppService.GetControlForm(this.fullJid, Language, Callback, null, this.node);

			try
			{
				return await Done.Task.WaitAsync(Timeout);
			}
			catch (TimeoutException)
			{
				return null;
			}
		}

		/// <summary>
		/// Shows a control form on the form page.
		/// </summary>
		/// <param name="Form">The control form, as the thing sent it.</param>
		/// <returns>A task that completes when the page is opened.</returns>
		public Task ShowAsync(DataForm Form)
		{
			return ServiceRef.NavigationService.GoToAsync<NavigationArgs>(nameof(FormPage), this.CreateArgs(Form));
		}

		/// <summary>
		/// Creates what the form page needs to show a control form: the thing's name on top, only changed values sent, and the
		/// form read back after the changes are applied. The page names the send button by the number of changes itself.
		/// </summary>
		/// <param name="Form">The control form, as the thing sent it.</param>
		/// <returns>The form page's navigation arguments.</returns>
		private FormNavigationArgs CreateArgs(DataForm Form)
		{
			FormHeader Header = new()
			{
				Title = this.TitleFor(Form),
				Subtitle = ServiceRef.Localizer[nameof(AppResources.ThingControlSubtitle)].Value
			};

			return new FormNavigationArgs(Form, Header, this.SubmitAsync)
			{
				SendMode = FormSendMode.ChangedOnly,
				ReloadAsync = this.ReadBackAsync
			};
		}

		/// <summary>
		/// Gets the page's title: the thing's name, or else the form's title, or else the thing's address.
		/// </summary>
		/// <param name="Form">The control form.</param>
		/// <returns>The title.</returns>
		private string TitleFor(DataForm Form)
		{
			if (!string.IsNullOrWhiteSpace(this.name))
				return this.name;

			if (!string.IsNullOrWhiteSpace(Form.Title))
				return Form.Title;

			return this.address;
		}

		/// <summary>
		/// Sends the changed values to the thing, and tells the user what came of them.
		/// </summary>
		/// <param name="Submission">The form with the user's values, and the variables the user changed.</param>
		/// <returns>What the page shows next.</returns>
		private async Task<FormResult> SubmitAsync(FormSubmission Submission)
		{
			ThingControlReply Reply;

			if (!ServiceRef.XmppService.IsOnline)
				Reply = ThingControlReply.Unanswered;
			else
			{
				try
				{
					IqResultEventArgs? Answer = await ServiceRef.XmppService.SetControlFormAsync(Submission.Form, setTimeout,
						Submission.Cancellation);

					Reply = Answer is null ? ThingControlReply.Unanswered : ReplyOf(Answer, Submission.Form);
				}
				catch (OperationCanceledException)
				{
					// The user left the page while the changes were sent, so nobody sees the answer.
					return new FormResult { Kind = FormResultKind.Stay };
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Reply = ThingControlReply.Unanswered;
				}
			}

			ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, Submission.ChangedVars);
			return this.ResultOf(Outcome, Submission.Form);
		}

		/// <summary>
		/// Reads the thing's answer into plain values. The thing's own words for a refusal are logged, never shown.
		/// </summary>
		/// <param name="Answer">The thing's answer.</param>
		/// <param name="Form">The form that was sent, which says the nodes it is about.</param>
		/// <returns>What came back.</returns>
		private static ThingControlReply ReplyOf(IqResultEventArgs Answer, DataForm Form)
		{
			if (Answer.Ok)
				return ThingControlRules.ReadAccepted(Answer.FirstElement, NodesOf(Form));

			string? Condition = ThingControlRules.ReadCondition(Answer.ErrorElement);
			IReadOnlyList<ThingParamError> ParamErrors = ThingControlRules.ReadParamErrors(Answer.ErrorElement);

			ServiceRef.LogService.LogWarning("A thing did not apply control changes.",
				new KeyValuePair<string, object?>("Condition", Condition),
				new KeyValuePair<string, object?>("Reason", Answer.ErrorText));

			foreach (ThingParamError Error in ParamErrors)
			{
				ServiceRef.LogService.LogWarning("A thing refused a control parameter.",
					new KeyValuePair<string, object?>("Parameter", Error.Var),
					new KeyValuePair<string, object?>("Reason", Error.Text));
			}

			return new ThingControlReply
			{
				ErrorCondition = Condition,
				ParamErrors = ParamErrors
			};
		}

		/// <summary>
		/// Gets the nodes a control form is about, as the thing's answer names them: node name, source and partition.
		/// </summary>
		/// <param name="Form">The control form, which holds its nodes as its state.</param>
		/// <returns>The nodes, or none when the form is about the thing itself.</returns>
		private static List<(string? NodeId, string? SourceId, string? Partition)> NodesOf(DataForm Form)
		{
			List<(string? NodeId, string? SourceId, string? Partition)> Result = [];

			if (Form.State is ThingReference[] Nodes)
			{
				foreach (ThingReference Node in Nodes)
					Result.Add((Node.NodeId, Node.SourceId, Node.Partition));
			}

			return Result;
		}

		/// <summary>
		/// Turns what the user is told into what the form page shows. When every change was applied, the page says so in its
		/// own words, and says the values are read back from the thing only when the read-back worked.
		/// </summary>
		/// <param name="Outcome">What the user is told.</param>
		/// <param name="Form">The form that was sent, for the labels of its fields.</param>
		/// <returns>What the page shows next.</returns>
		private FormResult ResultOf(ThingControlOutcome Outcome, DataForm Form)
		{
			if (ThingControlRules.PageActionOf(Outcome.Kind) == FormResultKind.DoneAndReload)
				return FormResult.DoneAndReload();

			Dictionary<string, string>? Errors = null;

			if (Outcome.FieldErrorKey is not null && Outcome.FieldErrorVars.Count > 0)
			{
				string Message = ServiceRef.Localizer[Outcome.FieldErrorKey, this.ThingName].Value;
				Errors = new Dictionary<string, string>(StringComparer.Ordinal);

				foreach (string Var in Outcome.FieldErrorVars)
					Errors[Var] = Message;
			}

			return FormResult.Stay(this.TextOf(Outcome.TitleKey, Outcome, Form), this.TextOf(Outcome.TextKey, Outcome, Form),
				ThingControlRules.ToneOf(Outcome.Kind), Outcome.OffersRetry, Errors);
		}

		/// <summary>
		/// Localizes a text of the banner with its arguments: the counts, the labels of the refused fields, or the thing's name.
		/// </summary>
		/// <param name="Key">The name of the text, or null.</param>
		/// <param name="Outcome">What the user is told.</param>
		/// <param name="Form">The form that was sent, for the labels of its fields.</param>
		/// <returns>The text, or null.</returns>
		private string? TextOf(string? Key, ThingControlOutcome Outcome, DataForm Form)
		{
			if (Key is null)
				return null;

			return Key switch
			{
				nameof(AppResources.ThingControlSomeApplied) =>
					ServiceRef.Localizer[Key, Outcome.AppliedCount, Outcome.SentCount].Value,
				nameof(AppResources.ThingControlNotAllowed) => ServiceRef.Localizer[Key, LabelsOf(Outcome.RefusedVars, Form)].Value,
				_ => ServiceRef.Localizer[Key, this.ThingName].Value
			};
		}

		/// <summary>
		/// Lists the labels of fields, separated by commas. A field without a label is named by its variable.
		/// </summary>
		/// <param name="Vars">The fields' variables.</param>
		/// <param name="Form">The form that holds them.</param>
		/// <returns>The labels.</returns>
		private static string LabelsOf(IReadOnlyList<string> Vars, DataForm Form)
		{
			List<string> Labels = [];

			foreach (string Var in Vars)
			{
				string? Label = Form[Var]?.Label;
				Labels.Add(string.IsNullOrWhiteSpace(Label) ? Var : Label);
			}

			return string.Join(", ", Labels);
		}

		/// <summary>
		/// Reads the control form again after the changes were applied, so the page shows the values the thing has now. It
		/// waits no longer than for the answer to the changes, since the page shows the changes being applied meanwhile.
		/// </summary>
		/// <returns>The form, or null if the thing did not send it in time.</returns>
		private async Task<DataForm?> ReadBackAsync()
		{
			try
			{
				DataFormEventArgs? Response = await this.FetchAsync(setTimeout);
				if (Response is not null && Response.Ok)
					return Response.Form;

				ServiceRef.LogService.LogWarning("A thing's control form could not be read back after changes were applied.");
				return null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}
	}
}
