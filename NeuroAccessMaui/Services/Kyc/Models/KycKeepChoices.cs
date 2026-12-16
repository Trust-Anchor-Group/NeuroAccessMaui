using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Reads and writes the user's choices about which optional retained properties stay on the final identity.
	/// </summary>
	/// <remarks>
	/// Choices are stored as reserved values in <see cref="KycProcess.Values"/>, so they are saved and restored with the other
	/// process values. A property without a stored choice uses the default from the process content policy. The rules live in
	/// <see cref="KycKeepRules"/>, which this class applies to a process.
	/// </remarks>
	public static class KycKeepChoices
	{
		/// <summary>
		/// Determines whether a process value key holds a keep choice rather than a field value.
		/// </summary>
		/// <param name="ValueKey">The process value key.</param>
		/// <returns><c>true</c> if the key holds a keep choice; otherwise, <c>false</c>.</returns>
		public static bool IsChoiceValueKey(string? ValueKey)
		{
			return KycKeepRules.IsChoiceValueKey(ValueKey);
		}

		/// <summary>
		/// Determines whether the user may leave a property out of the final identity.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> if the property is an optional retained property; otherwise, <c>false</c>.</returns>
		public static bool IsOptional(KycProcess Process, string PropertyKey)
		{
			return KycKeepRules.IsOptional(Process.ApplicationPolicy.Content, PropertyKey);
		}

		/// <summary>
		/// Determines whether a property stays off the final identity unless the user chooses to keep it.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> if the property is optional and left out by default; otherwise, <c>false</c>.</returns>
		public static bool IsLeftOutByDefault(KycProcess Process, string PropertyKey)
		{
			return KycKeepRules.IsLeftOutByDefault(Process.ApplicationPolicy.Content, PropertyKey);
		}

		/// <summary>
		/// Determines whether a retained property will be kept on the final identity.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <param name="PropertyKey">The identity property key.</param>
		/// <returns><c>true</c> unless the property is optional and the user, or its default, leaves it out.</returns>
		public static bool IsKept(KycProcess Process, string PropertyKey)
		{
			return KycKeepRules.IsKept(Process.ApplicationPolicy.Content, Process.Values, PropertyKey);
		}

		/// <summary>
		/// Records whether optional retained properties should be kept on the final identity.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <param name="PropertyKeys">The identity property keys to update. Keys that are not optional are ignored.</param>
		/// <param name="Kept">Whether the properties should be kept.</param>
		public static void SetKept(KycProcess Process, IEnumerable<string> PropertyKeys, bool Kept)
		{
			KycKeepRules.SetKept(Process.ApplicationPolicy.Content, Process.Values, PropertyKeys, Kept);
		}

		/// <summary>
		/// Gets the optional retained properties that will be left out of the final identity.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <returns>The property keys to leave out.</returns>
		public static IReadOnlyList<string> GetExcludedPropertyKeys(KycProcess Process)
		{
			return KycKeepRules.ExcludedPropertyKeys(Process.ApplicationPolicy.Content, Process.Values);
		}

		/// <summary>
		/// Gets the optional retained properties as the groups the user chooses between, in policy order.
		/// </summary>
		/// <remarks>
		/// The birth date parts are offered as one choice, since the summary shows them as one date.
		/// </remarks>
		/// <param name="Process">The KYC process.</param>
		/// <returns>The choice groups.</returns>
		public static IReadOnlyList<KycKeepChoiceGroup> GetChoiceGroups(KycProcess Process)
		{
			return KycKeepRules.ChoiceGroups(Process.ApplicationPolicy.Content);
		}

		/// <summary>
		/// Gets the summary mappings of the retained details the user cannot leave out, in policy order.
		/// </summary>
		/// <param name="Process">The KYC process.</param>
		/// <returns>The mappings of the details every final identity holds.</returns>
		public static IReadOnlyList<string> GetAlwaysKeptMappings(KycProcess Process)
		{
			return KycKeepRules.AlwaysKeptMappings(Process.ApplicationPolicy.Content);
		}
	}
}
