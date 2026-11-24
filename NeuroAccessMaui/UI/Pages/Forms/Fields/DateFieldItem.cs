using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A date, a time of day, or both. The phone's own pickers show them in the user's format; they go back as ISO 8601:
	/// yyyy-MM-dd, HH:mm:ss, or an XML date and time, in UTC when the form gave a time zone. A time of day the form gave with
	/// a time zone is shown as written and goes back in that zone.
	/// </summary>
	public sealed partial class DateFieldItem : FormFieldItem
	{
		private DateTime? originalDate;
		private TimeSpan? originalTime;
		private bool hasZone;
		private string? timeZone;

		/// <summary>
		/// The picked date, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasDate))]
		[NotifyPropertyChangedFor(nameof(CanClear))]
		private DateTime? date;

		/// <summary>
		/// The picked time of day, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasTime))]
		[NotifyPropertyChangedFor(nameof(CanClear))]
		private TimeSpan? time;

		/// <summary>
		/// Creates a date or time answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		/// <param name="Kind">A date, a time, or a date and time.</param>
		public DateFieldItem(Field Field, IFormFieldHost Host, FormValueKind Kind)
			: base(Field, Host)
		{
			this.Kind = Kind;
			this.Initialize();
		}

		/// <summary>
		/// A date, a time, or a date and time.
		/// </summary>
		public FormValueKind Kind { get; }

		/// <summary>
		/// If the answer has a date part.
		/// </summary>
		public bool ShowsDate => this.Kind != FormValueKind.Time;

		/// <summary>
		/// If the answer has a time part.
		/// </summary>
		public bool ShowsTime => this.Kind != FormValueKind.Date;

		/// <summary>
		/// If a date is picked.
		/// </summary>
		public bool HasDate => this.Date.HasValue;

		/// <summary>
		/// If a time is picked.
		/// </summary>
		public bool HasTime => this.Time.HasValue;

		/// <summary>
		/// If the answer can be cleared: it is not required and something is picked.
		/// </summary>
		public bool CanClear => !this.IsRequired && (this.Date.HasValue || this.Time.HasValue);

		/// <summary>
		/// What the date input says before a date is picked.
		/// </summary>
		public string DatePlaceholder => FormTexts.Get(nameof(AppResources.FormPickDate));

		/// <summary>
		/// What the time input says before a time is picked.
		/// </summary>
		public string TimePlaceholder => FormTexts.Get(nameof(AppResources.FormPickTime));

		/// <summary>
		/// What a screen reader says for the button that clears the answer.
		/// </summary>
		public string ClearText => FormTexts.Format(nameof(AppResources.FormClearAnswer), this.Label);

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Date == this.originalDate && this.Time == this.originalTime)
					return this.OriginalValues;

				switch (this.Kind)
				{
					case FormValueKind.Date:
						return this.Date.HasValue ? [FormValueFormat.FormatDate(this.Date.Value)] : [];

					case FormValueKind.Time:
						return this.Time.HasValue ? [FormValueFormat.FormatTime(this.Time.Value, this.timeZone)] : [];

					default:
						if (!this.Date.HasValue || !this.Time.HasValue)
							return [];

						DateTime Value = this.Date.Value.Date + this.Time.Value;
						return [FormValueFormat.FormatDateTime(Value, this.hasZone, TimeZoneInfo.Local)];
				}
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue
		{
			get
			{
				List<string> Parts = [];

				if (this.ShowsDate && this.Date.HasValue)
					Parts.Add(this.Date.Value.ToString("d", this.Host.Culture));

				if (this.ShowsTime && this.Time.HasValue)
					Parts.Add(DateTime.Today.Add(this.Time.Value).ToString("t", this.Host.Culture));

				return string.Join(", ", Parts);
			}
		}

		/// <summary>
		/// Clears the date and time.
		/// </summary>
		[RelayCommand]
		private void Clear()
		{
			this.Date = null;
			this.Time = null;
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			bool NeedsDate = this.ShowsDate && !this.Date.HasValue;
			bool NeedsTime = this.ShowsTime && !this.Time.HasValue;

			if (this.Kind == FormValueKind.DateTime && NeedsDate != NeedsTime)
				return FormFieldProblem.DateAndTime;

			if (!this.IsRequired)
				return FormFieldProblem.None;

			if (NeedsDate)
				return this.Kind == FormValueKind.DateTime && NeedsTime ? FormFieldProblem.DateAndTime : FormFieldProblem.RequiredDate;

			if (NeedsTime)
				return FormFieldProblem.RequiredTime;

			return FormFieldProblem.None;
		}

		/// <inheritdoc/>
		protected override string? DisplayBound(string? Bound)
		{
			if (string.IsNullOrEmpty(Bound))
				return null;

			switch (this.Kind)
			{
				case FormValueKind.Date:
					return FormValueFormat.TryParseDate(Bound, out DateTime Day) ? Day.ToString("d", this.Host.Culture) : Bound;

				case FormValueKind.Time:
					return FormValueFormat.TryParseTime(Bound, out TimeSpan Clock)
						? DateTime.Today.Add(Clock).ToString("t", this.Host.Culture)
						: Bound;

				default:
					return FormValueFormat.TryParseDateTime(Bound, TimeZoneInfo.Local, out DateTime Moment, out _)
						? Moment.ToString("g", this.Host.Culture)
						: Bound;
			}
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			string? Value = Values.Count > 0 ? Values[0] : null;
			DateTime? NewDate = null;
			TimeSpan? NewTime = null;

			switch (this.Kind)
			{
				case FormValueKind.Date:
					if (FormValueFormat.TryParseDate(Value, out DateTime Day))
						NewDate = Day;
					break;

				case FormValueKind.Time:
					if (FormValueFormat.TryParseTime(Value, out TimeSpan Clock, out string? Zone))
					{
						NewTime = Clock;
						this.timeZone = Zone;
					}
					break;

				default:
					if (FormValueFormat.TryParseDateTime(Value, TimeZoneInfo.Local, out DateTime Moment, out bool Zoned))
					{
						NewDate = Moment.Date;
						NewTime = Moment.TimeOfDay;
						this.hasZone = Zoned;
					}
					break;
			}

			this.Date = NewDate;
			this.Time = NewTime;
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalDate = this.Date;
			this.originalTime = this.Time;
		}

		/// <summary>
		/// The form parser reads a time of day without a time zone only, so a time with one is checked without it.
		/// </summary>
		/// <param name="Values">The values, normalized.</param>
		/// <returns>The values for the parser's check; the same list when no value has a time zone.</returns>
		protected override IReadOnlyList<string> ValuesForFormCheck(IReadOnlyList<string> Values)
		{
			if (this.Kind != FormValueKind.Time)
				return Values;

			List<string> WithoutZone = new(Values.Count);
			bool Changed = false;

			foreach (string Value in Values)
			{
				if (FormValueFormat.TryParseTime(Value, out TimeSpan Clock, out string? Zone) && Zone is not null)
				{
					WithoutZone.Add(FormValueFormat.FormatTime(Clock));
					Changed = true;
				}
				else
					WithoutZone.Add(Value);
			}

			return Changed ? WithoutZone : Values;
		}

		partial void OnDateChanged(DateTime? Value)
		{
			this.ValueEdited();
		}

		partial void OnTimeChanged(TimeSpan? Value)
		{
			this.ValueEdited();
		}
	}
}
