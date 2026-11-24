using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// A row in the list of the user's applications: the kind of ID, a dated line, and a chip that says where it is.
	/// </summary>
	public sealed partial class ApplicationRowItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="ApplicationRowItem"/> class.
		/// </summary>
		/// <param name="Key">A stable key of the row, the ID's identifier, for automation ids.</param>
		/// <param name="Kind">The kind of ID, such as "Personal ID" or "Basic ID".</param>
		/// <param name="DateText">The dated line, such as "Sent today at 18:20".</param>
		/// <param name="State">Where the application is.</param>
		/// <param name="ChipText">Where the application is, in words.</param>
		/// <param name="Identity">The ID the row opens, for an earlier ID.</param>
		public ApplicationRowItem(string Key, string Kind, string DateText, ApplicationListState State, string ChipText, LegalIdentity? Identity)
		{
			this.Key = Key;
			this.Kind = Kind;
			this.DateText = DateText;
			this.State = State;
			this.ChipText = ChipText;
			this.Identity = Identity;
		}

		/// <summary>
		/// Gets a stable key of the row, the ID's identifier, for automation ids.
		/// </summary>
		public string Key { get; }

		/// <summary>
		/// Gets the kind of ID, such as "Personal ID" or "Basic ID".
		/// </summary>
		public string Kind { get; }

		/// <summary>
		/// Gets the dated line, such as "Sent today at 18:20".
		/// </summary>
		public string DateText { get; }

		/// <summary>
		/// Gets where the application is.
		/// </summary>
		public ApplicationListState State { get; }

		/// <summary>
		/// Gets the stable key of the state, for automation ids.
		/// </summary>
		public string StateKey => ApplicationListRules.KeyOf(this.State);

		/// <summary>
		/// Gets where the application is, in words.
		/// </summary>
		public string ChipText { get; }

		/// <summary>
		/// Gets the tint of the chip.
		/// </summary>
		public Tint ChipTint => ApplicationListRules.TintOf(this.State);

		/// <summary>
		/// Gets the ID the row opens, for an earlier ID.
		/// </summary>
		public LegalIdentity? Identity { get; }

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;
	}
}
