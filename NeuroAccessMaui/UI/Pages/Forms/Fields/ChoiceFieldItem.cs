using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A choice of one option (list-single). Five options or fewer show as radio buttons in a box; more show as a field that
	/// opens a searchable sheet. The form gets the option's value and the user sees its label.
	/// </summary>
	public sealed partial class ChoiceFieldItem : FormFieldItem
	{
		private string? selectedValue;
		private string? originalValue;

		/// <summary>
		/// The label of the chosen option, or the value when it isn't one of the options.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasSelection))]
		[NotifyPropertyChangedFor(nameof(ChooserText))]
		private string selectedLabel = string.Empty;

		/// <summary>
		/// Creates a choice of one option.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		public ChoiceFieldItem(Field Field, IFormFieldHost Host)
			: base(Field, Host)
		{
			List<FormOptionItem> Items = [];
			KeyValuePair<string, string>[] Options = Field.Options ?? [];

			foreach (KeyValuePair<string, string> Option in Options)
			{
				string Value = Option.Value ?? string.Empty;
				string Label = string.IsNullOrWhiteSpace(Option.Key) ? Value : Option.Key.Trim();

				Items.Add(new FormOptionItem(this.Var, Value, Label, Items.Count > 0, this.Choose));
			}

			this.Options = Items;
			this.UsesSheet = FormListDisplay.SingleUsesSheet(Items.Count);

			this.Initialize();
		}

		/// <summary>
		/// The options, in the form's order.
		/// </summary>
		public IReadOnlyList<FormOptionItem> Options { get; }

		/// <summary>
		/// If the options show behind a field that opens a sheet.
		/// </summary>
		public bool UsesSheet { get; }

		/// <summary>
		/// If the options show as radio buttons in the page.
		/// </summary>
		public bool UsesList => !this.UsesSheet;

		/// <summary>
		/// If an option is chosen.
		/// </summary>
		public bool HasSelection => this.SelectedLabel.Length > 0;

		/// <summary>
		/// What the field that opens the sheet shows: the chosen option, or "Choose".
		/// </summary>
		public override string ChooserText => this.HasSelection ? this.SelectedLabel : FormTexts.Get(nameof(AppResources.FormChoose));

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.selectedValue == this.originalValue)
					return this.OriginalValues;

				return this.selectedValue is null ? [] : [this.selectedValue];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.SelectedLabel;

		/// <summary>
		/// Opens the searchable sheet of options.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenSheetAsync()
		{
			string? Value = await FormOptionSheet.PickOneAsync(this.Label, this.Options, this.selectedValue);

			if (Value is not null && Value != this.selectedValue)
			{
				this.Select(Value);
				this.ValueEdited();
			}
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			return FormFieldChecks.IsMissing(this.IsRequired, Values) ? FormFieldProblem.RequiredChoice : FormFieldProblem.None;
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			this.Select(Values.Count > 0 ? Values[0] : null);
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalValue = this.selectedValue;
		}

		/// <summary>
		/// Lets the first option of a list in the page speak the question, since the label above the list is left out of what
		/// a screen reader reads.
		/// </summary>
		protected override void SpokenNameUpdated()
		{
			if (this.UsesList && this.Options.Count > 0)
				this.Options[0].SpeakQuestion(this.SpokenName, this.Description);
		}

		private void Choose(FormOptionItem Option)
		{
			if (Option.Value == this.selectedValue)
				return;

			this.Select(Option.Value);
			this.ValueEdited();
		}

		private void Select(string? Value)
		{
			string? Label = null;

			foreach (FormOptionItem Option in this.Options)
			{
				bool Selected = Value is not null && Option.Value == Value;
				Option.IsSelected = Selected;

				if (Selected && Label is null)
					Label = Option.Label;
			}

			this.selectedValue = Value;
			this.SelectedLabel = Label ?? Value ?? string.Empty;
		}
	}
}
