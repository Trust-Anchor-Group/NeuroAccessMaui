using NeuroAccessMaui.UI.Pages.Contacts.Chat;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>
/// Checks how a chat pages back through older messages: by time and ID, so messages that share a time at the edge of a page
/// are neither lost nor shown twice, and paging stops when the oldest message is reached.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ChatPageCursorTests
{
	private static readonly DateTime start = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

	/// <summary>Pages through all messages once each, newest page first, even when many share a time across page edges.</summary>
	[TestMethod]
	public void Test_01_TakePage_SameTimeAcrossEdges_AllOnce()
	{
		// 23 messages; ten of them share one time, and five share another, straddling the 4-message pages.
		List<Msg> All = [];
		for (int i = 0; i < 23; i++)
		{
			DateTime Time = i < 10 ? start : i < 15 ? start.AddMinutes(1) : start.AddMinutes(i);
			All.Add(new Msg("m" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture), Time));
		}

		List<string> Seen = PageAll(All, 4, out int Pages);

		CollectionAssert.AreEquivalent(All.Select(Message => Message.Id).ToList(), Seen);
		Assert.AreEqual(Seen.Count, Seen.Distinct().Count());
		Assert.IsTrue(Pages >= 6);
	}

	/// <summary>A message with the same time as the oldest one loaded isn't lost at the edge of a page.</summary>
	[TestMethod]
	public void Test_02_TakePage_OneSharedTimeAtEdge_NotLost()
	{
		List<Msg> All =
		[
			new("a", start), new("b", start), new("c", start.AddMinutes(1)), new("d", start.AddMinutes(2))
		];

		List<string> Seen = PageAll(All, 3, out _);

		CollectionAssert.AreEquivalent(new[] { "a", "b", "c", "d" }, Seen);
	}

	/// <summary>The first page after the newest ones continues from the loaded messages, skipping those already shown.</summary>
	[TestMethod]
	public void Test_03_Advance_ThenTakePage_SkipsLoaded()
	{
		ChatPageCursor Cursor = new();
		Cursor.Advance(new[] { new Msg("x", start.AddMinutes(5)), new Msg("y", start.AddMinutes(5)) }, Message => Message.Created,
			Message => Message.Id);

		List<Msg> Fetched = [new("y", start.AddMinutes(5)), new("x", start.AddMinutes(5)), new("w", start.AddMinutes(4))];

		IReadOnlyList<Msg> Page = Cursor.TakePage(Fetched, Message => Message.Created, Message => Message.Id, 10, out bool MayHaveMore);

		CollectionAssert.AreEqual(new[] { "w" }, Page.Select(Message => Message.Id).ToArray());
		Assert.IsFalse(MayHaveMore);
		Assert.AreEqual(start.AddMinutes(5), Cursor.Oldest, "The cursor moves only once the page is shown.");

		Cursor.Advance(Page, Message => Message.Created, Message => Message.Id);
		Assert.AreEqual(start.AddMinutes(4), Cursor.Oldest);
	}

	/// <summary>Asks the database for the page size plus the messages already loaded at the oldest time.</summary>
	[TestMethod]
	public void Test_04_FetchLimit_GrowsWithLoadedAtOldest()
	{
		ChatPageCursor Cursor = new();
		Assert.AreEqual(50, Cursor.FetchLimit(50));

		Cursor.Advance(new[] { new Msg("a", start), new Msg("b", start), new Msg("c", start.AddMinutes(1)) },
			Message => Message.Created, Message => Message.Id);

		Assert.AreEqual(52, Cursor.FetchLimit(50));
	}

	/// <summary>Says there may be more when the database returned a full page, and none when it returned fewer.</summary>
	[TestMethod]
	public void Test_05_TakePage_MayHaveMore()
	{
		ChatPageCursor Cursor = new();
		List<Msg> Full = Enumerable.Range(0, 5).Select(i => new Msg("f" + i, start.AddMinutes(-i))).ToList();

		Cursor.TakePage(Full, Message => Message.Created, Message => Message.Id, 5, out bool MayHaveMore);
		Assert.IsTrue(MayHaveMore);

		Cursor.TakePage(new List<Msg> { new("g", start.AddMinutes(-10)) }, Message => Message.Created, Message => Message.Id, 5,
			out MayHaveMore);
		Assert.IsFalse(MayHaveMore);
	}

	/// <summary>Clear starts over, as when a chat is reloaded.</summary>
	[TestMethod]
	public void Test_06_Clear_StartsOver()
	{
		ChatPageCursor Cursor = new();
		Cursor.Advance(new[] { new Msg("a", start) }, Message => Message.Created, Message => Message.Id);

		Cursor.Clear();

		Assert.AreEqual(DateTime.MaxValue, Cursor.Oldest);
		Assert.AreEqual(50, Cursor.FetchLimit(50));
	}

	/// <summary>A message in a test chat.</summary>
	/// <param name="Id">Its ID.</param>
	/// <param name="Created">When it was sent.</param>
	private sealed record Msg(string Id, DateTime Created);

	/// <summary>
	/// Pages back through messages as the chat does: the database returns messages at or before the cursor's time, newest
	/// first, in an order the database chooses among equal times, up to the fetch limit.
	/// </summary>
	private static List<string> PageAll(List<Msg> All, int PageSize, out int Pages)
	{
		ChatPageCursor Cursor = new();
		List<string> Seen = [];
		bool MayHaveMore = true;
		Pages = 0;

		while (MayHaveMore && Pages < 100)
		{
			List<Msg> Fetched = All
				.Where(Message => Message.Created <= Cursor.Oldest)
				.OrderByDescending(Message => Message.Created)
				.ThenBy(Message => Message.Id, StringComparer.Ordinal)
				.Take(Cursor.FetchLimit(PageSize))
				.ToList();

			IReadOnlyList<Msg> Page = Cursor.TakePage(Fetched, Message => Message.Created, Message => Message.Id, PageSize,
				out MayHaveMore);
			Cursor.Advance(Page, Message => Message.Created, Message => Message.Id);
			Seen.AddRange(Page.Select(Message => Message.Id));
			Pages++;
		}

		return Seen;
	}
}
