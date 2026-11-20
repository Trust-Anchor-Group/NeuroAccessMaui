using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// A choice of who an answer applies to, as a row on the access request page. The chosen row shows a check.
	/// </summary>
	public sealed partial class ThingScopeChoice : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates a choice.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Text">The choice, in words.</param>
		/// <param name="IsChosen">If it is chosen at first.</param>
		public ThingScopeChoice(ThingAccessScope Scope, string Text, bool IsChosen)
		{
			this.Scope = Scope;
			this.Text = Text;
			this.Id = ThingAccessTexts.ScopeId(Scope);
			this.IsChosen = IsChosen;
		}

		/// <summary>
		/// Who the answer applies to.
		/// </summary>
		public ThingAccessScope Scope { get; }

		/// <summary>
		/// The choice, in words.
		/// </summary>
		public string Text { get; }

		/// <summary>
		/// A stable key for the row's automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// If this is the choice.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChosenDescription))]
		private bool isChosen;

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// What screen readers add for the check on the chosen row, or null on the others.
		/// </summary>
		public string? ChosenDescription => this.IsChosen ? ServiceRef.Localizer[nameof(AppResources.ThingAccessSelected)].Value : null;
	}
}
