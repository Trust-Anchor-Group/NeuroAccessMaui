using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A person or review service the user asked to confirm their details, as the application status page lists it, with
	/// where the request is.
	/// </summary>
	public sealed partial class KycAskedItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycAskedItem"/> class.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Name">The name shown.</param>
		/// <param name="WhenText">When the request was sent or answered, in words.</param>
		/// <param name="ChipText">Where the request is, in words.</param>
		/// <param name="ChipTint">The tint of the chip.</param>
		public KycAskedItem(KycReviewRequest Request, string Name, string WhenText, string ChipText, Tint ChipTint)
		{
			this.Request = Request;
			this.Name = Name;
			this.WhenText = WhenText;
			this.ChipText = ChipText;
			this.ChipTint = ChipTint;
		}

		/// <summary>
		/// Gets the request.
		/// </summary>
		public KycReviewRequest Request { get; }

		/// <summary>
		/// Gets the petition of the request, a stable key for automation ids.
		/// </summary>
		public string Key => this.Request.PetitionId;

		/// <summary>
		/// Gets the name shown: the person's or the service's.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// Gets a stable key for the colour of the avatar: the legal ID asked.
		/// </summary>
		public string ColorKey => string.IsNullOrEmpty(this.Request.ReviewerId) ? this.Name : this.Request.ReviewerId;

		/// <summary>
		/// Gets a value indicating whether a review service was asked, which shows as a square tile.
		/// </summary>
		public bool IsService => this.Request.Kind == KycReviewRequestKind.Service;

		/// <summary>
		/// Gets when the request was sent or answered, in words.
		/// </summary>
		public string WhenText { get; }

		/// <summary>
		/// Gets where the request is, in words, such as "Confirmed" or "Waiting".
		/// </summary>
		public string ChipText { get; }

		/// <summary>
		/// Gets the tint of the chip.
		/// </summary>
		public Tint ChipTint { get; }

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;
	}
}
