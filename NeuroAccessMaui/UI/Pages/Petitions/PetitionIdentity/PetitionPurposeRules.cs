using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionIdentity
{
	/// <summary>
	/// Decides if the reason a request for the user's ID gives is worth showing. Apps fill in a reason of their own when the
	/// person who asks gave none, such as "Scanned QR Code" when they scanned the user's code. That tells the user nothing,
	/// so the request page leaves it out, and shows only a reason someone gave.
	/// </summary>
	public static class PetitionPurposeRules
	{
		/// <summary>
		/// Gets the reason to show, trimmed.
		/// </summary>
		/// <param name="Purpose">The reason the request gave, if any.</param>
		/// <param name="FilledInTexts">The reasons apps fill in by themselves, in every language an app may send them in.</param>
		/// <returns>The reason, or null when it is empty or one of <paramref name="FilledInTexts"/>, compared without case.</returns>
		public static string? ShownPurpose(string? Purpose, IEnumerable<string?> FilledInTexts)
		{
			ArgumentNullException.ThrowIfNull(FilledInTexts);

			if (string.IsNullOrWhiteSpace(Purpose))
				return null;

			string Trimmed = Purpose.Trim();

			foreach (string? FilledIn in FilledInTexts)
			{
				if (!string.IsNullOrWhiteSpace(FilledIn) && string.Equals(Trimmed, FilledIn.Trim(), StringComparison.OrdinalIgnoreCase))
					return null;
			}

			return Trimmed;
		}
	}
}
