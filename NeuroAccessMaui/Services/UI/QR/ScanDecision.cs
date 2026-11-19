namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// What happens with a scanned or typed code, as decided by <see cref="ScanDecider"/>.
	/// </summary>
	public sealed class ScanDecision
	{
		/// <summary>
		/// Creates a decision that needs nothing but its outcome and the kind of code.
		/// </summary>
		/// <param name="Outcome">What the scanner does with the code.</param>
		/// <param name="Kind">The kind of code.</param>
		public ScanDecision(ScanOutcome Outcome, ScanCodeKind Kind)
			: this(Outcome, Kind, false, ScanIdStatus.Valid, null)
		{
		}

		/// <summary>
		/// Creates a decision.
		/// </summary>
		/// <param name="Outcome">What the scanner does with the code.</param>
		/// <param name="Kind">The kind of code.</param>
		/// <param name="ShowsText">Whether a sheet may show and copy the code's text.</param>
		/// <param name="IdStatus">Why the user's ID is not enough, when the code needs a valid ID.</param>
		/// <param name="IdExpiredOn">When the user's ID ended, when it has expired.</param>
		public ScanDecision(ScanOutcome Outcome, ScanCodeKind Kind, bool ShowsText, ScanIdStatus IdStatus, DateTime? IdExpiredOn)
		{
			this.Outcome = Outcome;
			this.Kind = Kind;
			this.ShowsText = ShowsText;
			this.IdStatus = IdStatus;
			this.IdExpiredOn = IdExpiredOn;
		}

		/// <summary>
		/// What the scanner does with the code.
		/// </summary>
		public ScanOutcome Outcome { get; }

		/// <summary>
		/// The kind of code, which picks its symbol and the words that describe it.
		/// </summary>
		public ScanCodeKind Kind { get; }

		/// <summary>
		/// Whether the "Can't open this code" sheet may show and copy the code's text. It never does for the app's own codes,
		/// since they can hold keys.
		/// </summary>
		public bool ShowsText { get; }

		/// <summary>
		/// Why the user's ID is not enough, for <see cref="ScanOutcome.NeedsId"/>.
		/// </summary>
		public ScanIdStatus IdStatus { get; }

		/// <summary>
		/// When the user's ID ended, for <see cref="ScanIdStatus.Expired"/>.
		/// </summary>
		public DateTime? IdExpiredOn { get; }
	}
}
