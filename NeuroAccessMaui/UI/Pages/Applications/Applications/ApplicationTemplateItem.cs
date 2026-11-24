using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// A row in the list of applications the provider offers to start.
	/// </summary>
	public sealed partial class ApplicationTemplateItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="ApplicationTemplateItem"/> class.
		/// </summary>
		/// <param name="Template">The application the provider offers.</param>
		public ApplicationTemplateItem(KycApplicationTemplate Template)
		{
			this.Template = Template;
		}

		/// <summary>
		/// Gets the application the provider offers.
		/// </summary>
		public KycApplicationTemplate Template { get; }

		/// <summary>
		/// Gets a stable key of the application, its item on the provider's list, for automation ids.
		/// </summary>
		public string? Key => this.Template.Source?.ItemId;

		/// <summary>
		/// Gets the application's name.
		/// </summary>
		public string DisplayName => this.Template.DisplayName;

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;
	}
}
