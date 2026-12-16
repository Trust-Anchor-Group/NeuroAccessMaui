using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A choice of several options (list-multi). Eight options or fewer show as check boxes in a box; more show as a field that
	/// opens a searchable sheet. Values the form came with that aren't among the options are kept.
	/// </summary>
	public sealed partial class MultiChoiceFieldItem : FormFieldItem
	{
		private readonly List<string> extraValues = [];
		private HashSet<string> originalSelection = new(StringComparer.Ordinal);

		/// <summary>
		/// The labels of the chosen options, separated by commas.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChooserText))]
		private string selectedSummary = string.Empty;

		/// <summary>
		/// Creates a choice of several options.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		public MultiChoiceFieldItem(Field Field, IFormFieldHost Host)
			: base(Field, Host)
		{
			List<FormOptionItem> Items = [];
			KeyValuePair<string, string>[] Options = Field.Options ?? [];

			foreach (KeyValuePair<string, string> Option in Options)
			{
				string Value = Option.Value ?? string.Empty;
				string Label = string.IsNullOrWhiteSpace(Option.Key) ? Value : Option.Key.Trim();

				Items.Add(new FormOptionItem(this.Var, Value, Label, Items.Count > 0, this.Toggle));
			}

			this.Options = Items;
			this.UsesSheet = FormListDisplay.MultipleUsesSheet(Items.Count);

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
		/// If the options show as check boxes in the page.
		/// </summary>
		public bool UsesList => !this.UsesSheet;

		/// <summary>
		/// What the field that opens the sheet shows: the chosen options, or "Choose".
		/// </summary>
		public override string ChooserText => this.SelectedSummary.Length > 0 ? this.SelectedSummary : FormTexts.Get(nameof(AppResources.FormChoose));

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				HashSet<string> Selection = this.Selection();

				if (Selection.SetEquals(this.originalSelection))
					return this.OriginalValues;

				List<string> Values = [];

				foreach (FormOptionItem Option in this.Options)
				{
					if (Option.IsSelected && !Values.Contains(Option.Value))
						Values.Add(Option.Value);
				}

				Values.AddRange(this.extraValues);
				return Values;
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.SelectedSummary;

		/// <inheritdoc/>
		protected override bool IsMultiValued => true;

		/// <inheritdoc/>
		protected override bool IsUnordered => true;

		/// <summary>
		/// Opens the searchable sheet of options.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenSheetAsync()
		{
			IReadOnlyCollection<string>? Values = await FormOptionSheet.PickSeveralAsync(this.Label, this.Options, this.Selection());
			if (Values is null)
				return;

			HashSet<string> Chosen = new(Values, StringComparer.Ordinal);
			if (Chosen.SetEquals(this.Selection()))
				return;

			foreach (FormOptionItem Option in this.Options)
				Option.IsSelected = Chosen.Contains(Option.Value);

			this.UpdateSummary();
			this.ValueEdited();
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			return FormFieldChecks.IsMissing(this.IsRequired, Values) ? FormFieldProblem.RequiredChoice : FormFieldProblem.None;
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			HashSet<string> Chosen = new(Values, StringComparer.Ordinal);
			HashSet<string> Known = new(StringComparer.Ordinal);

			foreach (FormOptionItem Option in this.Options)
			{
				Option.IsSelected = Chosen.Contains(Option.Value);
				Known.Add(Option.Value);
			}

			this.extraValues.Clear();

			foreach (string Value in Values)
			{
				if (!Known.Contains(Value) && !this.extraValues.Contains(Value))
					this.extraValues.Add(Value);
			}

			this.UpdateSummary();
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalSelection = this.Selection();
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

		private void Toggle(FormOptionItem Option)
		{
			Option.IsSelected = !Option.IsSelected;
			this.UpdateSummary();
			this.ValueEdited();
		}

		private HashSet<string> Selection()
		{
			HashSet<string> Result = new(StringComparer.Ordinal);

			foreach (FormOptionItem Option in this.Options)
			{
				if (Option.IsSelected)
					Result.Add(Option.Value);
			}

			return Result;
		}

		private void UpdateSummary()
		{
			List<string> Labels = [];

			foreach (FormOptionItem Option in this.Options)
			{
				if (Option.IsSelected)
					Labels.Add(Option.Label);
			}

			Labels.AddRange(this.extraValues);
			this.SelectedSummary = string.Join(", ", Labels);
		}
	}
}
