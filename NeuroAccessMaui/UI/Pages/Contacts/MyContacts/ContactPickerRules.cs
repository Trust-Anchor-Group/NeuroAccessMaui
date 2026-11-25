namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// Decides what the contacts list says around its rows: the line under the title when a contact is picked, and what it
	/// says when it shows no one.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The texts are passed in, already in the app's language.
	/// </remarks>
	public static class ContactPickerRules
	{
		/// <summary>
		/// The line under the title: what the pick is for, and, when only contacts with a digital ID are listed, that they
		/// are. A purpose without a closing mark, such as a contract's name, gets a full stop before the second sentence.
		/// </summary>
		/// <param name="Purpose">What the pick is for, as the caller wrote it, or null.</param>
		/// <param name="FilterLine">The sentence that says which contacts are listed, or null when all are.</param>
		/// <returns>The line, or null when there is nothing to say.</returns>
		public static string? SubtextOf(string? Purpose, string? FilterLine)
		{
			string Start = Purpose?.Trim() ?? string.Empty;
			string End = FilterLine?.Trim() ?? string.Empty;

			if (Start.Length == 0)
				return End.Length == 0 ? null : End;

			if (End.Length == 0)
				return Start;

			return EndsSentence(Start) ? Start + " " + End : Start + ". " + End;
		}

		/// <summary>
		/// What the list says when it shows no one.
		/// </summary>
		/// <param name="ShownCount">The number of contacts shown.</param>
		/// <param name="ShowsOnlyRequests">If the list shows only requests, which say nothing when there are none.</param>
		/// <param name="IsSearching">If the user searches for someone.</param>
		/// <param name="IsFiltered">If a filter other than All is on.</param>
		/// <param name="IsPicking">If a contact is picked, rather than the user's own contacts shown.</param>
		/// <param name="OnlyDigitalIds">If only contacts with a digital ID are listed.</param>
		/// <returns>What the list says.</returns>
		public static ContactListEmptyKind EmptyKindOf(int ShownCount, bool ShowsOnlyRequests, bool IsSearching, bool IsFiltered,
			bool IsPicking, bool OnlyDigitalIds)
		{
			if (ShownCount > 0 || ShowsOnlyRequests)
				return ContactListEmptyKind.None;

			if (IsSearching || IsFiltered)
				return ContactListEmptyKind.NoMatch;

			if (!IsPicking)
				return ContactListEmptyKind.AddFirst;

			return OnlyDigitalIds ? ContactListEmptyKind.NoDigitalIds : ContactListEmptyKind.NoContacts;
		}

		/// <summary>
		/// If the list says it shows no one on one line in a card. The user's own contacts, when empty, show the larger empty
		/// state with a way to add the first contact instead.
		/// </summary>
		/// <param name="Kind">What the list says.</param>
		/// <returns>If the card shows.</returns>
		public static bool ShowsCard(ContactListEmptyKind Kind)
		{
			return Kind is ContactListEmptyKind.NoMatch or ContactListEmptyKind.NoDigitalIds or ContactListEmptyKind.NoContacts;
		}

		/// <summary>
		/// If the card points to scanning the person's code: when no contact has a digital ID, and the pick lets the user
		/// scan.
		/// </summary>
		/// <param name="Kind">What the list says.</param>
		/// <param name="CanScan">If the user can pick someone by scanning their code.</param>
		/// <returns>If the card says to scan their code instead.</returns>
		public static bool ShowsScanInstead(ContactListEmptyKind Kind, bool CanScan)
		{
			return CanScan && Kind == ContactListEmptyKind.NoDigitalIds;
		}

		/// <summary>
		/// The automation key that tells the card's states apart, or null when the card doesn't show.
		/// </summary>
		/// <param name="Kind">What the list says.</param>
		/// <returns>nomatch, nodigitalids or nocontacts, or null.</returns>
		public static string? KeyOf(ContactListEmptyKind Kind)
		{
			return Kind switch
			{
				ContactListEmptyKind.NoMatch => "nomatch",
				ContactListEmptyKind.NoDigitalIds => "nodigitalids",
				ContactListEmptyKind.NoContacts => "nocontacts",
				_ => null
			};
		}

		/// <summary>
		/// If a text ends a sentence, so another can follow after a space.
		/// </summary>
		/// <param name="Text">The text, trimmed and not empty.</param>
		/// <returns>If it ends with a full stop, a question mark, an exclamation mark or an ellipsis.</returns>
		private static bool EndsSentence(string Text)
		{
			char Last = Text[^1];
			return Last is '.' or '!' or '?' or '…';
		}
	}
}
