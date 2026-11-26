using NeuroAccessMaui.Services.Kyc.Models;
using Waher.Security;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Reads the state of a legal identity as the chip readout rules see it (<see cref="KycChipReadoutRules"/>).
	/// </summary>
	public static class KycServerStates
	{
		/// <summary>
		/// Gets what the server holds for an identity in a state.
		/// </summary>
		/// <param name="State">The identity's state.</param>
		/// <returns>Waiting, approved, or ended for every other state.</returns>
		public static KycServerState Of(IdentityState State)
		{
			return State switch
			{
				IdentityState.Created => KycServerState.Created,
				IdentityState.Approved => KycServerState.Approved,
				_ => KycServerState.Ended
			};
		}

		/// <summary>
		/// Gets the state of the application a reference tracks, from its effective state.
		/// </summary>
		/// <param name="State">The effective state, or null when nothing is sent.</param>
		/// <returns>The state, or null when nothing is sent.</returns>
		public static KycServerState? OfApplication(IdentityState? State)
		{
			return State.HasValue ? Of(State.Value) : null;
		}
	}
}
