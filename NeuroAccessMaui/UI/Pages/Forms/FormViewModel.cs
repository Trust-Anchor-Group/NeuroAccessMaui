using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Forms.Fields;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.FieldTypes;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// The view model of the form page: it lays a form out as tabs, groups and answers, checks the answers, and sends the form
	/// through the caller's <see cref="FormNavigationArgs.SubmitAsync"/>, handling what comes back.
	/// </summary>
	/// <remarks>
	/// Cancel and Back close the page and call nothing; while sending, they also cancel the send's token. Post-back fields are
	/// sent to the form's sender as the user changes them, when the form has a client, and the page shows the form again when
	/// the sender updates it, or, when that happens during a send, once the send is done. No field value is ever logged.
	/// </remarks>
	public sealed partial class FormViewModel : BaseViewModel, IFormFieldHost, IDisposable
	{
		private const int postBackDelayMilliseconds = 600;
		private readonly FormNavigationArgs? args;
		private readonly FormHeader header;
		private DataForm? form;
		private List<FormFieldItem> fields = [];
		private Dictionary<string, FormFieldItem> fieldsByVar = new(StringComparer.Ordinal);
		private Dictionary<string, string[]?> hiddenOriginals = new(StringComparer.Ordinal);
		private CancellationTokenSource? sendCancellation;
		private FormCheckBudget? layoutBudget;
		private Func<Task>? fallbackAsync;
		private int step = 1;
		private bool closed;
		private bool disposed;
		private bool remoteUpdatePending;

		/// <summary>
		/// The page title.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(LogoName))]
		private string headerTitle = string.Empty;

		/// <summary>
		/// The form's instructions, as one paragraph each, or an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasInstructions))]
		[NotifyPropertyChangedFor(nameof(HasHeaderTexts))]
		private string instructions = string.Empty;

		/// <summary>
		/// If the page shows a row of tabs, for a form with more than one page.
		/// </summary>
		[ObservableProperty]
		private bool hasTabs;

		/// <summary>
		/// The groups of the tab shown.
		/// </summary>
		[ObservableProperty]
		private IReadOnlyList<FormBlockItem> selectedBlocks = [];

		/// <summary>
		/// If the form is being sent, so the answers are locked.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanEdit))]
		private bool isSending;

		/// <summary>
		/// If the send button, and "Try again" with the banner, can be tapped.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SendCommand))]
		[NotifyCanExecuteChangedFor(nameof(RetryCommand))]
		private bool canSend;

		/// <summary>
		/// If the send button is drawn in the main colour: when it can be tapped, and while sending.
		/// </summary>
		[ObservableProperty]
		private bool submitLooksActive;

		/// <summary>
		/// The text on the send button.
		/// </summary>
		[ObservableProperty]
		private string submitText = string.Empty;

		/// <summary>
		/// The number of answers that show an error.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasErrors))]
		private int errorCount;

		/// <summary>
		/// The banner text that counts the answers that need a fix.
		/// </summary>
		[ObservableProperty]
		private string errorCountText = string.Empty;

		/// <summary>
		/// If an answer is marked as changed, so "Undo my changes" shows.
		/// </summary>
		[ObservableProperty]
		private bool hasMarks;

		/// <summary>
		/// If the banner from the last send shows.
		/// </summary>
		[ObservableProperty]
		private bool hasResult;

		/// <summary>
		/// The bold first line of the banner from the last send, or null.
		/// </summary>
		[ObservableProperty]
		private string? resultTitle;

		/// <summary>
		/// The text of the banner from the last send, or null.
		/// </summary>
		[ObservableProperty]
		private string? resultText;

		/// <summary>
		/// The tone of the banner from the last send.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ResultToneKey))]
		private FormBannerTone resultTone;

		/// <summary>
		/// If "Try again" shows with the banner.
		/// </summary>
		[ObservableProperty]
		private bool showsRetry;

		/// <summary>
		/// The text of the button that continues elsewhere, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsFallback))]
		private string? fallbackText;

		/// <summary>
		/// If "Try again" or the button that continues elsewhere shows.
		/// </summary>
		[ObservableProperty]
		private bool hasResultActions;

		/// <summary>
		/// Creates the view model of the form page.
		/// </summary>
		/// <param name="Args">What the page shows and how it sends; null or empty arguments close the page.</param>
		public FormViewModel(FormNavigationArgs? Args)
		{
			this.args = Args is null || Args.IsEmpty ? null : Args;
			this.header = this.args?.Header ?? new FormHeader();
			this.Culture = LocalizationManager.Current.CurrentCulture;
			this.SendMode = this.args?.SendMode ?? FormSendMode.WholeForm;
			this.HeaderTitle = this.header.Title;

			if (this.args is not null)
				this.ShowForm(this.args.Form, null, 0);
			else
				this.Recount();
		}

		/// <summary>
		/// Raised when the page should scroll to the top, to show a banner or a new form.
		/// </summary>
		public event EventHandler? ScrollToTopRequested;

		/// <inheritdoc/>
		public FormSendMode SendMode { get; }

		/// <inheritdoc/>
		public CultureInfo Culture { get; }

		/// <inheritdoc/>
		public FormCheckBudget? LayoutBudget => this.layoutBudget;

		/// <summary>
		/// The line under the title, or null.
		/// </summary>
		public string? HeaderSubtitle => this.header.Subtitle;

		/// <summary>
		/// Where the form comes from, or null.
		/// </summary>
		public string? SourceLine => this.header.SourceLine;

		/// <summary>
		/// If the page says where the form comes from.
		/// </summary>
		public bool HasSourceLine => !string.IsNullOrWhiteSpace(this.header.SourceLine);

		/// <summary>
		/// The paragraph under the header, or null.
		/// </summary>
		public string? Intro => this.header.Intro;

		/// <summary>
		/// If the page has a paragraph under the header.
		/// </summary>
		public bool HasIntro => !string.IsNullOrWhiteSpace(this.header.Intro);

		/// <summary>
		/// The address of the service's logo, or null.
		/// </summary>
		public string? LogoUrl => this.header.LogoUrl;

		/// <summary>
		/// The logo's width as the service gives it.
		/// </summary>
		public int LogoWidth => this.header.LogoWidth;

		/// <summary>
		/// The logo's height as the service gives it.
		/// </summary>
		public int LogoHeight => this.header.LogoHeight;

		/// <summary>
		/// The name the logo strip shows while the logo loads.
		/// </summary>
		public string LogoName => this.HeaderTitle;

		/// <summary>
		/// If the form has instructions.
		/// </summary>
		public bool HasInstructions => this.Instructions.Length > 0;

		/// <summary>
		/// If the page shows where the form comes from, a paragraph under the header, or the form's instructions.
		/// </summary>
		public bool HasHeaderTexts => this.HasSourceLine || this.HasIntro || this.HasInstructions;

		/// <summary>
		/// The tabs, one for each page of the form's layout.
		/// </summary>
		public ObservableCollection<FormTabItem> Tabs { get; } = [];

		/// <summary>
		/// If the answers can be changed, which they can't while sending.
		/// </summary>
		public bool CanEdit => !this.IsSending;

		/// <summary>
		/// If an answer shows an error.
		/// </summary>
		public bool HasErrors => this.ErrorCount > 0;

		/// <summary>
		/// The tone of the banner from the last send, as the key of its automation id: info, warning, error or success.
		/// </summary>
		public string ResultToneKey => this.ResultTone.ToString().ToLowerInvariant();

		/// <summary>
		/// If the button that continues elsewhere shows.
		/// </summary>
		public bool ShowsFallback => !string.IsNullOrEmpty(this.FallbackText);

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.args is null && !this.closed)
			{
				this.closed = true;
				await ServiceRef.NavigationService.GoBackAsync();
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.closed = true;
			this.CancelSending();
			this.Unsubscribe(this.form);

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Closes the page and calls nothing. While sending, the send's token is cancelled.
		/// </summary>
		/// <returns>A task representing the operation.</returns>
		public override async Task GoBack()
		{
			if (this.closed)
				return;

			this.closed = true;
			this.CancelSending();

			await base.GoBack();
		}

		/// <inheritdoc/>
		public void FieldEdited(FormFieldItem Field)
		{
			this.Recount();

			if (this.CanPostBack(Field))
				_ = this.PostBackAsync(Field);
		}

		/// <inheritdoc/>
		public void FieldChecked(FormFieldItem Field)
		{
			if (!this.fields.Contains(Field))
				return;

			this.Recount();

			if (this.CanPostBack(Field))
				_ = this.PostBackAsync(Field);
		}

		/// <inheritdoc/>
		public async Task<string?> PickChatAddressAsync()
		{
			try
			{
				TaskCompletionSource<ContactInfoModel?> Selected = new();
				ContactListNavigationArgs Args = new(FormTexts.Get(nameof(AppResources.FormPickContact)), Selected)
				{
					CanScanQrCode = true
				};

				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), Args, BackMethod.Pop);

				ContactInfoModel? Contact = await Selected.Task;
				if (Contact is null)
					return null;

				string? Address = Contact.BareJid?.Value;
				if (string.IsNullOrEmpty(Address))
					Address = Contact.LegalIdentity?[Constants.XmppProperties.Jid];

				if (string.IsNullOrEmpty(Address))
				{
					await ServiceRef.ToastService.ShowTextAsync(FormTexts.Get(nameof(AppResources.FormContactHasNoAddress)));
					return null;
				}

				return Address;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, FormTexts.Get(nameof(AppResources.AlertFormPickContactFailedTitle)));
				return null;
			}
		}

		/// <summary>
		/// Disposes of the token of a send that is still running.
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Disposes of the token of a send that is still running.
		/// </summary>
		/// <param name="Disposing">If managed resources are released.</param>
		private void Dispose(bool Disposing)
		{
			if (this.disposed)
				return;

			if (Disposing)
				Interlocked.Exchange(ref this.sendCancellation, null)?.Dispose();

			this.disposed = true;
		}

		/// <summary>
		/// Puts back the value every answer came with, an empty one included, and clears the marks. When the whole form is
		/// sent, filling in an empty question isn't marked, but it is undone too.
		/// </summary>
		[RelayCommand]
		private void Undo()
		{
			if (this.IsSending)
				return;

			foreach (FormFieldItem Field in this.fields)
			{
				if (!Field.IsChanged && !Field.IsMarked)
					continue;

				Field.Undo();

				if (this.CanPostBack(Field))
					_ = this.PostBackAsync(Field);
			}

			this.Recount();
		}

		/// <summary>
		/// Runs the action of the button that continues elsewhere.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task FallbackAsync()
		{
			Func<Task>? Action = this.fallbackAsync;
			if (Action is null)
				return;

			try
			{
				await Action();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, FormTexts.Get(nameof(AppResources.AlertFormContinueFailedTitle)));
			}
		}

		private void ShowForm(DataForm Form, IReadOnlyDictionary<string, FormFieldItem>? Previous, int TabIndex)
		{
			if (!ReferenceEquals(this.form, Form))
			{
				this.Unsubscribe(this.form);
				this.form = Form;

				if (Form.ContainsPostBackFields && Form.Client is not null)
					Form.OnRemoteUpdate += this.Form_OnRemoteUpdate;
			}

			this.remoteUpdatePending = false;

			FormLayout Layout;
			this.layoutBudget = new FormCheckBudget(FormCheckBudget.LayoutTotal);

			try
			{
				Layout = FormLayout.Build(Form, this, Previous, this.SelectTab);
			}
			finally
			{
				this.layoutBudget = null;
			}

			this.fields = Layout.Fields;
			this.fieldsByVar = Layout.FieldsByVar;
			this.hiddenOriginals = new Dictionary<string, string[]?>(StringComparer.Ordinal);

			foreach (Field Field in Form.Fields ?? [])
			{
				if (Field is HiddenField Hidden && !string.IsNullOrEmpty(Hidden.Var))
					this.hiddenOriginals[Hidden.Var] = FormSubmitRules.HiddenValues(Hidden.ValueStrings);
			}

			this.Tabs.Clear();
			foreach (FormTabItem Tab in Layout.Tabs)
				this.Tabs.Add(Tab);

			this.HasTabs = this.Tabs.Count > 1;

			if (string.IsNullOrWhiteSpace(this.header.Title))
				this.HeaderTitle = Form.Title?.Trim() ?? string.Empty;

			List<string> Paragraphs = [];
			foreach (string Line in Form.Instructions ?? [])
			{
				if (!string.IsNullOrWhiteSpace(Line))
					Paragraphs.Add(Line.Trim());
			}

			this.Instructions = string.Join("\n\n", Paragraphs);

			if (this.Tabs.Count > 0)
				this.SelectTab(this.Tabs[Math.Clamp(TabIndex, 0, this.Tabs.Count - 1)]);
			else
				this.SelectedBlocks = [];

			this.Recount();
		}

		private void SelectTab(FormTabItem Tab)
		{
			foreach (FormTabItem Item in this.Tabs)
				Item.IsSelected = ReferenceEquals(Item, Tab);

			this.SelectedBlocks = Tab.Blocks;
		}

		private int SelectedTabIndex()
		{
			for (int i = 0; i < this.Tabs.Count; i++)
			{
				if (this.Tabs[i].IsSelected)
					return i;
			}

			return 0;
		}

		/// <summary>
		/// Counts the changes and errors again, and updates the banner, the tabs and the send button.
		/// </summary>
		private void Recount()
		{
			int Changed = FormChangeRules.CountChanges(
				this.fields.Select(Answer => (FormFieldRole.Editable, Answer.IsReadOnly, Answer.IsChanged)));
			int Errors = 0;
			bool Shown = false;
			bool Marks = false;

			foreach (FormFieldItem Field in this.fields)
			{
				if (Field.HasVisibleError)
					Errors++;

				if (Field.ShowsProblem)
					Shown = true;

				if (Field.IsMarked)
					Marks = true;
			}

			foreach (FormTabItem Tab in this.Tabs)
				Tab.HasErrors = Tab.Fields.Any(Field => Field.HasVisibleError);

			this.ErrorCount = Errors;
			this.ErrorCountText = Errors == 1
				? FormTexts.Get(nameof(AppResources.FormOneAnswerNeedsFix))
				: FormTexts.Format(nameof(AppResources.FormAnswersNeedFix), Errors);
			this.HasMarks = Marks && !this.IsSending;

			bool HasSomethingToSend = this.SendMode != FormSendMode.ChangedOnly || Changed > 0;

			this.CanSend = this.args is not null && !this.closed && !this.IsSending && !Shown && HasSomethingToSend;
			this.SubmitLooksActive = this.CanSend || this.IsSending;
			this.SubmitText = this.SubmitTextFor(Changed);
		}

		private string SubmitTextFor(int Changed)
		{
			if (this.SendMode == FormSendMode.ChangedOnly)
			{
				if (this.IsSending)
				{
					return Changed == 1
						? FormTexts.Get(nameof(AppResources.FormApplyingOneChange))
						: FormTexts.Format(nameof(AppResources.FormApplyingChanges), Changed);
				}

				if (Changed == 0)
					return FormTexts.Get(nameof(AppResources.FormApplyNoChanges));
				else if (Changed == 1)
					return FormTexts.Get(nameof(AppResources.FormApplyOneChange));
				else
					return FormTexts.Format(nameof(AppResources.FormApplyChanges), Changed);
			}

			if (this.IsSending)
				return FormTexts.Get(nameof(AppResources.FormSending));

			return string.IsNullOrWhiteSpace(this.header.SubmitText) ? FormTexts.Get(nameof(AppResources.Send)) : this.header.SubmitText;
		}

		private void ShowResult(string? Title, string? Text, FormBannerTone Tone, bool OffersRetry, string? Fallback, Func<Task>? FallbackAction)
		{
			this.ResultTitle = string.IsNullOrWhiteSpace(Title) ? null : Title.Trim();
			this.ResultText = string.IsNullOrWhiteSpace(Text) ? null : Text.Trim();
			this.ResultTone = Tone;
			this.ShowsRetry = OffersRetry;
			this.fallbackAsync = FallbackAction;
			this.FallbackText = FallbackAction is null || string.IsNullOrWhiteSpace(Fallback) ? null : Fallback.Trim();
			this.HasResult = this.ResultTitle is not null || this.ResultText is not null;
			this.HasResultActions = this.ShowsRetry || this.ShowsFallback;

			if (this.HasResult || this.ShowsRetry || this.ShowsFallback)
				this.ScrollToTopRequested?.Invoke(this, EventArgs.Empty);
		}

		private void ClearResult()
		{
			this.ShowResult(null, null, FormBannerTone.Info, false, null, null);
		}

		private void CancelSending()
		{
			try
			{
				this.sendCancellation?.Cancel();
			}
			catch (ObjectDisposedException)
			{
				// The send finished meanwhile.
			}
		}

		private void Unsubscribe(DataForm? Form)
		{
			if (Form is not null)
				Form.OnRemoteUpdate -= this.Form_OnRemoteUpdate;
		}

		private bool CanPostBack(FormFieldItem Field)
		{
			return !this.closed && !this.IsSending && Field.Field.PostBack && this.form?.Client is not null && !Field.HasProblem &&
				!Field.IsChecking;
		}

		/// <summary>
		/// Sends the answer of a post-back field to the form's sender, which may update the form. Quick edits are sent once,
		/// after the user pauses.
		/// </summary>
		/// <param name="Answer">The answer.</param>
		private async Task PostBackAsync(FormFieldItem Answer)
		{
			int Version = ++Answer.PostBackVersion;

			try
			{
				await Task.Delay(postBackDelayMilliseconds);

				if (Version != Answer.PostBackVersion || !this.CanPostBack(Answer))
					return;

				// The form's sender may have replaced the form's fields since the page showed them.
				Field? Found = this.TargetOf(Answer);
				if (Found is null)
					return;

				Field Target = Found;
				string[] Values = Answer.ValuesToSend();

				await Task.Run(async () =>
				{
					if (Answer.CanHandToForm(Values))
						await Target.SetValue(Values);
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// The field of the form shown now that an answer edits. The form's sender can replace the form's fields after the page
		/// showed them, so the field is looked up by its name rather than taken from the answer.
		/// </summary>
		/// <param name="Answer">The answer.</param>
		/// <returns>The field, or null when the form no longer has it.</returns>
		private Field? TargetOf(FormFieldItem Answer)
		{
			DataForm? Form = this.form;

			if (Form is null || Answer.Var.Length == 0)
				return Answer.Field;

			return Form[Answer.Var];
		}

		private Task Form_OnRemoteUpdate(object? Sender, DataForm Form)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				try
				{
					if (this.closed || !ReferenceEquals(Form, this.form))
						return;

					// The answers are locked while sending; the form is shown again once the send is done.
					if (this.IsSending)
					{
						this.remoteUpdatePending = true;
						return;
					}

					this.ShowForm(Form, this.fieldsByVar, this.SelectedTabIndex());
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows the form again if its sender updated it while it was being sent, keeping the user's answers.
		/// </summary>
		private void ShowPendingUpdate()
		{
			DataForm? Form = this.form;

			if (!this.remoteUpdatePending || Form is null || this.closed || this.IsSending)
				return;

			this.ShowForm(Form, this.fieldsByVar, this.SelectedTabIndex());
		}
	}
}
