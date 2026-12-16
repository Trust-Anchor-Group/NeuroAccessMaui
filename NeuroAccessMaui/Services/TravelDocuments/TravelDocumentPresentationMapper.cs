using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.Services.TravelDocuments
{
	/// <summary>
	/// Maps travel-document chip read failures to the resource keys and actions the travel-document page presents.
	/// </summary>
	/// <remarks>
	/// The mapper returns resource keys rather than localized text, so it stays free of UI dependencies. Each failure code
	/// has its own headline and detail, and each recovery action decides which actions are offered and in which order.
	/// </remarks>
	public static class TravelDocumentPresentationMapper
	{
		/// <summary>
		/// Gets the resource key of the headline shown for a failure.
		/// </summary>
		/// <param name="FailureCode">The failure code.</param>
		/// <returns>The headline resource key.</returns>
		public static string GetHeadlineResourceKey(TravelDocumentFailureCode FailureCode)
		{
			return FailureCode switch
			{
				TravelDocumentFailureCode.NfcNotSupported or
				TravelDocumentFailureCode.PlatformEntitlementMissing => nameof(AppResources.KycTravelDocumentFailureNfcNotSupportedTitle),
				TravelDocumentFailureCode.NfcUnavailable => nameof(AppResources.KycTravelDocumentFailureNfcUnavailableTitle),
				TravelDocumentFailureCode.NfcSessionCancelled => nameof(AppResources.KycTravelDocumentNfcCancelledTitle),
				TravelDocumentFailureCode.NfcSessionTimedOut => nameof(AppResources.KycTravelDocumentFailureTimedOutTitle),
				TravelDocumentFailureCode.NfcMultipleTagsDetected => nameof(AppResources.KycTravelDocumentFailureMultipleTagsTitle),
				TravelDocumentFailureCode.NfcUnsupportedTag => nameof(AppResources.KycTravelDocumentFailureUnsupportedTagTitle),
				TravelDocumentFailureCode.NfcConnectionLost => nameof(AppResources.KycTravelDocumentFailureConnectionLostTitle),
				TravelDocumentFailureCode.ChipAuthenticationFailed => nameof(AppResources.KycTravelDocumentFailureAuthenticationTitle),
				TravelDocumentFailureCode.UnsupportedSecurityMethod => nameof(AppResources.KycTravelDocumentFailureUnsupportedSecurityTitle),
				TravelDocumentFailureCode.ChipReadFailed => nameof(AppResources.KycTravelDocumentFailureReadTitle),
				TravelDocumentFailureCode.ChipNotElectronicTravelDocument => nameof(AppResources.KycTravelDocumentFailureNotTravelDocumentTitle),
				TravelDocumentFailureCode.ChipCertificateInvalid or
				TravelDocumentFailureCode.ChipDataIntegrityInvalid => nameof(AppResources.KycTravelDocumentFailureVerificationTitle),
				TravelDocumentFailureCode.ChipCertificateRevoked => nameof(AppResources.KycTravelDocumentFailureRevokedTitle),
				TravelDocumentFailureCode.ChipCertificateUnavailable => nameof(AppResources.KycTravelDocumentFailureCertificateCheckTitle),
				_ => nameof(AppResources.KycTravelDocumentNfcErrorTitle)
			};
		}

		/// <summary>
		/// Gets the resource key of the detail text shown for a failure.
		/// </summary>
		/// <param name="FailureCode">The failure code.</param>
		/// <returns>The detail resource key.</returns>
		public static string GetDetailResourceKey(TravelDocumentFailureCode FailureCode)
		{
			return FailureCode switch
			{
				TravelDocumentFailureCode.NfcNotSupported or
				TravelDocumentFailureCode.PlatformEntitlementMissing => nameof(AppResources.KycTravelDocumentFailureNfcNotSupportedDescription),
				TravelDocumentFailureCode.NfcUnavailable => nameof(AppResources.KycTravelDocumentFailureNfcUnavailableDescription),
				TravelDocumentFailureCode.NfcSessionCancelled => nameof(AppResources.KycTravelDocumentNfcCancelledDescription),
				TravelDocumentFailureCode.NfcSessionTimedOut => nameof(AppResources.KycTravelDocumentFailureTimedOutDescription),
				TravelDocumentFailureCode.NfcMultipleTagsDetected => nameof(AppResources.KycTravelDocumentFailureMultipleTagsDescription),
				TravelDocumentFailureCode.NfcUnsupportedTag => nameof(AppResources.KycTravelDocumentFailureUnsupportedTagDescription),
				TravelDocumentFailureCode.NfcConnectionLost => nameof(AppResources.KycTravelDocumentFailureConnectionLostDescription),
				TravelDocumentFailureCode.ChipAuthenticationFailed => nameof(AppResources.KycTravelDocumentFailureAuthenticationDescription),
				TravelDocumentFailureCode.UnsupportedSecurityMethod => nameof(AppResources.KycTravelDocumentFailureUnsupportedSecurityDescription),
				TravelDocumentFailureCode.ChipReadFailed => nameof(AppResources.KycTravelDocumentNfcReadFailed),
				TravelDocumentFailureCode.ChipNotElectronicTravelDocument => nameof(AppResources.KycTravelDocumentFailureNotTravelDocumentDescription),
				TravelDocumentFailureCode.ChipCertificateInvalid => nameof(AppResources.KycTravelDocumentFailureCertificateInvalidDescription),
				TravelDocumentFailureCode.ChipDataIntegrityInvalid => nameof(AppResources.KycTravelDocumentFailureDataIntegrityDescription),
				TravelDocumentFailureCode.ChipCertificateRevoked => nameof(AppResources.KycTravelDocumentFailureRevokedDescription),
				TravelDocumentFailureCode.ChipCertificateUnavailable => nameof(AppResources.KycTravelDocumentFailureCertificateCheckDescription),
				_ => nameof(AppResources.KycTravelDocumentNfcFailed)
			};
		}

		/// <summary>
		/// Gets the resource key of the message shown on the iOS NFC sheet when it closes after a failure.
		/// </summary>
		/// <param name="FailureCode">The failure code.</param>
		/// <returns>The native sheet message resource key.</returns>
		public static string GetNativeAlertResourceKey(TravelDocumentFailureCode FailureCode)
		{
			return FailureCode switch
			{
				TravelDocumentFailureCode.NfcSessionCancelled => nameof(AppResources.TravelDocumentScan_IosNfcCancelled),
				TravelDocumentFailureCode.NfcConnectionLost => nameof(AppResources.TravelDocumentScan_IosNfcConnectionLost),
				TravelDocumentFailureCode.NfcSessionTimedOut => nameof(AppResources.TravelDocumentScan_IosNfcTimedOut),
				_ => nameof(AppResources.TravelDocumentScan_IosNfcFailed)
			};
		}

		/// <summary>
		/// Gets the main action offered for a recovery action.
		/// </summary>
		/// <param name="RecoveryAction">The preferred recovery action of the failure.</param>
		/// <returns>The action for the primary button.</returns>
		public static TravelDocumentRecoveryAction GetPrimaryAction(TravelDocumentRecoveryAction RecoveryAction)
		{
			return RecoveryAction switch
			{
				TravelDocumentRecoveryAction.RestartFlow => TravelDocumentRecoveryAction.RestartFlow,
				TravelDocumentRecoveryAction.UseAnotherDocument => TravelDocumentRecoveryAction.UseAnotherDocument,
				TravelDocumentRecoveryAction.CloseFlow => TravelDocumentRecoveryAction.CloseFlow,

				// Support is offered next to a retry, because a failure that needs help can still be a one-off.
				_ => TravelDocumentRecoveryAction.RetryCurrentStep
			};
		}

		/// <summary>
		/// Gets the alternative action offered next to the main action for a recovery action.
		/// </summary>
		/// <param name="RecoveryAction">The preferred recovery action of the failure.</param>
		/// <returns>The action for the secondary button, or <see cref="TravelDocumentRecoveryAction.None"/> if there is none.</returns>
		public static TravelDocumentRecoveryAction GetSecondaryAction(TravelDocumentRecoveryAction RecoveryAction)
		{
			return RecoveryAction switch
			{
				TravelDocumentRecoveryAction.RestartFlow => TravelDocumentRecoveryAction.RetryCurrentStep,
				TravelDocumentRecoveryAction.ContactSupport => TravelDocumentRecoveryAction.ContactSupport,
				TravelDocumentRecoveryAction.UseAnotherDocument or
				TravelDocumentRecoveryAction.CloseFlow => TravelDocumentRecoveryAction.None,

				// A new scan only helps when the chip refused the key from the scan, and that failure already offers it first.
				// After a timeout, a lost connection or a server error the saved scan is still good, so only a retry is offered.
				_ => TravelDocumentRecoveryAction.None
			};
		}

		/// <summary>
		/// Gets the resource key of the button label for an action.
		/// </summary>
		/// <remarks>
		/// This app has no support channel for document checks, so the support action closes the page instead.
		/// </remarks>
		/// <param name="Action">The action.</param>
		/// <returns>The button label resource key, or an empty string for <see cref="TravelDocumentRecoveryAction.None"/>.</returns>
		public static string GetActionResourceKey(TravelDocumentRecoveryAction Action)
		{
			return Action switch
			{
				TravelDocumentRecoveryAction.RetryCurrentStep => nameof(AppResources.KycTravelDocumentRetryNfcButton),
				TravelDocumentRecoveryAction.RestartFlow => nameof(AppResources.KycTravelDocumentRescanButton),
				TravelDocumentRecoveryAction.UseAnotherDocument => nameof(AppResources.KycTravelDocumentUseAnotherDocumentButton),
				TravelDocumentRecoveryAction.CloseFlow => nameof(AppResources.KycTravelDocumentManualFallbackButton),
				TravelDocumentRecoveryAction.ContactSupport => nameof(AppResources.Close),
				_ => string.Empty
			};
		}
	}
}
