using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Decides which retained details the user may leave out of the final identity, and reads and writes those choices.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A detail is optional when the template's content policy lists it with <c>Keep optional="true"</c>. Its <c>default</c>
	/// says whether it is kept while the user has not chosen. Every other retained detail is always kept.
	/// </para>
	/// <para>
	/// Choices are stored as reserved process values, so they are saved and restored with the field values. Plain .NET
	/// without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycKeepRules
	{
		/// <summary>
		/// The group identifier of the birth date parts, which the user keeps or leaves out as one date.
		/// </summary>
		public const string BirthDateGroupId = "BDATE";

		private const string valueKeyPrefix = "application.keep.";

		private static readonly string[] birthDateKeys = ["BDAY", "BMONTH", "BYEAR"];

		/// <summary>
		/// Determines whether a process value key holds a keep choice rather than a field value.
		/// </summary>
		/// <param name="ValueKey">The process value key.</param>
		/// <returns><c>true</c> if the key holds a keep choice; otherwise, <c>false</c>.</returns>
		public static bool IsChoiceValueKey(string? ValueKey)
		{
			return ValueKey?.StartsWith(valueKeyPrefix, StringComparison.OrdinalIgnoreCase) == true;
		}

		/// <summary>
		/// Gets the process value key that holds the choice for a property.
		/// </summary>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns>The process value key.</returns>
		public static string ValueKeyOf(string PropertyKey)
		{
			return valueKeyPrefix + PropertyKey.Trim().ToUpperInvariant();
		}

		/// <summary>
		/// Determines whether the user may leave a property out of the final identity.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> if the property is an optional retained property; otherwise, <c>false</c>.</returns>
		public static bool IsOptional(KycContentPolicy Policy, string PropertyKey)
		{
			return Policy.OptionalKeepDefaults.ContainsKey(PropertyKey);
		}

		/// <summary>
		/// Determines whether a property stays off the final identity unless the user chooses to keep it.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> if the property is optional and left out by default; otherwise, <c>false</c>.</returns>
		public static bool IsLeftOutByDefault(KycContentPolicy Policy, string PropertyKey)
		{
			return Policy.OptionalKeepDefaults.TryGetValue(PropertyKey, out bool DefaultKept) && !DefaultKept;
		}

		/// <summary>
		/// Determines whether a retained property will be kept on the final identity.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <param name="Values">The process values, which hold the user's choices.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> unless the property is optional and the user, or its default, leaves it out.</returns>
		public static bool IsKept(KycContentPolicy Policy, IDictionary<string, string?> Values, string PropertyKey)
		{
			if (!Policy.OptionalKeepDefaults.TryGetValue(PropertyKey, out bool DefaultKept))
				return true;

			if (Values.TryGetValue(ValueKeyOf(PropertyKey), out string? Stored) &&
				bool.TryParse(Stored, out bool Kept))
			{
				return Kept;
			}

			return DefaultKept;
		}

		/// <summary>
		/// Records whether optional retained properties should be kept on the final identity.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <param name="Values">The process values, which hold the user's choices.</param>
		/// <param name="PropertyKeys">The identity property keys to update. Keys that are not optional are ignored.</param>
		/// <param name="Kept">Whether the properties should be kept.</param>
		public static void SetKept(KycContentPolicy Policy, IDictionary<string, string?> Values, IEnumerable<string> PropertyKeys, bool Kept)
		{
			foreach (string PropertyKey in PropertyKeys)
			{
				if (IsOptional(Policy, PropertyKey))
					Values[ValueKeyOf(PropertyKey)] = Kept.ToString(CultureInfo.InvariantCulture);
			}
		}

		/// <summary>
		/// Gets the optional retained properties that will be left out of the final identity.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <param name="Values">The process values, which hold the user's choices.</param>
		/// <returns>The property keys to leave out.</returns>
		public static IReadOnlyList<string> ExcludedPropertyKeys(KycContentPolicy Policy, IDictionary<string, string?> Values)
		{
			return Policy.OptionalKeepDefaults.Keys
				.Where(Key => !IsKept(Policy, Values, Key))
				.ToList();
		}

		/// <summary>
		/// Gets the optional retained properties as the groups the user chooses between, in policy order.
		/// </summary>
		/// <remarks>
		/// The birth date parts are offered as one choice, since the summary shows them as one date.
		/// </remarks>
		/// <param name="Policy">The template's content policy.</param>
		/// <returns>The choice groups.</returns>
		public static IReadOnlyList<KycKeepChoiceGroup> ChoiceGroups(KycContentPolicy Policy)
		{
			List<KycKeepChoiceGroup> Groups = new List<KycKeepChoiceGroup>();
			bool BirthDateAdded = false;

			foreach (string Key in Policy.KeepPropertyKeys)
			{
				if (!IsOptional(Policy, Key))
					continue;

				if (IsBirthDatePart(Key))
				{
					if (BirthDateAdded)
						continue;

					BirthDateAdded = true;
					string[] OptionalBirthDateKeys = birthDateKeys.Where(BirthDateKey => IsOptional(Policy, BirthDateKey)).ToArray();
					Groups.Add(new KycKeepChoiceGroup(BirthDateGroupId, OptionalBirthDateKeys));
					continue;
				}

				Groups.Add(new KycKeepChoiceGroup(Key, [Key]));
			}

			return Groups;
		}

		/// <summary>
		/// Gets the summary mappings of the retained details the user cannot leave out, in policy order. The birth date
		/// parts are named once, by <see cref="BirthDateGroupId"/>.
		/// </summary>
		/// <param name="Policy">The template's content policy.</param>
		/// <returns>The mappings of the details every final identity holds.</returns>
		public static IReadOnlyList<string> AlwaysKeptMappings(KycContentPolicy Policy)
		{
			List<string> Mappings = new List<string>();

			foreach (string Key in Policy.KeepPropertyKeys)
			{
				if (IsOptional(Policy, Key))
					continue;

				string Mapping = IsBirthDatePart(Key) ? BirthDateGroupId : Key;
				if (!Mappings.Contains(Mapping, StringComparer.OrdinalIgnoreCase))
					Mappings.Add(Mapping);
			}

			return Mappings;
		}

		/// <summary>
		/// Checks if a property key is one of the birth date parts.
		/// </summary>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns>If the key is a birth date part.</returns>
		private static bool IsBirthDatePart(string PropertyKey)
		{
			return birthDateKeys.Contains(PropertyKey, StringComparer.OrdinalIgnoreCase);
		}
	}
}
