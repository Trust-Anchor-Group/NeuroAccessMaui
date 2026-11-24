using System.Text.Json;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// Writes and reads the names a signature request gives of the properties or attached files it wants, in the text form a
	/// stored request keeps them, so a request opened again from Needs you lists what it gets as it did when it came. Null
	/// means the request named none, so it gets the whole ID, or every file.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class PetitionHints
	{
		/// <summary>
		/// The key of a stored request's extra that holds the names of the properties it wants.
		/// </summary>
		public const string PropertiesKey = "properties";

		/// <summary>
		/// The key of a stored request's extra that holds the names of the attached files it wants.
		/// </summary>
		public const string AttachmentsKey = "attachments";

		/// <summary>
		/// Writes names as text.
		/// </summary>
		/// <param name="Names">The names, or null when the request named none.</param>
		/// <returns>The text, or null when the request named none, so nothing is stored.</returns>
		public static string? Encode(IEnumerable<string?>? Names)
		{
			if (Names is null)
				return null;

			string[] Items = [.. Names.OfType<string>()];

			return JsonSerializer.Serialize(Items);
		}

		/// <summary>
		/// Reads names written by <see cref="Encode"/>.
		/// </summary>
		/// <param name="Text">The text, or null.</param>
		/// <returns>The names, or null when there are none stored, or the text can't be read. Null lists more as shared, never
		/// less.</returns>
		public static string[]? Decode(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			try
			{
				string?[]? Items = JsonSerializer.Deserialize<string?[]>(Text);
				if (Items is null)
					return null;

				return [.. Items.OfType<string>()];
			}
			catch (JsonException)
			{
				return null;
			}
		}
	}
}
