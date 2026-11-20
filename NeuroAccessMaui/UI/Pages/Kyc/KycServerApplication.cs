using System;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// One of the user's own legal identities as the server lists it, with only what decides if a new application may be
	/// sent: its identifier, if it still waits for review, and when it was made.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycServerApplication
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycServerApplication"/> class.
		/// </summary>
		/// <param name="Id">The identity's identifier.</param>
		/// <param name="IsPending">If the identity is still waiting for review, which the server calls created.</param>
		/// <param name="Created">When the identity was made.</param>
		public KycServerApplication(string Id, bool IsPending, DateTime Created)
		{
			this.Id = Id;
			this.IsPending = IsPending;
			this.Created = Created;
		}

		/// <summary>
		/// Gets the identity's identifier.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// Gets a value indicating whether the identity still waits for review.
		/// </summary>
		public bool IsPending { get; }

		/// <summary>
		/// Gets when the identity was made.
		/// </summary>
		public DateTime Created { get; }
	}
}
