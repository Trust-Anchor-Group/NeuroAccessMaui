using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Fields;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// A tab on a form page, for one page of the form's layout.
	/// </summary>
	public sealed partial class FormTabItem : ObservableObject
	{
		private readonly Action<FormTabItem> select;

		/// <summary>
		/// If the tab is the one shown.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenName))]
		private bool isSelected;

		/// <summary>
		/// If an answer on the tab shows an error.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenName))]
		private bool hasErrors;

		/// <summary>
		/// Creates a tab.
		/// </summary>
		/// <param name="Key">The page's position in the form, from 1, which keys the tab's automation id.</param>
		/// <param name="Label">The tab's label.</param>
		/// <param name="Blocks">The groups the tab shows.</param>
		/// <param name="Select">Called when the user taps the tab.</param>
		public FormTabItem(string Key, string Label, IReadOnlyList<FormBlockItem> Blocks, Action<FormTabItem> Select)
		{
			this.Key = Key;
			this.Label = Label;
			this.Blocks = Blocks;
			this.select = Select;

			List<FormFieldItem> Fields = [];

			foreach (FormBlockItem Block in Blocks)
			{
				foreach (FormElementItem Element in Block.Elements)
				{
					if (Element is FormFieldItem Field)
						Fields.Add(Field);
				}
			}

			this.Fields = Fields;
		}

		/// <summary>
		/// The page's position in the form, from 1.
		/// </summary>
		public string Key { get; }

		/// <summary>
		/// The tab's label.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// The groups the tab shows.
		/// </summary>
		public IReadOnlyList<FormBlockItem> Blocks { get; }

		/// <summary>
		/// The answers on the tab.
		/// </summary>
		public IReadOnlyList<FormFieldItem> Fields { get; }

		/// <summary>
		/// What a screen reader says for the tab: its label, if an answer on it needs a fix, and if it is shown.
		/// </summary>
		public string SpokenName
		{
			get
			{
				string Name = this.HasErrors ? FormTexts.Format(nameof(AppResources.FormTabNeedsFix), this.Label) : this.Label;

				if (this.IsSelected)
					Name = FormTexts.Format(nameof(AppResources.FormOptionSelected), Name);

				return Name;
			}
		}

		/// <summary>
		/// Shows the tab.
		/// </summary>
		[RelayCommand]
		private void Select()
		{
			this.select(this);
		}
	}
}
