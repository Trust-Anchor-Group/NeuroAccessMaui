using System.Security.Cryptography;
using Foundation;
using LocalAuthentication;

namespace NeuroAccessMaui.Platforms.iOS.Security
{
	/// <summary>
	/// Binds the app's fingerprint or face checks to the Touch ID or Face ID set up on the iPhone, through the state of its
	/// enrolment, which changes whenever a finger or face is added or removed.
	/// </summary>
	/// <remarks>
	/// The binding is a digest of the state, so it holds nothing the phone does not show any app. The state comes from
	/// <c>LAContext.EvaluatedPolicyDomainState</c> before iOS 18, and from <c>LAContext.DomainState.Biometry.StateHash</c>, which
	/// replaces it, from iOS 18. The two may differ, so a binding made before an update to iOS 18 counts as changed once, and the
	/// PIN makes a new one.
	/// </remarks>
	internal static class BiometricDomainState
	{
		private const string bindingPrefix = "ios-domain-state:1:";

		/// <summary>
		/// Gets the binding for the enrolment a context has seen. The context must have checked the biometric policy with
		/// <c>CanEvaluatePolicy</c>, or evaluated it successfully, first.
		/// </summary>
		/// <param name="Context">The context.</param>
		/// <returns>The binding, or null when the context has no state of the enrolment.</returns>
		public static string? ToBinding(LAContext Context)
		{
			NSData? State;

			if (OperatingSystem.IsIOSVersionAtLeast(18))
				State = Context.DomainState?.Biometry?.StateHash;
			else
				State = Context.EvaluatedPolicyDomainState;

			if (State is null || State.Length == 0)
				return null;

			return bindingPrefix + Convert.ToBase64String(SHA256.HashData(State.ToArray()));
		}

		/// <summary>
		/// Gets if a binding is the one for the enrolment a context has seen.
		/// </summary>
		/// <param name="Binding">The stored binding.</param>
		/// <param name="Context">The context, after it checked or evaluated the biometric policy.</param>
		/// <returns>If the enrolment is unchanged, or null when the context has no state of the enrolment.</returns>
		public static bool? Matches(string Binding, LAContext Context)
		{
			string? Current = ToBinding(Context);
			if (Current is null)
				return null;

			return string.Equals(Current, Binding, StringComparison.Ordinal);
		}
	}
}
