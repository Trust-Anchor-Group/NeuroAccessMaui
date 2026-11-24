namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// What the check of an address a review service pushed found, see <see cref="KycServiceUrlRules"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycServiceUrlCheck
	{
		/// <summary>
		/// The address may be opened.
		/// </summary>
		Allowed,

		/// <summary>
		/// There is no address.
		/// </summary>
		Empty,

		/// <summary>
		/// The address is too long.
		/// </summary>
		TooLong,

		/// <summary>
		/// The address is not a whole address with a scheme, or holds white space or control characters.
		/// </summary>
		Malformed,

		/// <summary>
		/// The address uses a scheme other than <c>https</c> or <c>http</c>, such as <c>javascript:</c>, <c>file:</c>,
		/// <c>intent:</c> or another app's.
		/// </summary>
		BlockedScheme,

		/// <summary>
		/// The address uses one of this app's own schemes, which would act inside the app.
		/// </summary>
		AppScheme,

		/// <summary>
		/// A web address without a host, or with a user name or password before the host.
		/// </summary>
		BadWebAddress
	}
}
