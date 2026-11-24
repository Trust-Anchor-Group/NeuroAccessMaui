namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// One line of "They will get" on a signature request, before it is put in words. See <see cref="SharedRows"/>.
	/// </summary>
	/// <param name="Kind">What the line is about.</param>
	/// <param name="Names">For details, the names of the ID's properties the line covers, in the order their values are shown;
	/// for files, the names of the files without their extensions; for <see cref="SharedRowKind.WholeId"/>, the website's
	/// domain. Empty otherwise.</param>
	public sealed class SharedRow(SharedRowKind Kind, IReadOnlyList<string> Names)
	{
		/// <summary>
		/// What the line is about.
		/// </summary>
		public SharedRowKind Kind { get; } = Kind;

		/// <summary>
		/// The names the line covers, see the type's description.
		/// </summary>
		public IReadOnlyList<string> Names { get; } = Names;
	}
}
