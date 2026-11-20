using System;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Prepares texts for the sign-up steps: a localized line split around the part that is shown in bold, and a phone number
	/// written with its country's dialling code apart.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class SignUpText
	{
		/// <summary>
		/// The place in a localized line where a value goes.
		/// </summary>
		public const string Placeholder = "{0}";

		/// <summary>
		/// Splits a localized line around its placeholder, so the value can be shown in bold between the two parts.
		/// </summary>
		/// <param name="Template">The localized line, such as "We sent a code to {0}.".</param>
		/// <returns>The text before the placeholder, and the text after it. Without a placeholder, the whole line comes first.</returns>
		public static (string Before, string After) SplitAroundPlaceholder(string? Template)
		{
			if (string.IsNullOrEmpty(Template))
				return (string.Empty, string.Empty);

			int Index = Template.IndexOf(Placeholder, StringComparison.Ordinal);
			if (Index < 0)
				return (Template, string.Empty);

			return (Template[..Index], Template[(Index + Placeholder.Length)..]);
		}

		/// <summary>
		/// Writes a phone number in international form with a space after the country's dialling code, such as
		/// <c>+46 701234567</c>. The rest is kept as it is: the app has no numbering plans to group it further.
		/// </summary>
		/// <param name="FullNumber">The number, with a plus and the dialling code.</param>
		/// <param name="DialCode">The country's dialling code, without the plus.</param>
		/// <returns>The number to show.</returns>
		public static string GroupPhoneNumber(string? FullNumber, string? DialCode)
		{
			if (string.IsNullOrEmpty(FullNumber))
				return string.Empty;

			string Prefix = "+" + (DialCode ?? string.Empty);
			if (string.IsNullOrEmpty(DialCode) || FullNumber.Length <= Prefix.Length ||
				!FullNumber.StartsWith(Prefix, StringComparison.Ordinal))
			{
				return FullNumber;
			}

			return Prefix + " " + FullNumber[Prefix.Length..];
		}
	}
}
