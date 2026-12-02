namespace NeuroAccessMaui.UI.Pages.Contacts.Chat
{
	/// <summary>
	/// Where loading older messages of a chat continues from: the time of the oldest message loaded, and which messages with
	/// exactly that time are already loaded. A page asks for messages at or before that time and leaves out those, so
	/// messages that share a time at the edge of a page are neither lost nor shown twice. Plain .NET, so unit tests can link
	/// it.
	/// </summary>
	public sealed class ChatPageCursor
	{
		private readonly HashSet<string> idsAtOldest = new(StringComparer.Ordinal);
		private DateTime oldest = DateTime.MaxValue;

		/// <summary>
		/// The time of the oldest message loaded, or <see cref="DateTime.MaxValue"/> when none is.
		/// </summary>
		public DateTime Oldest => this.oldest;

		/// <summary>
		/// How many messages to ask the database for, to get a page of new ones: the page size, plus the messages already
		/// loaded that have the oldest time, since the query returns those again.
		/// </summary>
		/// <param name="PageSize">How many new messages a page holds.</param>
		/// <returns>The number to ask for.</returns>
		public int FetchLimit(int PageSize)
		{
			return PageSize + this.idsAtOldest.Count;
		}

		/// <summary>
		/// Starts over, from no messages loaded.
		/// </summary>
		public void Clear()
		{
			this.oldest = DateTime.MaxValue;
			this.idsAtOldest.Clear();
		}

		/// <summary>
		/// Takes the new messages of a page from what the database returned. The cursor stays where it is until the page is
		/// shown and <see cref="Advance"/> moves it past them, so a page that fails to show is loaded again.
		/// </summary>
		/// <typeparam name="T">The type of message.</typeparam>
		/// <param name="Fetched">What the database returned for messages at or before <see cref="Oldest"/>, newest
		/// first.</param>
		/// <param name="Created">Gets a message's time.</param>
		/// <param name="Id">Gets a message's unique ID.</param>
		/// <param name="PageSize">How many new messages a page holds.</param>
		/// <param name="MayHaveMore">If there may be older messages still, because the database returned all it was asked
		/// for.</param>
		/// <returns>The new messages of the page, newest first.</returns>
		public IReadOnlyList<T> TakePage<T>(IReadOnlyList<T> Fetched, Func<T, DateTime> Created, Func<T, string?> Id, int PageSize,
			out bool MayHaveMore)
		{
			MayHaveMore = Fetched.Count >= this.FetchLimit(PageSize);

			List<T> Page = new();

			foreach (T Message in Fetched)
			{
				if (Page.Count >= PageSize)
				{
					MayHaveMore = true;
					break;
				}

				string? MessageId = Id(Message);

				if (Created(Message) == this.oldest && MessageId is not null && this.idsAtOldest.Contains(MessageId))
					continue;

				Page.Add(Message);
			}

			return Page;
		}

		/// <summary>
		/// Moves the cursor past messages that have been loaded, such as the newest page when a chat opens.
		/// </summary>
		/// <typeparam name="T">The type of message.</typeparam>
		/// <param name="Loaded">The messages loaded, in any order.</param>
		/// <param name="Created">Gets a message's time.</param>
		/// <param name="Id">Gets a message's unique ID.</param>
		public void Advance<T>(IEnumerable<T> Loaded, Func<T, DateTime> Created, Func<T, string?> Id)
		{
			foreach (T Message in Loaded)
			{
				DateTime Time = Created(Message);

				if (Time < this.oldest)
				{
					this.oldest = Time;
					this.idsAtOldest.Clear();
				}

				if (Time == this.oldest && Id(Message) is string MessageId)
					this.idsAtOldest.Add(MessageId);
			}
		}
	}
}
