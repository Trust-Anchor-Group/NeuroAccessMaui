using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A number answer. The user types it the way the app's culture writes numbers; it goes back written with the invariant
	/// culture. A whole number with a range gets minus and plus buttons.
	/// </summary>
	public sealed partial class NumberFieldItem : FormFieldItem
	{
		private readonly decimal? formMin;
		private readonly decimal? formMax;
		private readonly decimal? min;
		private readonly decimal? max;
		private string originalText = string.Empty;

		/// <summary>
		/// The number as the user typed it.
		/// </summary>
		[ObservableProperty]
		private string text = string.Empty;

		/// <summary>
		/// Creates a number answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		/// <param name="Kind">The kind of number.</param>
		public NumberFieldItem(Field Field, IFormFieldHost Host, FormValueKind Kind)
			: base(Field, Host)
		{
			this.Kind = Kind;

			if (FormValueFormat.TryParseNumber(this.RangeMin, out decimal Low))
				this.formMin = Low;

			if (FormValueFormat.TryParseNumber(this.RangeMax, out decimal High))
				this.formMax = High;

			(this.min, this.max) = FormNumberRules.RangeOf(Kind, this.formMin, this.formMax);
			this.HasStepper = FormNumberRules.IsWholeNumber(Kind) && (this.formMin.HasValue || this.formMax.HasValue);

			this.Initialize();
		}

		/// <summary>
		/// The kind of number.
		/// </summary>
		public FormValueKind Kind { get; }

		/// <summary>
		/// If the answer has minus and plus buttons.
		/// </summary>
		public bool HasStepper { get; }

		/// <summary>
		/// If the number may be negative, so the keyboard needs a minus key.
		/// </summary>
		public bool AllowsNegative => FormNumberRules.AllowsNegative(this.min);

		/// <summary>
		/// What a screen reader says for the minus button.
		/// </summary>
		public string DecreaseText => FormTexts.Format(nameof(AppResources.FormDecrease), this.Label);

		/// <summary>
		/// What a screen reader says for the plus button.
		/// </summary>
		public string IncreaseText => FormTexts.Format(nameof(AppResources.FormIncrease), this.Label);

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Text == this.originalText)
					return this.OriginalValues;

				if (string.IsNullOrWhiteSpace(this.Text))
					return [];

				NumberReading Reading = this.Read();
				return Reading.IsNumber ? [FormValueFormat.FormatNumber(Reading.Value)] : [this.Text];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.Text;

		/// <summary>
		/// Lowers the number by one, within the range.
		/// </summary>
		[RelayCommand]
		private void Decrease()
		{
			this.Step(-1);
		}

		/// <summary>
		/// Raises the number by one, within the range.
		/// </summary>
		[RelayCommand]
		private void Increase()
		{
			this.Step(1);
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			if (string.IsNullOrWhiteSpace(this.Text))
				return this.IsRequired ? FormFieldProblem.Required : FormFieldProblem.None;

			return FormNumberRules.Check(this.Read(), this.Kind, this.formMin, this.formMax);
		}

		/// <inheritdoc/>
		protected override string RangeMessage()
		{
			string? Low = this.min.HasValue ? FormValueFormat.DisplayNumber(this.min.Value, this.Host.Culture) : null;
			string? High = this.max.HasValue ? FormValueFormat.DisplayNumber(this.max.Value, this.Host.Culture) : null;

			if (Low is not null && High is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorNumberRange), Low, High);
			else if (Low is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorAtLeast), Low);
			else if (High is not null)
				return FormTexts.Format(nameof(AppResources.FormErrorAtMost), High);
			else
				return FormTexts.Get(nameof(AppResources.FormErrorOutOfRange));
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			string Value = Values.Count > 0 ? Values[0] : string.Empty;

			if (FormValueFormat.TryParseNumber(Value, out decimal Number))
				this.Text = FormValueFormat.DisplayNumber(Number, this.Host.Culture);
			else
				this.Text = Value;
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalText = this.Text;
		}

		partial void OnTextChanged(string Value)
		{
			this.ValueEdited();
		}

		private NumberReading Read()
		{
			return StrictNumber.Read(this.Text, this.Host.Culture, true);
		}

		private void Step(int Direction)
		{
			NumberReading Reading = this.Read();
			decimal? Current = Reading.IsNumber ? Reading.Value : null;
			decimal Next = FormNumberRules.Step(Current, Direction, this.min, this.max);

			this.Text = FormValueFormat.DisplayNumber(Next, this.Host.Culture);
		}
	}
}
