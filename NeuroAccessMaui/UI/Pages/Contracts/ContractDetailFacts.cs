namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// What is known about a detail of a contract where its text shows it, to choose how it is marked.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or the contracts library, so unit tests can link it.
	/// </remarks>
	public readonly record struct ContractDetailFacts
	{
		/// <summary>
		/// The parameter's name in the template.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// What the detail is, such as "Price". For a value from a signer's ID, what it will be, such as "Seller's name".
		/// </summary>
		public required string Label { get; init; }

		/// <summary>
		/// How the value is kept in the contract.
		/// </summary>
		public ContractDetailProtection Protection { get; init; }

		/// <summary>
		/// The value as the contract's text shows it, or null when there is none to show: nobody has filled it in, the phone
		/// has no key for it, or its signer hasn't signed yet.
		/// </summary>
		public string? Value { get; init; }

		/// <summary>
		/// If the contract holds the value in a protected form, encrypted or as a stand-in for a value that isn't saved.
		/// </summary>
		public bool HasProtectedValue { get; init; }

		/// <summary>
		/// If the phone has the contract's key, as it does when it could read an encrypted value of the contract. An encrypted
		/// value it then can't read was left empty, rather than hidden.
		/// </summary>
		public bool HasKey { get; init; }

		/// <summary>
		/// The role whose signer's ID the value is taken from, or null when the value isn't taken from an ID.
		/// </summary>
		public string? Role { get; init; }

		/// <summary>
		/// If the contract is being created, so the person creating it still has every value they filled in.
		/// </summary>
		public bool IsCreating { get; init; }

		/// <summary>
		/// The place the value is, in degrees, when the detail is a place that has one. Null for other details, and for a
		/// place nobody has filled in.
		/// </summary>
		public (double Latitude, double Longitude)? Place { get; init; }

		/// <summary>
		/// If the value is a file from a signer's ID, such as a photo, rather than text. Its <see cref="Value"/> is then what
		/// the file is, such as "Seller's photo of face".
		/// </summary>
		public bool IsFile { get; init; }

		/// <summary>
		/// If the file is an image the app can show itself. Any other file opens in another app.
		/// </summary>
		public bool IsImageFile { get; init; }

		/// <summary>
		/// The file's short type, such as "PDF", or null when the value isn't a file.
		/// </summary>
		public string? FileType { get; init; }

		/// <summary>
		/// If there is a value to show.
		/// </summary>
		public bool HasValue => !string.IsNullOrEmpty(this.Value);

		/// <summary>
		/// If the value is a place, which can be shown on a map.
		/// </summary>
		public bool IsPlace => this.Place.HasValue;

		/// <summary>
		/// If the value is taken from a signer's ID. Such a value is filled in when that signer signs, so it has a value once
		/// the role has signed.
		/// </summary>
		public bool IsRoleReference => this.Role is not null;
	}
}
