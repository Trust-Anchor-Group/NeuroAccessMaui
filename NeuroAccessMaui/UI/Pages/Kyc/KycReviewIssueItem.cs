namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Represents a detail that the reviewer asked the user to fix after an identity application was reviewed.
	/// </summary>
	/// <remarks>
	/// When <see cref="Mapping"/> matches a field in the form, the user can open that field directly. Plain .NET without MAUI,
	/// so unit tests can link it.
	/// </remarks>
	public sealed class KycReviewIssueItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycReviewIssueItem"/> class.
		/// </summary>
		/// <param name="Title">Issue title, usually the label of the affected detail.</param>
		/// <param name="Description">Issue description, usually the reviewer's reason. May be empty.</param>
		/// <param name="Mapping">Optional KYC mapping of the affected field.</param>
		/// <param name="CanOpen">Whether the affected field can be opened for editing.</param>
		/// <param name="IsPhoto">Whether the affected detail is a photo.</param>
		/// <param name="ActionText">The text of the button that opens the detail, such as "Change", or an empty string.</param>
		/// <param name="ActionDescription">What screen readers say for that button, naming the detail, such as "Change
		/// address", or an empty string.</param>
		public KycReviewIssueItem(string Title, string Description, string? Mapping, bool CanOpen, bool IsPhoto = false,
			string ActionText = "", string ActionDescription = "")
		{
			this.Title = Title;
			this.Description = Description;
			this.Mapping = Mapping;
			this.CanOpen = CanOpen && !string.IsNullOrWhiteSpace(Mapping);
			this.IsPhoto = IsPhoto;
			this.ActionText = ActionText;
			this.ActionDescription = ActionDescription;
		}

		/// <summary>
		/// Gets the text of the button that opens the detail, such as "Change" or "Take a new photo".
		/// </summary>
		public string ActionText { get; }

		/// <summary>
		/// Gets what screen readers say for the button that opens the detail, naming the detail, such as "Change address".
		/// </summary>
		public string ActionDescription { get; }

		/// <summary>
		/// Gets a copy of the issue with the text and spoken name of the button that opens the detail.
		/// </summary>
		/// <param name="Text">The text of the button.</param>
		/// <param name="Description">What screen readers say for the button.</param>
		/// <returns>The copy.</returns>
		public KycReviewIssueItem WithAction(string Text, string Description)
		{
			return new KycReviewIssueItem(this.Title, this.Description, this.Mapping, this.CanOpen, this.IsPhoto, Text, Description);
		}

		/// <summary>
		/// Gets the issue title.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// Gets the issue description.
		/// </summary>
		public string Description { get; }

		/// <summary>
		/// Gets a value indicating whether the issue has a description to show.
		/// </summary>
		public bool HasDescription => !string.IsNullOrWhiteSpace(this.Description);

		/// <summary>
		/// Gets the optional KYC mapping of the affected field.
		/// </summary>
		public string? Mapping { get; }

		/// <summary>
		/// Gets a value indicating whether tapping the issue opens the affected field.
		/// </summary>
		public bool CanOpen { get; }

		/// <summary>
		/// Gets a value indicating whether the affected detail is a photo, such as the photo of the user or of a document.
		/// </summary>
		public bool IsPhoto { get; }

		/// <summary>
		/// Gets a value indicating whether the affected detail is something other than a photo.
		/// </summary>
		public bool IsDetail => !this.IsPhoto;
	}
}
