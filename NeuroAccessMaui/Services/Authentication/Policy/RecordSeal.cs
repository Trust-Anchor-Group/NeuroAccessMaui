using System;
using System.Security.Cryptography;
using System.Text;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Seals a stored text value with an HMAC, so a value that was changed outside the app, or damaged, is recognized. The key
	/// is kept apart from the value, see <see cref="IPinLockoutSeal"/>.
	/// </summary>
	public static class RecordSeal
	{
		private const char separator = '|';

		/// <summary>
		/// The size of a key, in bytes.
		/// </summary>
		public const int KeySize = 32;

		/// <summary>
		/// Seals a value.
		/// </summary>
		/// <param name="Text">The value.</param>
		/// <param name="Key">The key.</param>
		/// <returns>The value with its seal, for storing.</returns>
		public static string Seal(string Text, byte[] Key)
		{
			return Text + separator + Convert.ToBase64String(ComputeMac(Text, Key));
		}

		/// <summary>
		/// Opens a sealed value, if its seal matches.
		/// </summary>
		/// <param name="Sealed">The value with its seal, as stored, or null.</param>
		/// <param name="Key">The key.</param>
		/// <returns>The value, or null if there is none, or the seal does not match.</returns>
		public static string? Open(string? Sealed, byte[] Key)
		{
			if (string.IsNullOrEmpty(Sealed))
				return null;

			int Split = Sealed.LastIndexOf(separator);
			if (Split < 0)
				return null;

			string Text = Sealed[..Split];
			byte[] Given;

			try
			{
				Given = Convert.FromBase64String(Sealed[(Split + 1)..]);
			}
			catch (FormatException)
			{
				return null;
			}

			return CryptographicOperations.FixedTimeEquals(Given, ComputeMac(Text, Key)) ? Text : null;
		}

		/// <summary>
		/// Makes a new random key.
		/// </summary>
		/// <returns>The key.</returns>
		public static byte[] CreateKey()
		{
			return RandomNumberGenerator.GetBytes(KeySize);
		}

		/// <summary>
		/// Computes the seal of a value.
		/// </summary>
		/// <param name="Text">The value.</param>
		/// <param name="Key">The key.</param>
		/// <returns>The HMAC-SHA256 of the value.</returns>
		private static byte[] ComputeMac(string Text, byte[] Key)
		{
			return HMACSHA256.HashData(Key, Encoding.UTF8.GetBytes(Text));
		}
	}
}
