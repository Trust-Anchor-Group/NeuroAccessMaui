using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// A line of the checklist on the page where the user confirms someone's details: a detail, or the final signature, with
	/// whether it is done, asked now, or still to come.
	/// </summary>
	public sealed partial class PeerReviewItem : ObservableObject
	{
		/// <summary>
		/// Creates a checklist line.
		/// </summary>
		/// <param name="Step">The detail, or <see cref="ReviewStep.Consent"/> for the signature.</param>
		/// <param name="Title">What the line is about, such as "Address".</param>
		/// <param name="ShowsDivider">If a line is drawn above it. Off for the first.</param>
		public PeerReviewItem(ReviewStep Step, string Title, bool ShowsDivider)
		{
			this.Step = Step;
			this.Title = Title;
			this.ShowsDivider = ShowsDivider;
		}

		/// <summary>
		/// The detail, or <see cref="ReviewStep.Consent"/> for the signature.
		/// </summary>
		public ReviewStep Step { get; }

		/// <summary>
		/// What the line is about.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// If a line is drawn above it.
		/// </summary>
		public bool ShowsDivider { get; }

		/// <summary>
		/// If the user has confirmed it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Note))]
		[NotifyPropertyChangedFor(nameof(IsTodo))]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private bool isDone;

		/// <summary>
		/// If the user is asked about it now.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsTodo))]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private bool isCurrent;

		/// <summary>
		/// If it is still to come.
		/// </summary>
		public bool IsTodo => !this.IsDone && !this.IsCurrent;

		/// <summary>
		/// The word after a confirmed detail, "Correct", or null.
		/// </summary>
		public string? Note => this.IsDone ? ServiceRef.Localizer[nameof(AppResources.PeerReviewCorrect)].Value : null;

		/// <summary>
		/// What screen readers say for the line, with its state in words.
		/// </summary>
		public string SpokenText
		{
			get
			{
				string State;

				if (this.IsDone)
					State = ServiceRef.Localizer[nameof(AppResources.PeerReviewCorrect)];
				else if (this.IsCurrent)
					State = ServiceRef.Localizer[nameof(AppResources.PeerReviewAskedNow)];
				else
					State = ServiceRef.Localizer[nameof(AppResources.PeerReviewToCome)];

				return this.Title + ", " + State;
			}
		}
	}
}
