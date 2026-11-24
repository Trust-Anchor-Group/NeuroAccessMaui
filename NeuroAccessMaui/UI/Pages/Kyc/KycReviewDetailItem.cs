namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A detail or photo of an application that the automatic check confirmed, or could not confirm, by its friendly name.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycReviewDetailItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycReviewDetailItem"/> class.
		/// </summary>
		/// <param name="Title">The detail's friendly name, such as the label the form uses for it.</param>
		/// <param name="Mapping">The mapping of the detail, or the file name of the photo without its extension.</param>
		/// <param name="IsPhoto">If the detail is a photo.</param>
		public KycReviewDetailItem(string Title, string Mapping, bool IsPhoto)
		{
			this.Title = Title;
			this.Mapping = Mapping;
			this.IsPhoto = IsPhoto;
		}

		/// <summary>
		/// Gets the detail's friendly name.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// Gets the mapping of the detail, or the file name of the photo without its extension.
		/// </summary>
		public string Mapping { get; }

		/// <summary>
		/// Gets a value indicating whether the detail is a photo.
		/// </summary>
		public bool IsPhoto { get; }
	}
}
