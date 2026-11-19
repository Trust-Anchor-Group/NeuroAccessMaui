using System.Security.Cryptography;
using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using NeuroAccessMaui.Services.Authentication.Policy;

// The namespace avoids "Android" as a part, which would hide the platform's own Android namespace from code in it.
namespace NeuroAccessMaui.AndroidPlatform.Security
{
	/// <summary>
	/// Binds the app's fingerprint or face checks to the strong fingerprints and faces set up on the phone, with an AES key in the
	/// Android Keystore. Only a strong (class 3) fingerprint or face check, made through the biometric prompt with the key's
	/// cipher, can unlock the key, and the phone deletes the key for good when a fingerprint or face is added, or all are
	/// removed.
	/// </summary>
	/// <remarks>
	/// The key protects no data. A check proves itself by encrypting a small random value with the cipher the prompt unlocked,
	/// which the Keystore only allows right after a strong check of the fingerprints and faces the key was made for.
	/// </remarks>
	internal static class BiometricKeyBinding
	{
		private const string keyStoreName = "AndroidKeyStore";
		private const string keyAlias = "NeuroAccess.BiometricBinding";
		private const string transformation = "AES/GCM/NoPadding";
		private const int keySize = 256;
		private const int challengeSize = 16;

		/// <summary>
		/// The binding the app stores. The key is the binding; this only says that one was made, and how.
		/// </summary>
		public const string Binding = "android-keystore:1";

		/// <summary>
		/// Makes a new key, replacing the one before. The phone must have a strong fingerprint or face set up.
		/// </summary>
		/// <remarks>
		/// A key that cannot be made throws, for example when no strong fingerprint or face is set up.
		/// </remarks>
		public static void Create()
		{
			KeyStore Store = LoadKeyStore();
			if (Store.ContainsAlias(keyAlias))
				Store.DeleteEntry(keyAlias);

			KeyGenParameterSpec.Builder Builder = new(keyAlias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt);
			Builder.SetBlockModes(KeyProperties.BlockModeGcm);
			Builder.SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone);
			Builder.SetKeySize(keySize);
			Builder.SetUserAuthenticationRequired(true);
			Builder.SetInvalidatedByBiometricEnrollment(true);

			// From Android 11 the key says outright that only a strong fingerprint or face unlocks it, for every use. Before, a key
			// that needs the user for every use can only be unlocked by a biometric prompt anyway.
			if (OperatingSystem.IsAndroidVersionAtLeast(30))
				Builder.SetUserAuthenticationParameters(0, (int)KeyPropertiesAuthType.BiometricStrong);

			KeyGenParameterSpec Spec = Builder.Build() ?? throw new InvalidOperationException("The key's description could not be made.");
			KeyGenerator Generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, keyStoreName)
				?? throw new InvalidOperationException("The Android Keystore cannot make keys.");

			Generator.Init(Spec);
			Generator.GenerateKey();
		}

		/// <summary>
		/// Checks the key without a prompt. It takes a moment, so it is not called on the main thread.
		/// </summary>
		/// <returns><see cref="BiometricBindingCheck.NotBound"/> when no key was ever made, <see cref="BiometricBindingCheck.Valid"/>
		/// while the key exists and can be used, and <see cref="BiometricBindingCheck.Changed"/> when the phone has made it
		/// unusable for good. Other errors throw.</returns>
		public static BiometricBindingCheck Check()
		{
			if (!LoadKeyStore().ContainsAlias(keyAlias))
				return BiometricBindingCheck.NotBound;

			try
			{
				return CreateCipher() is null ? BiometricBindingCheck.Changed : BiometricBindingCheck.Valid;
			}
			catch (KeyPermanentlyInvalidatedException)
			{
				return BiometricBindingCheck.Changed;
			}
		}

		/// <summary>
		/// Makes a cipher for the key, for the biometric prompt to unlock.
		/// </summary>
		/// <returns>The cipher, or null when the key is gone. A key the phone has made unusable for good throws
		/// <see cref="KeyPermanentlyInvalidatedException"/>.</returns>
		public static Cipher? CreateCipher()
		{
			KeyStore Store = LoadKeyStore();
			IKey? Key = Store.GetKey(keyAlias, null);
			if (Key is null)
				return null;

			Cipher Encryptor = Cipher.GetInstance(transformation)
				?? throw new InvalidOperationException("The cipher for the key could not be made.");
			Encryptor.Init(Javax.Crypto.CipherMode.EncryptMode, Key);

			return Encryptor;
		}

		/// <summary>
		/// Gets what a cipher returned by a biometric prompt that succeeded proves: the Keystore lets it encrypt only right after
		/// a strong check of the fingerprints and faces the key was made for. A cipher the key refuses after a check that
		/// succeeded means the check was not one of those, for example a strong face added on a phone that did not make the key
		/// unusable, so it counts as changed fingerprints or faces, and the PIN makes a new key.
		/// </summary>
		/// <param name="Unlocked">The cipher from the prompt's result.</param>
		/// <returns><see cref="BoundBiometricResult.Verified"/> or <see cref="BoundBiometricResult.EnrolmentChanged"/>. Never
		/// throws.</returns>
		public static BoundBiometricResult Prove(Cipher Unlocked)
		{
			try
			{
				byte[]? Encrypted = Unlocked.DoFinal(RandomNumberGenerator.GetBytes(challengeSize));

				return Encrypted is not null && Encrypted.Length > challengeSize
					? BoundBiometricResult.Verified
					: BoundBiometricResult.EnrolmentChanged;
			}
			catch (Exception)
			{
				return BoundBiometricResult.EnrolmentChanged;
			}
		}

		/// <summary>
		/// Opens the Android Keystore.
		/// </summary>
		/// <returns>The Keystore. One that cannot be opened throws.</returns>
		private static KeyStore LoadKeyStore()
		{
			KeyStore Store = KeyStore.GetInstance(keyStoreName) ?? throw new InvalidOperationException("The Android Keystore is not available.");
			Store.Load(null);

			return Store;
		}
	}
}
