using System.Globalization;

namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// Builds the culture the app runs with: the app's language for texts, dates and sorting, and the number format of the
	/// phone's region.
	/// </summary>
	/// <remarks>
	/// <para>The phone's number keyboard writes the decimal separator of the phone's region, not of the language the user
	/// picked in the app. Amounts are read strictly in the app's culture, so the culture takes its number format from the
	/// region, and typing, showing and reading amounts always agree. A Swedish app on a phone set to the United States
	/// writes 1,250.50, and an English app on a phone set to Sweden writes 1 250,50.</para>
	/// <para>Only the number format is taken from the region. The culture keeps the language's name, so texts are found as
	/// before, and its dates, calendar and sorting. Amounts sent to the server, in codes or in contracts are written
	/// without any culture, so they don't depend on this.</para>
	/// </remarks>
	public static class AppCultureBuilder
	{
		/// <summary>
		/// The markers that start the parts of a locale name that don't name a culture, such as the first day of the week.
		/// </summary>
		private static readonly string[] extensionMarkers = ["-u-", "-t-", "-x-"];

		/// <summary>
		/// Builds the culture the app runs with.
		/// </summary>
		/// <param name="Language">The culture of the app's language.</param>
		/// <param name="Region">The culture of the phone's region, or null when it isn't known. The language's own number
		/// format is used then.</param>
		/// <returns>A read-only culture with the language's name, texts, dates and sorting, and the region's number
		/// format.</returns>
		public static CultureInfo Build(CultureInfo Language, CultureInfo? Region)
		{
			CultureInfo Result = new(Language.Name, false);

			// The number format is made read-only on its own, since CultureInfo.ReadOnly leaves it writable for a neutral
			// culture such as "sv", which is what the app's languages are.
			NumberFormatInfo Format = (NumberFormatInfo)(Region ?? Result).NumberFormat.Clone();
			Result.NumberFormat = NumberFormatInfo.ReadOnly(Format);

			return CultureInfo.ReadOnly(Result);
		}

		/// <summary>
		/// Finds the culture of the phone's region, with the separators the platform uses for it.
		/// </summary>
		/// <param name="Format">The region, as the platform reports it, or null.</param>
		/// <returns>A read-only culture, or null when the region isn't known.</returns>
		public static CultureInfo? RegionCulture(RegionFormat? Format)
		{
			string? Name = CultureName(Format?.LocaleName);
			if (Name is null)
				return null;

			CultureInfo? Found = Find(Name);
			if (Found is null)
				return null;

			CultureInfo Result = (CultureInfo)Found.Clone();
			ApplySeparators(Result.NumberFormat, Format?.DecimalSeparator, Format?.GroupSeparator);

			return CultureInfo.ReadOnly(Result);
		}

		/// <summary>
		/// If two number formats write numbers the same way: the same separators, groups and minus sign.
		/// </summary>
		/// <param name="First">One number format.</param>
		/// <param name="Second">The other number format.</param>
		/// <returns>True when numbers are written the same way.</returns>
		public static bool SameNumberFormat(NumberFormatInfo First, NumberFormatInfo Second)
		{
			return First.NumberDecimalSeparator == Second.NumberDecimalSeparator &&
				First.NumberGroupSeparator == Second.NumberGroupSeparator &&
				First.NegativeSign == Second.NegativeSign &&
				First.NumberGroupSizes.SequenceEqual(Second.NumberGroupSizes);
		}

		/// <summary>
		/// Turns a platform's locale name into a culture name: hyphens instead of underscores, and without the parts that
		/// don't name a culture.
		/// </summary>
		/// <param name="LocaleName">The platform's locale name, or null.</param>
		/// <returns>The culture name, or null when there is none.</returns>
		private static string? CultureName(string? LocaleName)
		{
			if (string.IsNullOrWhiteSpace(LocaleName))
				return null;

			string Name = LocaleName.Trim().Replace('_', '-');

			int At = Name.IndexOf('@');
			if (At >= 0)
				Name = Name[..At];

			foreach (string Marker in extensionMarkers)
			{
				int Index = Name.IndexOf(Marker, StringComparison.OrdinalIgnoreCase);
				if (Index >= 0)
					Name = Name[..Index];
			}

			Name = Name.Trim('-');
			return Name.Length == 0 ? null : Name;
		}

		/// <summary>
		/// Finds a culture by name. When .NET doesn't know the language and region together, a culture of the same region is
		/// used, since the region decides how numbers are written.
		/// </summary>
		/// <param name="Name">The culture name.</param>
		/// <returns>The culture, or null when none is found.</returns>
		private static CultureInfo? Find(string Name)
		{
			try
			{
				return CultureInfo.GetCultureInfo(Name);
			}
			catch (CultureNotFoundException)
			{
				int Dash = Name.LastIndexOf('-');
				if (Dash <= 0)
					return null;

				string Suffix = Name[Dash..];

				return CultureInfo.GetCultures(CultureTypes.SpecificCultures)
					.FirstOrDefault(Culture => Culture.Name.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase));
			}
		}

		/// <summary>
		/// Uses the platform's own separators, so the culture writes numbers as the phone's keyboard does. Separators that
		/// are missing, or that would make the decimal and thousands separators the same, are left as they are.
		/// </summary>
		/// <param name="Numbers">The number format to change.</param>
		/// <param name="DecimalSeparator">The platform's decimal separator, or null.</param>
		/// <param name="GroupSeparator">The platform's thousands separator, or null.</param>
		private static void ApplySeparators(NumberFormatInfo Numbers, string? DecimalSeparator, string? GroupSeparator)
		{
			string DecimalText = string.IsNullOrEmpty(DecimalSeparator) ? Numbers.NumberDecimalSeparator : DecimalSeparator;
			string GroupText = string.IsNullOrEmpty(GroupSeparator) ? Numbers.NumberGroupSeparator : GroupSeparator;

			if (DecimalText == GroupText)
				return;

			Numbers.NumberDecimalSeparator = DecimalText;
			Numbers.CurrencyDecimalSeparator = DecimalText;
			Numbers.NumberGroupSeparator = GroupText;
			Numbers.CurrencyGroupSeparator = GroupText;
		}
	}
}
