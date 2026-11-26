namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// What sending does with the chip readout of an application for a Personal ID, as
	/// <see cref="KycChipReadoutRules.OnSend"/> decides.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycReadoutOnSend
	{
		/// <summary>
		/// There is no chip readout, so the application is sent without one.
		/// </summary>
		SendWithout,

		/// <summary>
		/// The readout was read for the reservation the application completes, so it is sent with it.
		/// </summary>
		Attach,

		/// <summary>
		/// The readout would go to an identity it was not read for, which the server can't replay. Nothing is sent, and the
		/// chip is read again.
		/// </summary>
		ReadChipAgain
	}
}
