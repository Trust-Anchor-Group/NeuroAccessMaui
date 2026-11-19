using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// A set of optional retained identity properties that the user keeps or leaves out of the final identity together.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Id">The group identifier. This is the summary mapping of the group, such as <c>BDATE</c> for the birth date parts.</param>
	/// <param name="PropertyKeys">The identity property keys in the group.</param>
	public sealed record KycKeepChoiceGroup(string Id, IReadOnlyList<string> PropertyKeys);
}
