namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What decides if the application that waits for review can be replaced in place, see
	/// <see cref="KycReplaceRules.Check"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycReplaceFacts
	{
		/// <summary>
		/// Gets a value indicating whether the application may be withdrawn now, from the one guard for withdrawing.
		/// </summary>
		public bool MayWithdraw { get; init; }

		/// <summary>
		/// Gets a value indicating whether the form holds a value for a detail or photo that waits for a person to check it.
		/// </summary>
		public bool HasDetailsToLeaveOut { get; init; }

		/// <summary>
		/// Gets a value indicating whether the provider's form applies for a preview first.
		/// </summary>
		public bool IsPreview { get; init; }

		/// <summary>
		/// Gets a value indicating whether the provider's form uses the document's chip.
		/// </summary>
		public bool ChipEnabled { get; init; }

		/// <summary>
		/// Gets a value indicating whether the provider's form requires the document's chip to be read.
		/// </summary>
		public bool ChipRequired { get; init; }

		/// <summary>
		/// Gets a value indicating whether the phone can read a document's chip.
		/// </summary>
		public bool PhoneReadsChips { get; init; }

		/// <summary>
		/// Gets a value indicating whether the application that waits for review carries a chip check.
		/// </summary>
		public bool HasChipCheck { get; init; }

		/// <summary>
		/// Gets a value indicating whether the document's machine-readable lines were scanned.
		/// </summary>
		public bool HasScannedDocument { get; init; }
	}
}
