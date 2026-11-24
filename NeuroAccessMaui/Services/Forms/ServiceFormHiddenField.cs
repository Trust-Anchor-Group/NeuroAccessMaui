using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// A hidden field of a form a review service served, with the values it came with. The values are sent back unchanged,
	/// since they can hold short-lived tokens the service needs.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class ServiceFormHiddenField
	{
		/// <summary>
		/// Creates a hidden field.
		/// </summary>
		/// <param name="Var">The name of the field.</param>
		/// <param name="Values">The values it came with, in order.</param>
		public ServiceFormHiddenField(string Var, IReadOnlyList<string> Values)
		{
			this.Var = Var;
			this.Values = Values;
		}

		/// <summary>
		/// The name of the field.
		/// </summary>
		public string Var { get; }

		/// <summary>
		/// The values the field came with, in order.
		/// </summary>
		public IReadOnlyList<string> Values { get; }
	}
}
