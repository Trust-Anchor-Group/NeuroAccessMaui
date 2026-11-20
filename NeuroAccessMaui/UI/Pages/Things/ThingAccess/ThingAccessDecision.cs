using Waher.Persistence;
using Waher.Persistence.Attributes;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// An answer the user gave on this phone to someone who asked to use one of their things. The server keeps the rules but
	/// can't list them, so the thing's page lists the answers given here.
	/// </summary>
	[CollectionName("ThingAccessDecisions")]
	[TypeName(TypeNameSerialization.FullName)]
	[Index(nameof(ThingJid), nameof(NodeId), nameof(SourceId), nameof(Partition), nameof(Decided))]
	public sealed class ThingAccessDecision
	{
		/// <summary>
		/// The object ID, which also keys the answer's row.
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// The thing's address.
		/// </summary>
		public CaseInsensitiveString ThingJid { get; set; } = CaseInsensitiveString.Empty;

		/// <summary>
		/// The node, for a thing behind another thing, or empty.
		/// </summary>
		[DefaultValueStringEmpty]
		public string NodeId { get; set; } = string.Empty;

		/// <summary>
		/// The node's source, for a thing behind another thing, or empty.
		/// </summary>
		[DefaultValueStringEmpty]
		public string SourceId { get; set; } = string.Empty;

		/// <summary>
		/// The node's partition, for a thing behind another thing, or empty.
		/// </summary>
		[DefaultValueStringEmpty]
		public string Partition { get; set; } = string.Empty;

		/// <summary>
		/// What was asked.
		/// </summary>
		public ThingAccessKind Kind { get; set; }

		/// <summary>
		/// Who the answer applies to.
		/// </summary>
		public ThingAccessScope Scope { get; set; }

		/// <summary>
		/// The address of the one who asked.
		/// </summary>
		public string RemoteJid { get; set; } = string.Empty;

		/// <summary>
		/// The name of the one who asked, as the user knew them when answering.
		/// </summary>
		public string RemoteName { get; set; } = string.Empty;

		/// <summary>
		/// If the user allowed.
		/// </summary>
		public bool Allowed { get; set; }

		/// <summary>
		/// How many values or settings were allowed, or 0 for all of them.
		/// </summary>
		public int NamesAllowed { get; set; }

		/// <summary>
		/// When the user answered, in UTC.
		/// </summary>
		public DateTime Decided { get; set; } = DateTime.MinValue;

		/// <summary>
		/// The key the server gave the question answered, or empty for answers kept before the app kept it.
		/// </summary>
		[DefaultValueStringEmpty]
		public string Key { get; set; } = string.Empty;

		/// <summary>
		/// The token the answer applies to, for an answer to anyone who shows a token, or empty.
		/// </summary>
		[DefaultValueStringEmpty]
		public string Token { get; set; } = string.Empty;

		/// <summary>
		/// The short form of the token, as the page showed it, or empty. It is never a name from the token's certificate, which
		/// the app does not check.
		/// </summary>
		[DefaultValueStringEmpty]
		public string TokenName { get; set; } = string.Empty;

		/// <summary>
		/// Keeps an answer.
		/// </summary>
		/// <param name="Request">The request answered.</param>
		/// <param name="RemoteName">The name of the one who asked.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Allowed">If the user allowed.</param>
		/// <param name="NamesAllowed">How many values or settings were allowed, or 0 for all of them.</param>
		/// <param name="Token">The token the answer applies to, for a token scope, or null.</param>
		/// <returns>A task that completes when the answer is stored.</returns>
		public static async Task AddAsync(ThingAccessRequest Request, string RemoteName, ThingAccessScope Scope, bool Allowed, int NamesAllowed,
			string? Token)
		{
			ThingAccessDecision Decision = new()
			{
				ThingJid = Request.ThingJid,
				NodeId = Request.NodeId,
				SourceId = Request.SourceId,
				Partition = Request.Partition,
				Kind = Request.Kind,
				Scope = Scope,
				RemoteJid = Request.RemoteJid,
				RemoteName = RemoteName,
				Allowed = Allowed,
				NamesAllowed = Allowed ? NamesAllowed : 0,
				Decided = DateTime.UtcNow,
				Key = Request.Key,
				Token = Token ?? string.Empty,
				TokenName = string.IsNullOrEmpty(Token) ? string.Empty : ThingAccessTexts.ShortTokenName(Token)
			};

			await Database.Insert(Decision);
		}

		/// <summary>
		/// Gets the answers given about a thing, newest first.
		/// </summary>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <returns>The answers.</returns>
		public static async Task<IReadOnlyList<ThingAccessDecision>> FindAsync(string ThingJid, string NodeId, string SourceId, string Partition)
		{
			IEnumerable<ThingAccessDecision> Found = await Database.Find<ThingAccessDecision>(ForThing(ThingJid, NodeId, SourceId, Partition));
			return [.. Found.OrderByDescending(Decision => Decision.Decided)];
		}

		/// <summary>
		/// Finds the answer given on this phone that the server applies to a request, among those about the same rule, when the
		/// answer kept its key, that cover the one who asks, their domain, anyone, or a token they show. See
		/// <see cref="ThingAccessRules.IndexOfApplying"/> for which applies: the oldest for a request to read or control, the
		/// newest for the one who asks, else their domain, else anyone, for a request to connect.
		/// </summary>
		/// <remarks>
		/// Answers given on other phones are not known here, so the server may apply one of those instead.
		/// </remarks>
		/// <param name="Request">The request.</param>
		/// <returns>The answer, or null if this phone has none that covers it.</returns>
		public static async Task<ThingAccessDecision?> FindForAsync(ThingAccessRequest Request)
		{
			List<ThingAccessDecision> Found = [];

			foreach (ThingAccessDecision Decision in await FindAsync(Request.ThingJid, Request.NodeId, Request.SourceId, Request.Partition))
			{
				if (Decision.Kind != Request.Kind)
					continue;

				if (!string.IsNullOrEmpty(Decision.Key) && !string.Equals(Decision.Key, Request.Key, StringComparison.Ordinal))
					continue;

				Found.Add(Decision);
			}

			int i = ThingAccessRules.IndexOfApplying(Request.Kind, [.. Found.Select(Decision => Decision.Scope)],
				[.. Found.Select(Decision => ThingAccessRules.Covers(Decision.Scope, Decision.Token, Decision.RemoteJid, Request))]);

			return i < 0 ? null : Found[i];
		}


		/// <summary>
		/// Forgets the answers the server forgot when the owner reset a thing's access or released it: for the whole thing,
		/// also those about its nodes when it was reset; for a node, those about the node. See
		/// <see cref="ThingAccessRules.IsCleared"/>.
		/// </summary>
		/// <param name="Clearing">What the owner did.</param>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty for the whole thing.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <returns>A task that completes when the answers are removed.</returns>
		public static async Task DeleteClearedAsync(ThingAccessClearing Clearing, string ThingJid, string NodeId, string SourceId, string Partition)
		{
			bool WholeThing = string.IsNullOrEmpty(NodeId) && string.IsNullOrEmpty(SourceId) && string.IsNullOrEmpty(Partition);
			IEnumerable<ThingAccessDecision> Found = await Database.Find<ThingAccessDecision>(
				new FilterFieldEqualTo(nameof(ThingAccessDecision.ThingJid), new CaseInsensitiveString(ThingJid)));

			foreach (ThingAccessDecision Decision in Found)
			{
				bool IsAboutNode = !string.IsNullOrEmpty(Decision.NodeId) || !string.IsNullOrEmpty(Decision.SourceId) ||
					!string.IsNullOrEmpty(Decision.Partition);
				bool SameNode = string.Equals(Decision.NodeId, NodeId ?? string.Empty, StringComparison.Ordinal) &&
					string.Equals(Decision.SourceId, SourceId ?? string.Empty, StringComparison.Ordinal) &&
					string.Equals(Decision.Partition, Partition ?? string.Empty, StringComparison.Ordinal);

				if (ThingAccessRules.IsCleared(Clearing, WholeThing, Decision.Kind, IsAboutNode, SameNode, false))
					await Database.Delete(Decision);
			}
		}

		/// <summary>
		/// The filter that finds the answers about a thing.
		/// </summary>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <returns>The filter.</returns>
		private static Filter ForThing(string ThingJid, string NodeId, string SourceId, string Partition)
		{
			return new FilterAnd(
				new FilterFieldEqualTo(nameof(ThingJid), new CaseInsensitiveString(ThingJid)),
				new FilterFieldEqualTo(nameof(NodeId), NodeId ?? string.Empty),
				new FilterFieldEqualTo(nameof(SourceId), SourceId ?? string.Empty),
				new FilterFieldEqualTo(nameof(Partition), Partition ?? string.Empty));
		}
	}
}
