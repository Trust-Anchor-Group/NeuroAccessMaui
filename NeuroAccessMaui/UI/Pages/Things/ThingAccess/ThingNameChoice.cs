using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// A value or setting of a thing that the user can allow or not, as a row with a switch on the access request page.
	/// </summary>
	public sealed partial class ThingNameChoice : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates a choice.
		/// </summary>
		/// <param name="Name">The name of the value or setting, as the thing names it.</param>
		/// <param name="IsChosen">If it is allowed at first.</param>
		public ThingNameChoice(string Name, bool IsChosen)
		{
			this.Name = Name;
			this.IsChosen = IsChosen;
		}

		/// <summary>
		/// The name of the value or setting, as the thing names it. It also keys the row's automation id.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// If the value or setting is allowed.
		/// </summary>
		[ObservableProperty]
		private bool isChosen;

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;
	}
}
