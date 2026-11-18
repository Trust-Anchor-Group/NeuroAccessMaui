using System.Text;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Picks an avatar's tint from a stable key, such as a contact's address, so a person keeps the same colour on every
	/// page and every time the app starts.
	/// </summary>
	public static class AvatarPalette
	{
		private const uint fnvOffsetBasis = 2166136261;
		private const uint fnvPrime = 16777619;

		private static readonly Tint[] tints = [Tint.Teal, Tint.Blue, Tint.Orange, Tint.Purple, Tint.Grey];

		/// <summary>
		/// The tints avatars are given, in the order <see cref="IndexFor"/> numbers them. Red is left out, since it means
		/// danger.
		/// </summary>
		public static IReadOnlyList<Tint> Tints => tints;

		/// <summary>
		/// The tint for a key.
		/// </summary>
		/// <param name="Key">A stable key, such as an address or an identity. Case is ignored.</param>
		/// <returns>The tint. A missing key gives the first tint.</returns>
		public static Tint TintFor(string? Key)
		{
			return tints[IndexFor(Key)];
		}

		/// <summary>
		/// The position in <see cref="Tints"/> of the tint for a key.
		/// </summary>
		/// <param name="Key">A stable key, such as an address or an identity. Case is ignored.</param>
		/// <returns>A number from zero to one less than the number of tints.</returns>
		/// <remarks>
		/// The key is hashed with 32-bit FNV-1a over its lower-case UTF-8 bytes. <see cref="string.GetHashCode()"/> is not
		/// used, because .NET gives it a new seed every time the app starts.
		/// </remarks>
		public static int IndexFor(string? Key)
		{
			if (string.IsNullOrEmpty(Key))
				return 0;

			uint Hash = fnvOffsetBasis;

			foreach (byte b in Encoding.UTF8.GetBytes(Key.ToLowerInvariant()))
			{
				Hash ^= b;
				Hash *= fnvPrime;
			}

			return (int)(Hash % (uint)tints.Length);
		}
	}
}
