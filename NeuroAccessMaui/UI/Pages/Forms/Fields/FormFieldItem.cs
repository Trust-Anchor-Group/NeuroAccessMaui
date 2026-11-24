using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// One answer on a form page: the field it edits, its label, its values before and now, if it is changed, and what is
	/// wrong with it.
	/// </summary>
	/// <remarks>
	/// <para>The item never sets the field's values while the user edits; the page sets them just before sending. Checks run
	/// in this order: the item's own check for its kind (a required answer among them), the number of values, the field's
	/// pattern with a time limit, and last the form parser's own check of the field. The parser's check runs only after the
	/// page's own check has checked every value in time, so it never runs a pattern that could hang. Values are never
	/// logged.</para>
	/// <para>A field with a pattern is checked on the main thread only when its values are few and short, within
	/// <see cref="FormCheckBudget"/>, and, while the page lays out a form, only within the form's time budget. Changed values
	/// that don't fit are checked off the main thread a moment after the last change, and the answer can't be sent until that
	/// check is done. Values the form came with that don't fit aren't checked: they go back as they came unless the user
	/// changes them.</para>
	/// </remarks>
	public abstract partial class FormFieldItem : FormElementItem
	{
		private const int checkDelayMilliseconds = 300;
		private readonly FormFieldValidation validation;
		private readonly FormPatternCheck? patternCheck;
		private readonly object formCheckLock = new();
		private IReadOnlyList<string> originalValues;
		private string[]? originalRaw;
		private bool isTouched;
		private bool isLoading;
		private string? serverError;
		private string? otherError;
		private IReadOnlyList<string>? checkedValues;
		private FormFieldProblem checkedProblem;
		private int checkedCount;
		private string? checkedOtherError;
		private IReadOnlyList<string>? pendingValues;
		private int checkVersion;
		private Task pendingCheck = Task.CompletedTask;

		/// <summary>
		/// If the answer is changed from the value the form came with.
		/// </summary>
		[ObservableProperty]
		private bool isChanged;

		/// <summary>
		/// If the answer shows the changed dot beside its label.
		/// </summary>
		[ObservableProperty]
		private bool isMarked;

		/// <summary>
		/// The line under the label: the field's description, with "Changed" when the answer is marked.
		/// </summary>
		[ObservableProperty]
		private string descriptionText = string.Empty;

		/// <summary>
		/// If there is a line under the label.
		/// </summary>
		[ObservableProperty]
		private bool hasDescriptionText;

		/// <summary>
		/// What a screen reader says for the input: the label, and if the answer is required and changed.
		/// </summary>
		[ObservableProperty]
		private string spokenName = string.Empty;

		/// <summary>
		/// The error shown under the input, or null.
		/// </summary>
		[ObservableProperty]
		private string? errorText;

		/// <summary>
		/// If an error shows under the input.
		/// </summary>
		[ObservableProperty]
		private bool hasVisibleError;

		/// <summary>
		/// Creates an answer for a field. A subclass calls <see cref="Initialize"/> at the end of its constructor.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		protected FormFieldItem(Field Field, IFormFieldHost Host)
		{
			this.Field = Field;
			this.Host = Host;
			this.Var = Field.Var ?? string.Empty;

			string FieldLabel = Field.Label?.Trim() ?? string.Empty;
			string FieldDescription = Field.Description?.Trim() ?? string.Empty;

			if (FieldLabel.Length == 0)
			{
				if (FieldDescription.Length > 0)
				{
					FieldLabel = FieldDescription;
					FieldDescription = string.Empty;
				}
				else
					FieldLabel = this.Var;
			}

			this.Label = FieldLabel;
			this.Description = FieldDescription;
			this.IsRequired = Field.Required;
			this.IsReadOnly = Field.ReadOnly;
			this.OriginallyNotSame = Field.NotSame;
			this.originalRaw = CopyOf(Field.ValueStrings);
			this.originalValues = FormChangeRules.Normalize(Field.ValueStrings);

			this.validation = FormFieldValidation.Of(Field);
			this.RangeMin = this.validation.RangeMin;
			this.RangeMax = this.validation.RangeMax;

			if (this.validation.Pattern is not null)
				this.patternCheck = new FormPatternCheck(this.validation.Pattern);
		}

		/// <summary>
		/// The form field the answer edits.
		/// </summary>
		public Field Field { get; }

		/// <summary>
		/// The variable name of the field, which keys its automation ids.
		/// </summary>
		public string Var { get; }

		/// <summary>
		/// The label shown above the input.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// The field's description, or an empty string.
		/// </summary>
		public string Description { get; }

		/// <summary>
		/// If the answer is required.
		/// </summary>
		public bool IsRequired { get; }

		/// <summary>
		/// If the answer is shown locked and is never changed.
		/// </summary>
		public bool IsReadOnly { get; }

		/// <summary>
		/// If the field came marked uncertain (notSame), so the form leaves it out unless it is changed.
		/// </summary>
		public bool OriginallyNotSame { get; private set; }

		/// <summary>
		/// The smallest value the form allows, as the form writes it, or null.
		/// </summary>
		public string? RangeMin { get; }

		/// <summary>
		/// The largest value the form allows, as the form writes it, or null.
		/// </summary>
		public string? RangeMax { get; }

		/// <summary>
		/// The "Required" tag after the label, or an empty string.
		/// </summary>
		public string RequiredSuffix => this.IsRequired ? "  " + FormTexts.Get(nameof(AppResources.FormRequired)) : string.Empty;

		/// <summary>
		/// The values the answer is compared against: the values the form came with, or the values last applied.
		/// </summary>
		public IReadOnlyList<string> OriginalValues => this.originalValues;

		/// <summary>
		/// The values the field came with, exactly as they came, or null when it came with none.
		/// </summary>
		public string[]? OriginalRaw => this.originalRaw;

		/// <summary>
		/// The values the answer has now. While the input shows the values the form came with, these are exactly those values.
		/// </summary>
		public abstract IReadOnlyList<string> CurrentValues { get; }

		/// <summary>
		/// The answer as text, for the locked box of a read-only answer.
		/// </summary>
		public virtual string DisplayValue => string.Join(", ", this.CurrentValues);

		/// <summary>
		/// What a field that opens a sheet shows for the answer.
		/// </summary>
		public virtual string ChooserText => this.DisplayValue;

		/// <summary>
		/// What a screen reader says for a field that opens a sheet: the label, its tags, and the answer.
		/// </summary>
		public string ChooserSpokenName => this.SpokenName + ", " + this.ChooserText;

		/// <summary>
		/// What a screen reader says for a read-only answer.
		/// </summary>
		public string ReadOnlySpokenName => FormTexts.Format(nameof(AppResources.FormReadOnlySpoken), this.Label, this.DisplayValue);

		/// <summary>
		/// If something is wrong with the answer, whether it shows yet or not, which keeps the form from being sent.
		/// </summary>
		public bool BlocksSubmit { get; private set; }

		/// <summary>
		/// If something is wrong with the answer and its error shows.
		/// </summary>
		public bool ShowsProblem { get; private set; }

		/// <summary>
		/// If something is wrong with the answer, whether it shows or not.
		/// </summary>
		public bool HasProblem { get; private set; }

		/// <summary>
		/// If the answer's values are being checked off the main thread, so it can't be sent or posted back yet.
		/// </summary>
		public bool IsChecking { get; private set; }

		/// <summary>
		/// The check of the answer's values that runs off the main thread, or a completed task when none runs.
		/// </summary>
		internal Task PendingCheck => this.pendingCheck;

		/// <summary>
		/// Counts edits of a post-back answer, so only the last of quick edits is posted back.
		/// </summary>
		internal int PostBackVersion { get; set; }

		/// <summary>
		/// The page the answer belongs to.
		/// </summary>
		protected IFormFieldHost Host { get; }

		/// <summary>
		/// If the input is being filled from values rather than edited by the user.
		/// </summary>
		protected bool IsLoading => this.isLoading;

		/// <summary>
		/// If the field holds several values.
		/// </summary>
		protected virtual bool IsMultiValued => false;

		/// <summary>
		/// If the field's pattern may be checked on the main thread as the user types, when the values are few and short. A
		/// longer text is checked off the main thread a moment after the user stops typing instead.
		/// </summary>
		protected virtual bool ChecksWhileTyping => true;

		/// <summary>
		/// If the order of the values doesn't matter when comparing.
		/// </summary>
		protected virtual bool IsUnordered => false;

		/// <summary>
		/// The values the field is set to when the answer is sent. A single empty answer goes back as one empty value.
		/// </summary>
		/// <returns>The values to set.</returns>
		public string[] ValuesToSend()
		{
			IReadOnlyList<string> Values = this.CurrentValues;

			if (Values.Count == 0 && !this.IsMultiValued)
				return [string.Empty];

			return [.. Values];
		}

		/// <summary>
		/// Tells if values may be set on the field, which makes the form parser check them, its pattern included, without a time
		/// limit. They may when the page's own check has checked each of them against the pattern in time. Values the page
		/// hasn't checked yet are checked now, with the time limit, so call this off the main thread.
		/// </summary>
		/// <param name="Values">The values to set.</param>
		/// <returns>If the values may be set; false when the field can't be checked, or a value couldn't be checked in time.</returns>
		internal bool CanHandToForm(IReadOnlyList<string> Values)
		{
			if (!this.validation.IsCheckable)
				return false;

			FormPatternCheck? Check = this.patternCheck;
			if (Check is null)
				return true;

			IReadOnlyList<string> Normalized = FormChangeRules.Normalize(Values);
			if (Normalized.Count == 0)
				return true;

			IReadOnlyList<string>? Checked = this.checkedValues;
			if (Checked is not null && SameValues(Checked, Normalized) && this.checkedProblem != FormFieldProblem.CantCheck)
				return true;

			return Check.CheckAll(Normalized) != FormPatternResult.CannotCheck;
		}

		/// <summary>
		/// Checks the answer again and updates its marks, texts and error.
		/// </summary>
		public void Refresh()
		{
			IReadOnlyList<string> Values = this.CurrentValues;
			bool Changed = !this.IsReadOnly && FormChangeRules.IsChanged(this.originalValues, Values, this.IsUnordered);
			FormFieldProblem Problem = FormFieldProblem.None;
			int Count = 0;
			bool Pending = false;

			if (!this.IsReadOnly)
				Problem = this.Validate(Values, Changed, out Count, out Pending);

			bool Applies = this.Host.SendMode == FormSendMode.WholeForm || Changed;
			bool Shown = Applies && Problem != FormFieldProblem.None && (this.isTouched || this.originalValues.Count > 0);

			this.HasProblem = Problem != FormFieldProblem.None;
			this.IsChecking = Pending;
			this.BlocksSubmit = Applies && (this.HasProblem || Pending);
			this.ShowsProblem = Shown;
			this.IsChanged = Changed;
			this.IsMarked = FormChangeRules.IsMarked(this.Host.SendMode, Changed, this.originalValues);
			this.ErrorText = this.serverError ?? (Shown ? this.MessageFor(Problem, Count) : null);
			this.HasVisibleError = !string.IsNullOrEmpty(this.ErrorText);

			if (this.IsMarked)
			{
				this.DescriptionText = FormChangeRules.MarkedDescription(this.Description, FormTexts.Get(nameof(AppResources.FormChanged)),
					Text => FormTexts.Format(nameof(AppResources.FormDescriptionChanged), Text));
			}
			else
				this.DescriptionText = this.Description;

			this.HasDescriptionText = this.DescriptionText.Length > 0;

			string Spoken = this.Label;
			if (this.IsRequired)
				Spoken += ", " + FormTexts.Get(nameof(AppResources.FormRequired));
			if (this.IsMarked)
				Spoken += ", " + FormTexts.Get(nameof(AppResources.FormChanged));

			this.SpokenName = Spoken;
			this.SpokenNameUpdated();
			this.OnPropertyChanged(nameof(this.DisplayValue));
			this.OnPropertyChanged(nameof(this.ChooserText));
			this.OnPropertyChanged(nameof(this.ChooserSpokenName));
			this.OnPropertyChanged(nameof(this.ReadOnlySpokenName));
		}

		/// <summary>
		/// Shows the error of an answer with a problem, even if the user hasn't changed it yet.
		/// </summary>
		public void Touch()
		{
			this.isTouched = true;
			this.Refresh();
		}

		/// <summary>
		/// Shows a message for the answer from the last send, or clears it. It stays until the user changes the answer.
		/// </summary>
		/// <param name="Message">The message, or null.</param>
		public void SetServerError(string? Message)
		{
			this.serverError = string.IsNullOrWhiteSpace(Message) ? null : Message.Trim();
			this.Refresh();
		}

		/// <summary>
		/// Puts back the values the answer is compared against, and clears its marks and errors.
		/// </summary>
		public void Undo()
		{
			this.Load(this.originalValues);
			this.isTouched = false;
			this.serverError = null;
			this.Refresh();
		}

		/// <summary>
		/// Makes the values the answer has now the ones it is compared against, after they were applied, and clears its
		/// marks and errors.
		/// </summary>
		public void CommitValues()
		{
			IReadOnlyList<string> Now = this.CurrentValues;

			this.originalValues = FormChangeRules.Normalize(Now);
			this.originalRaw = CopyOf(this.Field.ValueStrings);
			this.OriginallyNotSame = this.Field.NotSame;
			this.RememberOriginalState();
			this.isTouched = false;
			this.serverError = null;
			this.Refresh();
		}

		/// <summary>
		/// Keeps what the user did on the answer the page showed before the form was updated by its sender: a changed answer
		/// keeps the user's values and is still compared against the values it first came with. An unchanged answer takes the
		/// form's new values.
		/// </summary>
		/// <param name="Previous">The answer for the same field before the update.</param>
		public void KeepEditsFrom(FormFieldItem Previous)
		{
			if (Previous.IsChanged)
			{
				this.originalValues = Previous.originalValues;
				this.originalRaw = Previous.originalRaw;
				this.OriginallyNotSame = Previous.OriginallyNotSame;
				this.Load(this.originalValues);
				this.RememberOriginalState();
				this.Load(Previous.CurrentValues);
			}

			this.isTouched = Previous.isTouched;
			this.serverError = Previous.serverError;
			this.Refresh();
		}

		/// <summary>
		/// Fills the input with the values the form came with, remembers them, and checks the answer. Called at the end of a
		/// subclass's constructor.
		/// </summary>
		protected void Initialize()
		{
			this.Load(this.originalValues);
			this.RememberOriginalState();

			string? Error = this.Field.Error;
			if (!string.IsNullOrWhiteSpace(Error))
				this.serverError = this.TextForFormError(Error);

			this.Refresh();
		}

		/// <summary>
		/// Called by a subclass when the user changed the input: the answer is checked again and the page is told.
		/// </summary>
		protected void ValueEdited()
		{
			if (this.isLoading)
				return;

			this.isTouched = true;
			this.serverError = null;
			this.Refresh();
			this.Host.FieldEdited(this);
		}

		/// <summary>
		/// Fills the input with values, without counting it as an edit.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		protected abstract void ShowValues(IReadOnlyList<string> Values);

		/// <summary>
		/// Remembers what the input shows now as its original state, so <see cref="CurrentValues"/> gives the original values
		/// exactly while the input still shows it.
		/// </summary>
		protected abstract void RememberOriginalState();

		/// <summary>
		/// Checks the answer as its kind needs, a missing required answer included.
		/// </summary>
		/// <param name="Values">The values the answer has now.</param>
		/// <returns>What is wrong, or <see cref="FormFieldProblem.None"/>.</returns>
		protected virtual FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			return FormFieldChecks.IsMissing(this.IsRequired, Values) ? FormFieldProblem.Required : FormFieldProblem.None;
		}

		/// <summary>
		/// Says what is wrong in the user's language.
		/// </summary>
		/// <param name="Problem">What is wrong.</param>
		/// <param name="Count">The number of answers the problem names, for too few or too many.</param>
		/// <returns>The message.</returns>
		protected virtual string MessageFor(FormFieldProblem Problem, int Count)
		{
			switch (Problem)
			{
				case FormFieldProblem.Required:
					return FormTexts.Get(nameof(AppResources.FormErrorRequired));

				case FormFieldProblem.RequiredSwitch:
					return FormTexts.Get(nameof(AppResources.FormErrorSwitch));

				case FormFieldProblem.RequiredChoice:
					return FormTexts.Get(nameof(AppResources.FormErrorChoice));

				case FormFieldProblem.RequiredDate:
					return FormTexts.Get(nameof(AppResources.FormPickDate));

				case FormFieldProblem.RequiredTime:
					return FormTexts.Get(nameof(AppResources.FormPickTime));

				case FormFieldProblem.DateAndTime:
					return FormTexts.Get(nameof(AppResources.FormErrorDateAndTime));

				case FormFieldProblem.Number:
					return FormTexts.Get(nameof(AppResources.FormErrorNumber));

				case FormFieldProblem.WholeNumber:
					return FormTexts.Get(nameof(AppResources.FormErrorWholeNumber));

				case FormFieldProblem.Range:
					return this.RangeMessage();

				case FormFieldProblem.CantCheck:
					return FormTexts.Get(nameof(AppResources.FormErrorCantCheck));

				case FormFieldProblem.ChatAddress:
					return FormTexts.Get(nameof(AppResources.ContactChatAddressInvalid));

				case FormFieldProblem.Duration:
					return FormTexts.Get(nameof(AppResources.FormErrorDuration));

				case FormFieldProblem.TooFew:
					return Count == 1
						? FormTexts.Get(nameof(AppResources.FormErrorTooFewOne))
						: FormTexts.Format(nameof(AppResources.FormErrorTooFew), Count);

				case FormFieldProblem.TooMany:
					return Count == 1
						? FormTexts.Get(nameof(AppResources.FormErrorTooManyOne))
						: FormTexts.Format(nameof(AppResources.FormErrorTooMany), Count);

				case FormFieldProblem.NotAnOption:
					return FormTexts.Get(nameof(AppResources.FormErrorNotAnOption));

				case FormFieldProblem.Other:
					return this.otherError ?? FormTexts.Get(nameof(AppResources.FormErrorFormat));

				case FormFieldProblem.None:
					return string.Empty;

				case FormFieldProblem.Format:
				default:
					return FormTexts.Get(nameof(AppResources.FormErrorFormat));
			}
		}

		/// <summary>
		/// Says which values the form allows, for an answer out of range.
		/// </summary>
		/// <returns>The message.</returns>
		protected virtual string RangeMessage()
		{
			string? Min = this.DisplayBound(this.RangeMin);
			string? Max = this.DisplayBound(this.RangeMax);

			if (Min is not null && Max is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorRange), Min, Max);
			else if (Min is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorAtLeast), Min);
			else if (Max is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorAtMost), Max);
			else
				return FormTexts.Get(nameof(AppResources.FormErrorOutOfRange));
		}

		/// <summary>
		/// Shows a bound of the form's range the way the user reads values of this kind.
		/// </summary>
		/// <param name="Bound">The bound as the form writes it, or null.</param>
		/// <returns>The bound as the user reads it, or null.</returns>
		protected virtual string? DisplayBound(string? Bound)
		{
			return Bound;
		}

		/// <summary>
		/// Gives the values the way the form parser's own check reads them. A kind whose values the parser can't read as they
		/// are written, such as a time with a time zone, gives them in a form the parser reads. May be called off the main
		/// thread.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		/// <returns>The values for the parser's check; the same list when nothing changes.</returns>
		protected virtual IReadOnlyList<string> ValuesForFormCheck(IReadOnlyList<string> Values)
		{
			return Values;
		}

		/// <summary>
		/// Called after the answer's spoken name and the line under its label are updated, so a subclass can pass them on to
		/// the parts that speak them, such as the options of a choice.
		/// </summary>
		protected virtual void SpokenNameUpdated()
		{
		}

		private void Load(IReadOnlyList<string> Values)
		{
			this.isLoading = true;

			try
			{
				this.ShowValues(FormChangeRules.Normalize(Values));
			}
			finally
			{
				this.isLoading = false;
			}
		}

		/// <summary>
		/// Checks the answer's values.
		/// </summary>
		/// <param name="Values">The values the answer has now.</param>
		/// <param name="Changed">If the values differ from the ones the form came with.</param>
		/// <param name="Count">The number of answers the problem names, for too few or too many.</param>
		/// <param name="Pending">Set when the values are being checked off the main thread, so their result isn't known yet.</param>
		/// <returns>What is wrong, or <see cref="FormFieldProblem.None"/>, also while the check is pending.</returns>
		private FormFieldProblem Validate(IReadOnlyList<string> Values, bool Changed, out int Count, out bool Pending)
		{
			Count = 0;
			Pending = false;

			FormFieldProblem Problem = this.CheckOwn(Values);
			if (Problem != FormFieldProblem.None)
			{
				this.StopPendingCheck();
				return Problem;
			}

			IReadOnlyList<string> Normalized = FormChangeRules.Normalize(Values);

			Problem = FormFieldChecks.CheckCount(Normalized.Count, this.validation.MinCount, this.validation.MaxCount);
			if (Problem != FormFieldProblem.None)
			{
				this.StopPendingCheck();
				Count = (Problem == FormFieldProblem.TooFew ? this.validation.MinCount : this.validation.MaxCount) ?? 0;
				return Problem;
			}

			if (Normalized.Count == 0)
			{
				this.StopPendingCheck();
				return FormFieldProblem.None;
			}

			// A validation the page can't unwrap is never handed to the form parser either.
			if (!this.validation.IsCheckable)
			{
				this.StopPendingCheck();
				return FormFieldProblem.CantCheck;
			}

			string? Other;

			if (this.patternCheck is null)
			{
				this.StopPendingCheck();
				Problem = this.CheckWithForm(this.ValuesForFormCheck(Normalized), out Count, out Other);
				this.otherError = Other;
				return Problem;
			}

			if (this.checkedValues is not null && SameValues(this.checkedValues, Normalized))
			{
				this.StopPendingCheck();
				Count = this.checkedCount;
				this.otherError = this.checkedOtherError;
				return this.checkedProblem;
			}

			FormCheckBudget? Budget = this.Host.LayoutBudget;

			if (this.ChecksWhileTyping && FormCheckBudget.Allows(Normalized, Budget))
			{
				this.StopPendingCheck();

				Stopwatch Watch = Stopwatch.StartNew();
				Problem = this.CheckPatternAndForm(Normalized, out Count, out Other);
				Budget?.Spend(Watch.Elapsed);

				this.Remember(Normalized, Problem, Count, Other);
				this.otherError = Other;
				return Problem;
			}

			if (!Changed)
			{
				// Values the form came with that are too many or too long to check on the main thread, or that come after the
				// form's budget is spent while the page lays it out: they go back as they came, and are checked once the user
				// changes them.
				this.StopPendingCheck();
				return FormFieldProblem.None;
			}

			Pending = true;
			this.StartCheck(Normalized);
			return FormFieldProblem.None;
		}

		/// <summary>
		/// Checks values against the field's pattern with the time limit, and then, if every value was checked in time, with the
		/// form parser's own check. May run off the main thread.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		/// <param name="Count">The number of answers the problem names, for too few or too many.</param>
		/// <param name="OtherError">The parser's own text for a problem the page doesn't know, or null.</param>
		/// <returns>What is wrong, or <see cref="FormFieldProblem.None"/>.</returns>
		private FormFieldProblem CheckPatternAndForm(IReadOnlyList<string> Values, out int Count, out string? OtherError)
		{
			Count = 0;
			OtherError = null;

			FormPatternCheck? Check = this.patternCheck;
			IReadOnlyList<string> ForForm = this.ValuesForFormCheck(Values);

			if (Check is not null)
			{
				FormPatternResult Match = Check.CheckAll(Values);

				if (Match == FormPatternResult.CannotCheck)
					return FormFieldProblem.CantCheck;
				else if (Match == FormPatternResult.NoMatch)
					return FormFieldProblem.Format;

				// The parser runs the pattern on the values as it gets them, so those must match in time first too. When only
				// the values as written match, the parser's check is left out: the pattern holds for what is sent.
				if (!ReferenceEquals(ForForm, Values))
				{
					Match = Check.CheckAll(ForForm);

					if (Match == FormPatternResult.CannotCheck)
						return FormFieldProblem.CantCheck;
					else if (Match == FormPatternResult.NoMatch)
						return FormFieldProblem.None;
				}
			}

			return this.CheckWithForm(ForForm, out Count, out OtherError);
		}

		/// <summary>
		/// Lets the form parser check values. Only one check of the field runs at a time, since the parser keeps its result on
		/// the field. May run off the main thread.
		/// </summary>
		/// <param name="Values">The values.</param>
		/// <param name="Count">The number of answers the problem names, for too few or too many.</param>
		/// <param name="OtherError">The parser's own text for a problem the page doesn't know, or null.</param>
		/// <returns>What is wrong, or <see cref="FormFieldProblem.None"/>.</returns>
		private FormFieldProblem CheckWithForm(IReadOnlyList<string> Values, out int Count, out string? OtherError)
		{
			Count = 0;
			OtherError = null;

			try
			{
				string? Error;

				lock (this.formCheckLock)
				{
					this.Field.Validate([.. Values]);
					Error = this.Field.Error;
				}

				FormFieldProblem Problem = FormErrorRules.ProblemOf(Error, out Count);

				if (Problem == FormFieldProblem.Other)
					OtherError = Error?.Trim();

				return Problem;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return FormFieldProblem.CantCheck;
			}
		}

		/// <summary>
		/// Remembers the result of a full check of values, so the same values aren't checked again.
		/// </summary>
		/// <param name="Values">The values checked, normalized.</param>
		/// <param name="Problem">What is wrong, or <see cref="FormFieldProblem.None"/>.</param>
		/// <param name="Count">The number of answers the problem names.</param>
		/// <param name="OtherError">The parser's own text for a problem the page doesn't know, or null.</param>
		private void Remember(IReadOnlyList<string> Values, FormFieldProblem Problem, int Count, string? OtherError)
		{
			this.checkedValues = Values;
			this.checkedProblem = Problem;
			this.checkedCount = Count;
			this.checkedOtherError = OtherError;
		}

		/// <summary>
		/// Starts checking values off the main thread a moment from now, unless the same values are being checked already. A
		/// check that is overtaken by a newer change is dropped.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		private void StartCheck(IReadOnlyList<string> Values)
		{
			if (this.pendingValues is not null && SameValues(this.pendingValues, Values))
				return;

			int Version = ++this.checkVersion;

			this.pendingValues = Values;
			this.pendingCheck = this.CheckLaterAsync(Values, Version);
		}

		/// <summary>
		/// Drops a check that runs off the main thread, if any, since the values it checks are no longer the answer's.
		/// </summary>
		private void StopPendingCheck()
		{
			if (this.pendingValues is null)
				return;

			this.pendingValues = null;
			this.checkVersion++;
		}

		/// <summary>
		/// Checks values off the main thread after a short pause, and shows the result if the answer still has those values.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		/// <param name="Version">The check's number, which a newer change replaces.</param>
		private async Task CheckLaterAsync(IReadOnlyList<string> Values, int Version)
		{
			try
			{
				await Task.Delay(checkDelayMilliseconds);

				if (Version != this.checkVersion)
					return;

				(FormFieldProblem Problem, int Count, string? Other) = await Task.Run(() =>
				{
					FormFieldProblem Found = this.CheckPatternAndForm(Values, out int Number, out string? Message);
					return (Found, Number, Message);
				});

				await MainThread.InvokeOnMainThreadAsync(() => this.ShowCheck(Values, Version, Problem, Count, Other));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// A check that failed counts as one that couldn't check, so the answer isn't left waiting.
				MainThread.BeginInvokeOnMainThread(() => this.ShowCheck(Values, Version, FormFieldProblem.CantCheck, 0, null));
			}
		}

		/// <summary>
		/// Shows the result of a check that ran off the main thread, if the answer still has the values checked.
		/// </summary>
		/// <param name="Values">The values checked, normalized.</param>
		/// <param name="Version">The check's number.</param>
		/// <param name="Problem">What is wrong, or <see cref="FormFieldProblem.None"/>.</param>
		/// <param name="Count">The number of answers the problem names.</param>
		/// <param name="OtherError">The parser's own text for a problem the page doesn't know, or null.</param>
		private void ShowCheck(IReadOnlyList<string> Values, int Version, FormFieldProblem Problem, int Count, string? OtherError)
		{
			try
			{
				if (Version != this.checkVersion)
					return;

				this.pendingValues = null;
				this.Remember(Values, Problem, Count, OtherError);
				this.Refresh();
				this.Host.FieldChecked(this);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static bool SameValues(IReadOnlyList<string> First, IReadOnlyList<string> Second)
		{
			return !FormChangeRules.IsChanged(First, Second, false);
		}

		private string TextForFormError(string Error)
		{
			FormFieldProblem Problem = FormErrorRules.ProblemOf(Error, out int Count);

			if (Problem == FormFieldProblem.Other)
				return Error.Trim();

			return this.MessageFor(Problem, Count);
		}

		private static string[]? CopyOf(string[]? Values)
		{
			return Values is null ? null : [.. Values];
		}
	}
}
