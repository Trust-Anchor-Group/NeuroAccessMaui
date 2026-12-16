using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What the automatic check of an application confirmed, and what it left open, by friendly names.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycReviewDetailList
	{
		/// <summary>
		/// A list with nothing in it.
		/// </summary>
		public static readonly KycReviewDetailList Empty = new KycReviewDetailList(Array.Empty<KycReviewDetailItem>(), Array.Empty<KycReviewDetailItem>());

		/// <summary>
		/// Initializes a new instance of the <see cref="KycReviewDetailList"/> class.
		/// </summary>
		/// <param name="Open">The details and photos still open.</param>
		/// <param name="Confirmed">The details and photos confirmed.</param>
		public KycReviewDetailList(IReadOnlyList<KycReviewDetailItem> Open, IReadOnlyList<KycReviewDetailItem> Confirmed)
		{
			this.Open = Open;
			this.Confirmed = Confirmed;
		}

		/// <summary>
		/// Gets the details and photos still open: details first, then photos.
		/// </summary>
		public IReadOnlyList<KycReviewDetailItem> Open { get; }

		/// <summary>
		/// Gets the details and photos confirmed: details first, then photos.
		/// </summary>
		public IReadOnlyList<KycReviewDetailItem> Confirmed { get; }

		/// <summary>
		/// Gets how many details and photos the check looked at: those confirmed and those open.
		/// </summary>
		public int Total => this.Open.Count + this.Confirmed.Count;
	}
}
