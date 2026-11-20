using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Puts together the card at the top of "Check and send": the name from the standard name details, and the kind of
	/// document whose chip was read.
	/// </summary>
	/// <remarks>
	/// The card uses only the standard legal ID details, such as <c>FIRST</c>, <c>MIDDLE</c> and <c>LAST</c>, never a field of
	/// a particular form, and it is hidden when the form has no name. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class KycSummaryHeader
	{
		/// <summary>
		/// Gets the full name from its parts.
		/// </summary>
		/// <param name="First">The first names, if any.</param>
		/// <param name="Middle">The middle names, if any.</param>
		/// <param name="Last">The last names, if any.</param>
		/// <returns>The parts that are given, separated by spaces, or an empty string when none is.</returns>
		public static string NameOf(string? First, string? Middle, string? Last)
		{
			IEnumerable<string> Parts = new[] { First, Middle, Last }
				.Where(Part => !string.IsNullOrWhiteSpace(Part))
				.Select(Part => Part!.Trim());

			return string.Join(" ", Parts);
		}

		/// <summary>
		/// Gets if a scanned document is a passport, from the first letter of its machine-readable lines.
		/// </summary>
		/// <param name="Mrz">The machine-readable lines of the document.</param>
		/// <returns>If the document is a passport. A document without lines is not.</returns>
		public static bool IsPassport(string? Mrz)
		{
			string Text = Mrz?.TrimStart() ?? string.Empty;
			return Text.Length > 0 && char.ToUpperInvariant(Text[0]) == 'P';
		}

		/// <summary>
		/// Gets if a scanned document is an ID card, from the first letter of its machine-readable lines: <c>I</c>, <c>A</c> or
		/// <c>C</c>, as on ID cards with two or three lines.
		/// </summary>
		/// <param name="Mrz">The machine-readable lines of the document.</param>
		/// <returns>If the document is an ID card. A document without lines is not.</returns>
		public static bool IsIdCard(string? Mrz)
		{
			string Text = Mrz?.TrimStart() ?? string.Empty;
			return Text.Length > 0 && char.ToUpperInvariant(Text[0]) is 'I' or 'A' or 'C';
		}

		/// <summary>
		/// Joins the parts of a line of the card with commas, leaving out the parts that are empty.
		/// </summary>
		/// <param name="Parts">The parts.</param>
		/// <returns>The line, or an empty string when every part is empty.</returns>
		public static string LineOf(params string?[] Parts)
		{
			return string.Join(", ", Parts
				.Where(Part => !string.IsNullOrWhiteSpace(Part))
				.Select(Part => Part!.Trim()));
		}
	}
}
