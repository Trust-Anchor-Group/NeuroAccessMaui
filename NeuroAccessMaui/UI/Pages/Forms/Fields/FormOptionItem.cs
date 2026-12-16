using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// One option of a choice: the value the form gets, the label the user sees, and if it is chosen.
	/// </summary>
	public sealed partial class FormOptionItem : ObservableObject
	{
		private readonly Action<FormOptionItem> choose;

		/// <summary>
		/// If the option is chosen.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenName))]
		private bool isSelected;

		/// <summary>
		/// What a screen reader says for the question before the option: the question's label and tags on the first option of
		/// a list shown in the page, so the question is heard when the list is reached; otherwise an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenName))]
		private string question = string.Empty;

		/// <summary>
		/// The question's description, read as a hint on the first option of a list shown in the page; otherwise an empty
		/// string.
		/// </summary>
		[ObservableProperty]
		private string questionHint = string.Empty;

		/// <summary>
		/// Creates an option.
		/// </summary>
		/// <param name="Var">The variable name of the field the option belongs to.</param>
		/// <param name="Value">The value the form gets.</param>
		/// <param name="Label">The label the user sees.</param>
		/// <param name="ShowsDivider">If a line separates the option from the one above it.</param>
		/// <param name="Choose">Called when the user taps the option.</param>
		public FormOptionItem(string Var, string Value, string Label, bool ShowsDivider, Action<FormOptionItem> Choose)
		{
			this.Value = Value;
			this.Label = Label;
			this.ShowsDivider = ShowsDivider;
			this.AutomationKey = Var + "|" + Value;
			this.choose = Choose;
		}

		/// <summary>
		/// The value the form gets.
		/// </summary>
		public string Value { get; }

		/// <summary>
		/// The label the user sees.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// If a line separates the option from the one above it.
		/// </summary>
		public bool ShowsDivider { get; }

		/// <summary>
		/// The key of the option's automation id: the field's variable name and the option's value, joined with |.
		/// </summary>
		public string AutomationKey { get; }

		/// <summary>
		/// What a screen reader says for the option: the question, on the first option of a list in the page, then the option's
		/// label, and if it is chosen.
		/// </summary>
		public string SpokenName
		{
			get
			{
				string Option = FormTexts.Format(
					this.IsSelected ? nameof(AppResources.FormOptionSelected) : nameof(AppResources.FormOptionNotSelected), this.Label);

				return this.Question.Length > 0 ? this.Question + ", " + Option : Option;
			}
		}

		/// <summary>
		/// Lets the option speak the question it belongs to, as the first option of a list in the page does.
		/// </summary>
		/// <param name="Name">The question's label and tags, or an empty string.</param>
		/// <param name="Hint">The question's description, or an empty string.</param>
		public void SpeakQuestion(string Name, string Hint)
		{
			this.Question = Name;
			this.QuestionHint = Hint;
		}

		/// <summary>
		/// Chooses the option, or for several choices, turns it on or off.
		/// </summary>
		[RelayCommand]
		private void Choose()
		{
			this.choose(this);
		}
	}
}
