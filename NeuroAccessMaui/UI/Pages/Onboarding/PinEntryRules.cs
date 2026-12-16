using System;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides when the PIN step says that the repeated PIN is different.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The message waits until the repeat is as long as the PIN, or the
	/// user has left the field, so it doesn't show after the first character typed.
	/// </remarks>
	public static class PinEntryRules
	{
		/// <summary>
		/// Gets if the repeated PIN is the same as the PIN. Both empty counts as the same.
		/// </summary>
		/// <param name="Pin">The PIN.</param>
		/// <param name="Repeat">The PIN, repeated.</param>
		/// <returns>If they match.</returns>
		public static bool Matches(string? Pin, string? Repeat)
		{
			if (string.IsNullOrEmpty(Pin))
				return string.IsNullOrEmpty(Repeat);

			return string.Equals(Pin, Repeat, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets if the step says that the repeated PIN is different.
		/// </summary>
		/// <param name="Pin">The PIN.</param>
		/// <param name="Repeat">The PIN, repeated.</param>
		/// <param name="HasLeftRepeat">If the user has left the field for the repeated PIN.</param>
		/// <returns>If the message shows: something is repeated, it differs, and it is as long as the PIN or the user left the
		/// field.</returns>
		public static bool ShowsMismatch(string? Pin, string? Repeat, bool HasLeftRepeat)
		{
			if (string.IsNullOrEmpty(Repeat) || Matches(Pin, Repeat))
				return false;

			return HasLeftRepeat || Repeat.Length >= (Pin?.Length ?? 0);
		}
	}
}
