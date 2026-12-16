using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// Decides what happens with a scanned or typed code, what a scanner lists under "You can scan codes to", and whether the
	/// user's ID lets the general scanner open codes that need one.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The rules for a code, in order:
	/// </para>
	/// <list type="number">
	/// <item><description>Empty text is not used.</description></item>
	/// <item><description>A scan that accepts any text, or a code whose scheme the scan accepts, opens. The scheme is checked
	/// on the parsed link, as the scanner always has, so <c>scheme://data</c> and letter case don't matter.</description></item>
	/// <item><description>A scan for one kind of code, such as a person's ID, says in a short line that other codes can't be
	/// used here.</description></item>
	/// <item><description>In the general scanner, a code that needs an approved ID, when the user has none, gets the "needs a
	/// valid ID" sheet.</description></item>
	/// <item><description>Any other code gets the "Can't open this code" sheet, which shows the text unless it is one of the
	/// app's own codes, since those can hold keys.</description></item>
	/// </list>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it with the types it uses.
	/// </para>
	/// </remarks>
	public static class ScanDecider
	{
		/// <summary>
		/// Decides what happens with a scanned or typed code.
		/// </summary>
		/// <param name="Text">The code's text.</param>
		/// <param name="Request">What the scan accepts, and what it knows about the user's ID.</param>
		/// <returns>The decision.</returns>
		public static ScanDecision Decide(string? Text, ScanRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Request);

			string Candidate = Text?.Trim() ?? string.Empty;
			if (Candidate.Length == 0)
				return new ScanDecision(ScanOutcome.NotUsableHere, ScanCodeKind.Other);

			ScanCodeKind Kind = ScanCodeKinds.FromText(Candidate);

			if (Request.AllowedSchemes.Count == 0 || IsAllowed(Candidate, Kind, Request.AllowedSchemes))
				return new ScanDecision(ScanOutcome.Open, Kind);

			if (!Request.ExplainsCodes)
				return new ScanDecision(ScanOutcome.NotUsableHere, Kind);

			if (ScanCodeKinds.NeedsApprovedId(Kind) && Request.IdStatus != ScanIdStatus.Valid)
			{
				DateTime? ExpiredOn = Request.IdStatus == ScanIdStatus.Expired ? Request.IdExpiredOn : null;
				return new ScanDecision(ScanOutcome.NeedsId, Kind, false, Request.IdStatus, ExpiredOn);
			}

			return new ScanDecision(ScanOutcome.CantOpen, Kind, !ScanCodeKinds.IsAppCode(Kind), ScanIdStatus.Valid, null);
		}

		/// <summary>
		/// Decides what a scanner lists under "You can scan codes to".
		/// </summary>
		/// <param name="Request">What the scan accepts.</param>
		/// <returns>The kinds to list, in order. The general scanner lists everything it can open, also what needs an ID, since
		/// it explains such codes. Other scans list what they accept.</returns>
		public static IReadOnlyList<ScanCodeKind> ListedKinds(ScanRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Request);

			if (Request.ExplainsCodes)
				return ScanCodeKinds.GeneralScanKinds;

			List<ScanCodeKind> Kinds = [];

			foreach (ScanCodeKind Kind in ScanCodeKinds.ListableKinds)
			{
				foreach (string Scheme in Request.AllowedSchemes)
				{
					if (ScanCodeKinds.FromScheme(Scheme) == Kind)
					{
						Kinds.Add(Kind);
						break;
					}
				}
			}

			return Kinds;
		}

		/// <summary>
		/// Checks the validity period of an approved Basic or Personal ID for app links and scans.
		/// A pending application only affects the message when there is no usable ID.
		/// </summary>
		/// <param name="HasApprovedId">Whether the current ID is approved.</param>
		/// <param name="HasPendingApplication">Whether the user has applied for an ID that is being checked.</param>
		/// <param name="ValidTo">The last valid moment, or null or the minimum date if unknown.</param>
		/// <param name="Now">The current time.</param>
		/// <param name="ValidFrom">The first valid moment, if known.</param>
		/// <returns>The status for opening links and explaining unavailable codes.</returns>
		public static ScanIdStatus ClassifyId(bool HasApprovedId, bool HasPendingApplication, DateTime? ValidTo, DateTime Now,
			DateTime? ValidFrom = null)
		{
			DateTime UtcNow = IdCardStateMapper.ToUtc(Now);
			bool Expired = ValidTo.HasValue && ValidTo.Value != DateTime.MinValue && IdCardStateMapper.ToUtc(ValidTo.Value) < UtcNow;

			if (HasApprovedId && !Expired && (!ValidFrom.HasValue || IdCardStateMapper.ToUtc(ValidFrom.Value) <= UtcNow))
				return ScanIdStatus.Valid;

			if (HasPendingApplication)
				return ScanIdStatus.BeingChecked;

			return Expired ? ScanIdStatus.Expired : ScanIdStatus.Missing;
		}

		/// <summary>
		/// Checks whether a scan accepts a code, from the scheme of the parsed link.
		/// </summary>
		/// <param name="Candidate">The trimmed text.</param>
		/// <param name="Kind">The kind of code.</param>
		/// <param name="AllowedSchemes">The schemes the scan accepts.</param>
		/// <returns>Whether the code is a link with an accepted scheme.</returns>
		private static bool IsAllowed(string Candidate, ScanCodeKind Kind, IReadOnlyCollection<string> AllowedSchemes)
		{
			string Link = ScanCodeKinds.IsAppLink(Kind) ? RemoveSlashes(Candidate) : Candidate;
			if (!Uri.TryCreate(Link, UriKind.Absolute, out Uri? Parsed))
				return false;

			foreach (string Scheme in AllowedSchemes)
			{
				if (string.Equals(Parsed.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Rewrites an app link written as <c>scheme://data</c> to the <c>scheme:data</c> form, as
		/// <c>Constants.UriSchemes.Normalize</c> does.
		/// </summary>
		/// <param name="Link">An app link.</param>
		/// <returns>The link without the two slashes, or as it was.</returns>
		private static string RemoveSlashes(string Link)
		{
			int DataStart = Link.IndexOf(':') + 1;
			if (DataStart <= 0 || !Link.AsSpan(DataStart).StartsWith("//", StringComparison.Ordinal))
				return Link;

			return Link[..DataStart] + Link[(DataStart + 2)..];
		}
	}
}
