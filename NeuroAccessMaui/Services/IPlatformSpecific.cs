using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Push;

namespace NeuroAccessMaui.Services
{
	/// <summary>
	/// Interface for platform-specific functions.
	/// </summary>
	public interface IPlatformSpecific : IDisposable
	{
		/// <summary>
		/// If screen capture prohibition is supported
		/// </summary>
		bool CanProhibitScreenCapture { get; }

		/// <summary>
		/// If screen capture is prohibited or not.
		/// </summary>
		bool ProhibitScreenCapture { get; set; }

		/// <summary>
		/// Gets a value indicating whether the operating system is set to reduce or remove animations.
		/// </summary>
		/// <remarks>
		/// Never throws; returns <c>false</c> when the setting cannot be read.
		/// </remarks>
		bool IsReduceMotionEnabled { get; }

		/// <summary>
		/// Initializes the device identifier before cryptographic services are resolved.
		/// </summary>
		/// <returns>A task that completes when the identifier is ready.</returns>
		Task InitializeDeviceIdAsync();

		/// <summary>
		/// Gets the ID of the device after platform initialization.
		/// </summary>
		/// <returns>The platform's device identifier.</returns>
		/// <exception cref="InvalidOperationException">Identifier initialization has not succeeded.</exception>
		string? GetDeviceId();

		/// <summary>
		/// Closes the application
		/// </summary>
		Task CloseApplication();

		/// <summary>
		/// Shares an image in PNG format.
		/// </summary>
		/// <param name="PngFile">Binary representation (PNG format) of image.</param>
		/// <param name="Message">Message to send with image.</param>
		/// <param name="Title">Title for operation.</param>
		/// <param name="FileName">Filename of image file.</param>
		void ShareImage(byte[] PngFile, string Message, string Title, string FileName);


		/*
		/// <summary>
		/// Make a blurred screenshot
		/// TODO: Just make a screen shot. Use the portable CV library to blur it.
		/// </summary>
		Task<byte[]> CaptureScreen(int blurRadius);
		*/
		/// <summary>
		/// If the device supports authenticating the user using fingerprints.
		/// </summary>
		bool SupportsFingerprintAuthentication { get; }

		/// <summary>
		/// Gets the biometric method supported by the device.
		/// </summary>
		/// <returns>The BiometricMethod which is preferred/supported on this device</returns>
		BiometricMethod GetBiometricMethod();

		/// <summary>
		/// Authenticates the user using the fingerprint sensor.
		/// </summary>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional Subtitle.</param>
		/// <param name="Description">Description texst to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>If the user has been successfully authenticated.</returns>
		Task<bool> AuthenticateUserFingerprint(string Title, string? Subtitle, string Description, string Cancel, CancellationToken? CancellationToken);

		/// <summary>
		/// If the device can authenticate the user with a strong (class 3) biometric that is set up now. The device PIN,
		/// pattern or password does not count.
		/// </summary>
		bool SupportsStrongBiometricAuthentication { get; }

		/// <summary>
		/// If the device has biometric hardware that can do a strong (class 3) check, whether or not a fingerprint or face is
		/// enrolled now. An error or an unknown answer counts as no.
		/// </summary>
		bool HasStrongBiometricHardware { get; }

		/// <summary>
		/// Authenticates the user with a strong biometric only, with no fallback to a weaker biometric or to the device PIN,
		/// pattern or password.
		/// </summary>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional Subtitle.</param>
		/// <param name="Description">Description text to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>If the user was authenticated with a strong biometric.</returns>
		Task<bool> AuthenticateUserStrongBiometricAsync(string Title, string? Subtitle, string Description, string Cancel, CancellationToken? CancellationToken);

		/// <summary>
		/// Binds fingerprint or face checks to the strong fingerprints and faces set up on the device now, replacing an earlier
		/// binding. On Android this makes a new Keystore key that the device deletes for good when a fingerprint or face is
		/// added, or all are removed; on iOS it reads the state of Touch ID or Face ID. No prompt is shown.
		/// </summary>
		/// <returns>The binding, to store and pass to <see cref="CheckBiometricBindingAsync"/> and
		/// <see cref="AuthenticateUserBoundBiometricAsync"/>, or null when the device has no strong fingerprint or face set up,
		/// or cannot bind. It holds no secret. A binding that cannot be made throws.</returns>
		Task<string?> CreateBiometricBindingAsync();

		/// <summary>
		/// Checks, without a prompt and off the main thread, if the fingerprints and faces on the device are the ones a binding
		/// was made for.
		/// </summary>
		/// <param name="Binding">The binding the app keeps for the stored profile, from <see cref="CreateBiometricBindingAsync"/>,
		/// or null when it keeps none. On Android the Keystore key is the binding; there this only tells a key the phone removed
		/// from one that was never made.</param>
		/// <returns>What the device says, <see cref="BiometricBindingCheck.NotBound"/> when no binding was made. Never
		/// throws.</returns>
		Task<BiometricBindingCheck> CheckBiometricBindingAsync(string? Binding);

		/// <summary>
		/// Authenticates the user with a strong biometric only, bound to a binding: on Android through the binding's Keystore key,
		/// which only a strong fingerprint or face of the bound set can unlock, and on iOS by comparing the state of Touch ID or
		/// Face ID after the check with the bound one. There is no fallback to a weaker biometric or to the device PIN, pattern
		/// or password.
		/// </summary>
		/// <param name="Binding">The binding the app keeps, from <see cref="CreateBiometricBindingAsync"/>, or null when it keeps
		/// none. On Android the Keystore key is the binding, so this is not needed there.</param>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional line that says what the user confirms.</param>
		/// <param name="Description">Description text to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>The result. A check that succeeded while the binding refuses it counts as
		/// <see cref="BoundBiometricResult.EnrolmentChanged"/>. Never throws.</returns>
		Task<BoundBiometricResult> AuthenticateUserBoundBiometricAsync(string? Binding, string Title, string? Subtitle, string Description,
			string Cancel, CancellationToken? CancellationToken);

		/// <summary>
		/// Gets a Push Notification token for the device.
		/// </summary>
		/// <returns>Token information.</returns>
		Task<TokenInformation> GetPushNotificationToken();

		#region Keyboard
		/// <summary>
		/// Force hide the keyboard
		/// </summary>
		void HideKeyboard();

		/// <summary>
		/// Lets the screen turn with the phone, such as while a chart is zoomed, or keeps it upright again.
		/// </summary>
		/// <param name="CanRotate">If the screen may turn to landscape.</param>
		void SetScreenRotation(bool CanRotate);

		/// <summary>
		/// Event that is triggered when the keyboard is shown
		/// </summary>
		event EventHandler<KeyboardSizeMessage>? KeyboardShown;
		/// <summary>
		/// Event that is triggered when the keyboard is hidden
		/// </summary>
		event EventHandler<KeyboardSizeMessage>? KeyboardHidden;
		/// <summary>
		/// Event that is triggered when the keyboard size changes
		/// </summary>
		event EventHandler<KeyboardSizeMessage>? KeyboardSizeChanged;

		#endregion

		#region Notifications

		public void ShowMessageNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowIdentitiesNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowPetitionNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowContractsNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowEDalerNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowTokenNotification(string Title, string MessageBody, IDictionary<string, string> Data);
		public void ShowProvisioningNotification(string Title, string MessageBody, IDictionary<string, string> Data);



		#endregion

		/// <summary>
		/// Gets the safe area insets for the device (top, bottom, left, right).
		/// </summary>
		/// <returns>Device safe insets as a Thickness (in device-independent units).</returns>
		Thickness GetInsets();

	}
}
