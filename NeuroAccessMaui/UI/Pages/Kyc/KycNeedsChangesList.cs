using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What the user is asked to change after a review: one item per detail or photo the reviewer named, or, when the review
	/// names none, the reviewer's message on its own.
	/// </summary>
	/// <remarks>
	/// Made by <see cref="KycNeedsChanges.Build"/>. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycNeedsChangesList
	{
		/// <summary>
		/// A list with nothing to change and no message.
		/// </summary>
		public static readonly KycNeedsChangesList Empty = new KycNeedsChangesList([], null);

		/// <summary>
		/// Initializes a new instance of the <see cref="KycNeedsChangesList"/> class.
		/// </summary>
		/// <param name="Items">The details and photos to change, in the order the review names them.</param>
		/// <param name="Message">The reviewer's message, or null when there is none.</param>
		public KycNeedsChangesList(IReadOnlyList<KycReviewIssueItem> Items, string? Message)
		{
			this.Items = Items;
			this.Message = string.IsNullOrWhiteSpace(Message) ? null : Message.Trim();
		}

		/// <summary>
		/// Gets the details and photos to change, one item per detail.
		/// </summary>
		public IReadOnlyList<KycReviewIssueItem> Items { get; }

		/// <summary>
		/// Gets the reviewer's message, or null when there is none.
		/// </summary>
		public string? Message { get; }

		/// <summary>
		/// Gets a value indicating whether the review names details or photos to change.
		/// </summary>
		public bool HasItems => this.Items.Count > 0;

		/// <summary>
		/// Gets a value indicating whether only the reviewer's message is shown, because the review names no detail.
		/// </summary>
		public bool ShowsMessageOnly => this.Items.Count == 0 && this.Message is not null;

		/// <summary>
		/// Gets a value indicating whether the review gives the user nothing to show: no detail and no message.
		/// </summary>
		public bool IsEmpty => this.Items.Count == 0 && this.Message is null;
	}
}
