using System;
using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Form data captured for autosave. Identity and review data always come from the latest stored reference.
	/// </summary>
	/// <param name="Version">Version used to reject stale snapshots.</param>
	/// <param name="Fields">Captured field values, excluding derived evidence.</param>
	/// <param name="Progress">Progress through the form.</param>
	/// <param name="LastVisitedPageId">Page to resume.</param>
	/// <param name="LastVisitedMode">Form or summary mode.</param>
	/// <param name="UpdatedUtc">When this snapshot was captured.</param>
	internal sealed record KycReferenceSnapshot(
		int Version,
		KycFieldValue[] Fields,
		double Progress,
		string? LastVisitedPageId,
		string LastVisitedMode,
		DateTime UpdatedUtc);
}
