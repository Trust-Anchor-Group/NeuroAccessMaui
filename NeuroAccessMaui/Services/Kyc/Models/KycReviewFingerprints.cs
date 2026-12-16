using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Keeps a fingerprint of each value of the form when the provider asks for changes, so the app can later tell which
	/// details the user has changed since, without keeping a second copy of the values or photos.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A fingerprint is the SHA-256 hash of the value, written as <c>fieldId=hash</c>. An empty value and a value made only of
	/// white space have the same fingerprint.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycReviewFingerprints
	{
		private const char separator = '=';

		/// <summary>
		/// Takes the fingerprints of the values of the form.
		/// </summary>
		/// <param name="Fields">The values, by field identifier.</param>
		/// <returns>One fingerprint per field, as <c>fieldId=hash</c>.</returns>
		public static string[] Take(IEnumerable<KeyValuePair<string, string?>> Fields)
		{
			List<string> Result = new List<string>();
			HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);

			foreach (KeyValuePair<string, string?> Field in Fields)
			{
				if (string.IsNullOrWhiteSpace(Field.Key) || !Seen.Add(Field.Key))
					continue;

				Result.Add(Field.Key + separator + Fingerprint(Field.Value));
			}

			return Result.ToArray();
		}

		/// <summary>
		/// Finds the fields whose value differs from the value they had when the fingerprints were taken. A field without a
		/// fingerprint had no value then.
		/// </summary>
		/// <param name="Fingerprints">The fingerprints, from <see cref="Take"/>.</param>
		/// <param name="Current">The values now, by field identifier.</param>
		/// <returns>The identifiers of the fields that changed.</returns>
		public static HashSet<string> ChangedFields(IEnumerable<string> Fingerprints, IEnumerable<KeyValuePair<string, string?>> Current)
		{
			Dictionary<string, string> Taken = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (string Entry in Fingerprints)
			{
				if (string.IsNullOrEmpty(Entry))
					continue;

				int Separator = Entry.LastIndexOf(separator);
				if (Separator <= 0)
					continue;

				Taken[Entry[..Separator]] = Entry[(Separator + 1)..];
			}

			string Empty = Fingerprint(null);
			HashSet<string> Changed = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> Present = new HashSet<string>(StringComparer.Ordinal);

			foreach (KeyValuePair<string, string?> Field in Current)
			{
				if (string.IsNullOrWhiteSpace(Field.Key) || !Present.Add(Field.Key))
					continue;

				string Then = Taken.TryGetValue(Field.Key, out string? Value) ? Value : Empty;
				if (!string.Equals(Then, Fingerprint(Field.Value), StringComparison.Ordinal))
					Changed.Add(Field.Key);
			}

			// A field that had a value then and has none now was cleared, which is a change too.
			foreach (KeyValuePair<string, string> Entry in Taken)
			{
				if (!Present.Contains(Entry.Key) && !string.Equals(Entry.Value, Empty, StringComparison.Ordinal))
					Changed.Add(Entry.Key);
			}

			return Changed;
		}

		/// <summary>
		/// Gets the fingerprint of a value.
		/// </summary>
		/// <param name="Value">The value, or null.</param>
		/// <returns>The SHA-256 hash of the value, in lower case hexadecimal.</returns>
		public static string Fingerprint(string? Value)
		{
			string Text = string.IsNullOrWhiteSpace(Value) ? string.Empty : Value;
			byte[] Hash = SHA256.HashData(Encoding.UTF8.GetBytes(Text));
			return Convert.ToHexString(Hash).ToLowerInvariant();
		}
	}
}
