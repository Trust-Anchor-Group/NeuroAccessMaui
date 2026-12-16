namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// What the XML of a contract refers to: the values of the contract's parameters and the people who signed in its
	/// roles. With it, <c>&lt;ParameterReference parameter="X"/&gt;</c> shows the value of X and
	/// <c>&lt;RoleReference role="R"/&gt;</c> shows who signed as R.
	/// </summary>
	/// <param name="Parameters">The values of the contract's parameters as the contract shows them, by name. Names are
	/// compared without regard to case.</param>
	/// <param name="Roles">The people who signed in each role, by the role's name. A role nobody has signed in yet has an
	/// empty list, or no entry.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlViewContext(IReadOnlyDictionary<string, string> Parameters,
		IReadOnlyDictionary<string, IReadOnlyList<XmlViewSigner>> Roles)
	{
		/// <summary>
		/// The values of the contract's parameters as the contract shows them, by name.
		/// </summary>
		public IReadOnlyDictionary<string, string> Parameters { get; } = new Dictionary<string, string>(Parameters,
			StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The people who signed in each role, by the role's name.
		/// </summary>
		public IReadOnlyDictionary<string, IReadOnlyList<XmlViewSigner>> Roles { get; } = Roles;

		/// <summary>
		/// Gets the value of a parameter.
		/// </summary>
		/// <param name="Name">The parameter's name.</param>
		/// <returns>The value as the contract shows it, or null when the contract has no such parameter.</returns>
		public string? ParameterValue(string Name)
		{
			return this.Parameters.TryGetValue(Name, out string? Value) ? Value : null;
		}

		/// <summary>
		/// Gets the people who signed in a role.
		/// </summary>
		/// <param name="Role">The role's name.</param>
		/// <returns>The people, in the order they signed, or an empty list when nobody has signed in the role yet.</returns>
		public IReadOnlyList<XmlViewSigner> Signers(string Role)
		{
			return this.Roles.TryGetValue(Role, out IReadOnlyList<XmlViewSigner>? People) ? People : [];
		}
	}
}
