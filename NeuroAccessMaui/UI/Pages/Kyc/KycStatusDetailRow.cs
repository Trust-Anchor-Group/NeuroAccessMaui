namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A detail or photo on the application status page: a chip in the card of the details an operator checks, or a row
	/// under Already confirmed. It has the detail's name, its mapping, which keys its automation id, and, for a row, if a
	/// line separates it from the row above.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycStatusDetailRow
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycStatusDetailRow"/> class.
		/// </summary>
		/// <param name="Detail">The detail or photo.</param>
		/// <param name="ShowsDivider">If a line separates the row from the one above it.</param>
		public KycStatusDetailRow(KycReviewDetailItem Detail, bool ShowsDivider)
		{
			this.Detail = Detail;
			this.ShowsDivider = ShowsDivider;
		}

		/// <summary>
		/// Gets the detail or photo.
		/// </summary>
		public KycReviewDetailItem Detail { get; }

		/// <summary>
		/// Gets the detail's friendly name, such as the label the form uses for it.
		/// </summary>
		public string Title => this.Detail.Title;

		/// <summary>
		/// Gets the mapping of the detail, or the file name of the photo without its extension, such as <c>ADDR</c>,
		/// <c>BDATE</c> or <c>ProfilePhoto</c>. It is a stable key for automation ids.
		/// </summary>
		public string Mapping => this.Detail.Mapping;

		/// <summary>
		/// Gets a value indicating whether a line separates the row from the one above it.
		/// </summary>
		public bool ShowsDivider { get; }
	}
}
