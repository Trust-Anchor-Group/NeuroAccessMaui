using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A length of time (xs:duration), typed as hours, minutes and seconds and sent as PT#H#M#S. It reads durations with
	/// days, hours, minutes and whole seconds; a duration it can't edit that way shows as plain text instead.
	/// </summary>
	public sealed partial class DurationFieldItem : FormFieldItem
	{
		private string originalHours = string.Empty;
		private string originalMinutes = string.Empty;
		private string originalSeconds = string.Empty;

		/// <summary>
		/// The hours as the user typed them.
		/// </summary>
		[ObservableProperty]
		private string hours = string.Empty;

		/// <summary>
		/// The minutes as the user typed them.
		/// </summary>
		[ObservableProperty]
		private string minutes = string.Empty;

		/// <summary>
		/// The seconds as the user typed them.
		/// </summary>
		[ObservableProperty]
		private string seconds = string.Empty;

		/// <summary>
		/// Creates a duration answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		public DurationFieldItem(Field Field, IFormFieldHost Host)
			: base(Field, Host)
		{
			this.Initialize();
		}

		/// <summary>
		/// What a screen reader says for the hours input: the question's label and tags, and "hours".
		/// </summary>
		public string HoursSpokenName => this.SpokenName + ", " + FormTexts.Get(nameof(AppResources.Hours));

		/// <summary>
		/// What a screen reader says for the minutes input: the question's label and tags, and "minutes".
		/// </summary>
		public string MinutesSpokenName => this.SpokenName + ", " + FormTexts.Get(nameof(AppResources.Minutes));

		/// <summary>
		/// What a screen reader says for the seconds input: the question's label and tags, and "seconds".
		/// </summary>
		public string SecondsSpokenName => this.SpokenName + ", " + FormTexts.Get(nameof(AppResources.Seconds));

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Hours == this.originalHours && this.Minutes == this.originalMinutes && this.Seconds == this.originalSeconds)
					return this.OriginalValues;

				if (this.IsEmpty)
					return [];

				if (!this.TryRead(out FormDuration Duration))
					return [this.Hours + ":" + this.Minutes + ":" + this.Seconds];

				return [FormValueFormat.FormatDuration(Duration)];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue
		{
			get
			{
				List<string> Parts = [];

				if (!string.IsNullOrWhiteSpace(this.Hours))
					Parts.Add(this.Hours.Trim() + " " + FormTexts.Get(nameof(AppResources.FormUnitHours)));

				if (!string.IsNullOrWhiteSpace(this.Minutes))
					Parts.Add(this.Minutes.Trim() + " " + FormTexts.Get(nameof(AppResources.FormUnitMinutes)));

				if (!string.IsNullOrWhiteSpace(this.Seconds))
					Parts.Add(this.Seconds.Trim() + " " + FormTexts.Get(nameof(AppResources.FormUnitSeconds)));

				return string.Join(", ", Parts);
			}
		}

		private bool IsEmpty => string.IsNullOrWhiteSpace(this.Hours) && string.IsNullOrWhiteSpace(this.Minutes) &&
			string.IsNullOrWhiteSpace(this.Seconds);

		/// <summary>
		/// Tells if a field's values can be edited as hours, minutes and seconds.
		/// </summary>
		/// <param name="Values">The field's values.</param>
		/// <returns>If they can.</returns>
		public static bool CanEdit(IReadOnlyList<string>? Values)
		{
			IReadOnlyList<string> Normalized = FormChangeRules.Normalize(Values);
			return Normalized.Count == 1 && FormValueFormat.TryParseDuration(Normalized[0], out _);
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			if (this.IsEmpty)
				return this.IsRequired ? FormFieldProblem.Required : FormFieldProblem.None;

			return this.TryRead(out _) ? FormFieldProblem.None : FormFieldProblem.Duration;
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			if (Values.Count > 0 && FormValueFormat.TryParseDuration(Values[0], out FormDuration Duration))
			{
				this.Hours = Duration.Hours.ToString(this.Host.Culture);
				this.Minutes = Duration.Minutes.ToString(this.Host.Culture);
				this.Seconds = Duration.Seconds.ToString(this.Host.Culture);
			}
			else
			{
				this.Hours = string.Empty;
				this.Minutes = string.Empty;
				this.Seconds = string.Empty;
			}
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalHours = this.Hours;
			this.originalMinutes = this.Minutes;
			this.originalSeconds = this.Seconds;
		}

		/// <inheritdoc/>
		protected override void SpokenNameUpdated()
		{
			this.OnPropertyChanged(nameof(this.HoursSpokenName));
			this.OnPropertyChanged(nameof(this.MinutesSpokenName));
			this.OnPropertyChanged(nameof(this.SecondsSpokenName));
		}

		partial void OnHoursChanged(string Value)
		{
			this.ValueEdited();
		}

		partial void OnMinutesChanged(string Value)
		{
			this.ValueEdited();
		}

		partial void OnSecondsChanged(string Value)
		{
			this.ValueEdited();
		}

		private bool TryRead(out FormDuration Duration)
		{
			Duration = default;

			if (!this.TryReadPart(this.Hours, out int H) || !this.TryReadPart(this.Minutes, out int M) ||
				!this.TryReadPart(this.Seconds, out int S))
			{
				return false;
			}

			Duration = new FormDuration(H, M, S);
			return true;
		}

		private bool TryReadPart(string Text, out int Value)
		{
			Value = 0;

			if (string.IsNullOrWhiteSpace(Text))
				return true;

			NumberReading Reading = StrictNumber.Read(Text, this.Host.Culture, false);
			if (!Reading.IsNumber || decimal.Truncate(Reading.Value) != Reading.Value || Reading.Value > int.MaxValue)
				return false;

			Value = (int)Reading.Value;
			return true;
		}
	}
}
