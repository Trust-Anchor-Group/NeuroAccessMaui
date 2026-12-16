using System.Globalization;
using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// Decides what a thing's row in My things shows on its right: for a thing with other things behind it, how many of them
	/// the phone knows, and else the thing's main value from the last time its page read it. Nothing is read to fill the list.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingRowRules
	{
		/// <summary>
		/// The largest count a badge shows in full. More show as this number and a plus.
		/// </summary>
		private const int maxBadgeCount = 99;

		/// <summary>
		/// Gets how many of the things in a list are behind a thing: those with the same address that name a node. A node has
		/// none behind it.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <param name="IsNode">If the thing is itself a node behind another thing.</param>
		/// <param name="Things">The things in the list: their addresses, and if each names a node.</param>
		/// <returns>How many things are behind it.</returns>
		public static int CountBehind(string BareJid, bool IsNode, IEnumerable<KeyValuePair<string, bool>> Things)
		{
			if (IsNode)
				return 0;

			int Count = 0;

			foreach (KeyValuePair<string, bool> Thing in Things)
			{
				if (Thing.Value && string.Equals(Thing.Key, BareJid, StringComparison.OrdinalIgnoreCase))
					Count++;
			}

			return Count;
		}

		/// <summary>
		/// Gets the text that says how many things are behind a thing, with the number as {0}, or null when there are none.
		/// </summary>
		/// <param name="Count">How many things are behind it.</param>
		/// <returns>The name of the text, or null.</returns>
		public static string? CountKey(int Count)
		{
			return Count switch
			{
				<= 0 => null,
				1 => nameof(AppResources.ThingsBehindOne),
				_ => nameof(AppResources.ThingsBehindMany)
			};
		}

		/// <summary>
		/// Gets the text of a count badge: the number, or 99+ for more, or null when there is nothing to count, so no badge shows.
		/// </summary>
		/// <param name="Count">The count.</param>
		/// <returns>The text, or null.</returns>
		public static string? BadgeText(int Count)
		{
			return Count switch
			{
				<= 0 => null,
				> maxBadgeCount => maxBadgeCount.ToString(CultureInfo.InvariantCulture) + "+",
				_ => Count.ToString(CultureInfo.InvariantCulture)
			};
		}

		/// <summary>
		/// Gets the text that says how many chat messages from a thing are unread, with the number as {0}, or null when none are.
		/// </summary>
		/// <param name="Count">How many are unread.</param>
		/// <returns>The name of the text, or null.</returns>
		public static string? UnreadKey(int Count)
		{
			return Count switch
			{
				<= 0 => null,
				1 => nameof(AppResources.ThingChatUnreadOne),
				_ => nameof(AppResources.ThingChatUnreadMany)
			};
		}

		/// <summary>
		/// Gets the text that says how many requests about a thing wait for the user, with the number as {0}, or null when none
		/// do.
		/// </summary>
		/// <param name="Count">How many wait.</param>
		/// <returns>The name of the text, or null.</returns>
		public static string? WaitingKey(int Count)
		{
			return Count switch
			{
				<= 0 => null,
				1 => nameof(AppResources.ThingRequestsWaitingOne),
				_ => nameof(AppResources.ThingRequestsWaitingMany)
			};
		}

		/// <summary>
		/// Gets if a request is about the thing of a row: the same address, ignoring case, and the same node. A request that
		/// names no node, such as a push copy, is about the row of the thing itself.
		/// </summary>
		/// <param name="RequestJid">The address of the thing the request is about, without a resource.</param>
		/// <param name="RequestNodeId">The request's node, or empty.</param>
		/// <param name="RequestSourceId">The request's source, or empty.</param>
		/// <param name="RequestPartition">The request's partition, or empty.</param>
		/// <param name="RowJid">The address of the row's thing.</param>
		/// <param name="RowNodeId">The row's node, or empty.</param>
		/// <param name="RowSourceId">The row's source, or empty.</param>
		/// <param name="RowPartition">The row's partition, or empty.</param>
		/// <returns>If the request is about the row's thing.</returns>
		public static bool IsAboutRow(string RequestJid, string? RequestNodeId, string? RequestSourceId, string? RequestPartition, string RowJid,
			string? RowNodeId, string? RowSourceId, string? RowPartition)
		{
			return string.Equals(RequestJid, RowJid, StringComparison.OrdinalIgnoreCase) &&
				string.Equals(RequestNodeId ?? string.Empty, RowNodeId ?? string.Empty, StringComparison.Ordinal) &&
				string.Equals(RequestSourceId ?? string.Empty, RowSourceId ?? string.Empty, StringComparison.Ordinal) &&
				string.Equals(RequestPartition ?? string.Empty, RowPartition ?? string.Empty, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets the value a row shows: the count of things behind it when there are any, else the last main value, or nothing.
		/// A known value is never replaced by a placeholder.
		/// </summary>
		/// <param name="CountText">The count, in words, or null.</param>
		/// <param name="LastValue">The thing's main value from the last time its page read it, or null.</param>
		/// <returns>The value to show, or null to show none.</returns>
		public static string? ValueOf(string? CountText, string? LastValue)
		{
			if (!string.IsNullOrWhiteSpace(CountText))
				return CountText;

			return string.IsNullOrWhiteSpace(LastValue) ? null : LastValue.Trim();
		}
	}
}
