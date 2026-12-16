using System;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Tells if a field of the form holds a detail named by a mapping, such as one a review names. The form uses it to open the
	/// detail, and the pages use it to tell if the detail has changed, so both always agree on which fields hold a detail.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The same mapping matches, without regard to case. A birth date, <c>BDATE</c>, is held by any of its three parts. Any
	/// detail of the organization's representative, a mapping that starts with <c>ORGREP</c>, is held by any of the
	/// representative's fields, which forms put together in one section.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycMappingMatcher
	{
		private const string birthDate = "BDATE";
		private const string birthDay = "BDAY";
		private const string birthMonth = "BMONTH";
		private const string birthYear = "BYEAR";
		private const string representativePrefix = "ORGREP";

		/// <summary>
		/// Gets if a field mapping holds the detail a mapping names.
		/// </summary>
		/// <param name="Mapping">The mapping that names the detail, such as <c>ADDR</c>, <c>BDATE</c> or a photo's tag.</param>
		/// <param name="FieldMapping">One of the field's mappings, such as <c>ADDR</c> or <c>BYEAR</c>.</param>
		/// <returns>If the field holds the detail.</returns>
		public static bool Matches(string? Mapping, string? FieldMapping)
		{
			if (string.IsNullOrWhiteSpace(Mapping) || string.IsNullOrWhiteSpace(FieldMapping))
				return false;

			string Key = Mapping.Trim();
			string FieldKey = FieldMapping.Trim();

			if (string.Equals(Key, FieldKey, StringComparison.OrdinalIgnoreCase))
				return true;

			if (string.Equals(Key, birthDate, StringComparison.OrdinalIgnoreCase) &&
				(string.Equals(FieldKey, birthDay, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(FieldKey, birthMonth, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(FieldKey, birthYear, StringComparison.OrdinalIgnoreCase)))
			{
				return true;
			}

			return Key.StartsWith(representativePrefix, StringComparison.OrdinalIgnoreCase) &&
				FieldKey.StartsWith(representativePrefix, StringComparison.OrdinalIgnoreCase);
		}
	}
}
