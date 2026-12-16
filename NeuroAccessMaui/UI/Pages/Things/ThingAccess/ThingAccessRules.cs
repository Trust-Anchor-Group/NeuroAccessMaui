namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Decides what the access request page offers and what an answer sends: the kinds of values and the names to choose
	/// from, who an answer can apply to, and when the user can allow.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingAccessRules
	{
		/// <summary>
		/// If an answer to read or control can apply to anyone. It is off because the server's rule for anyone, in iotbroker
		/// <c>Waher.Service.IoTBroker/Provisioning/Rules/All.cs</c>, returns yes from <c>Evaluate</c> without evaluating the
		/// rules under it, so a no or a part for anyone would allow everyone everything. Turn it on when the server is fixed.
		/// A request to connect is not affected: the server keeps a plain yes or no for anyone there.
		/// </summary>
		private const bool allowsAnyoneForReadAndControl = false;

		/// <summary>
		/// If the user can allow everyone who shows a token. It is off because the server does not check that the one who shows
		/// a token holds it. In iotbroker <c>Waher.Service.IoTBroker/Provisioning/ProvisioningComponent.cs</c>,
		/// <c>AddValidTokens</c> (lines 516-531) only challenges tokens found in its certificate store, which is kept in memory
		/// (line 172) and keyed by the bare token (line 431), while tokens are handed out as address and token (line 434), so
		/// a token as it is used is never challenged; the tokens then go into the rules unchecked (lines 812-820 and 861), where
		/// <c>Rules/IfUserToken.cs</c> (lines 13-19) and its siblings match them as plain strings. For a request to control,
		/// <c>TokenChallengeResponse</c> (lines 506-507) even turns a passed challenge into a no. Allowing a token would so
		/// allow anyone who repeats the token. Saying no to a token stays possible. Turn this on when the server is fixed.
		/// </summary>
		private const bool allowsAllowByToken = false;

		/// <summary>
		/// How many tokens of each kind the page lists as choices. More are counted, and not listed.
		/// </summary>
		public const int MaxTokenChoicesPerKind = 3;

		/// <summary>
		/// The kinds of values, in the order the page shows them: the ones people ask for most first.
		/// </summary>
		private static readonly ThingReadingTypes[] typeOrder =
		[
			ThingReadingTypes.Now,
			ThingReadingTypes.Status,
			ThingReadingTypes.History,
			ThingReadingTypes.Identity,
			ThingReadingTypes.Calculated,
			ThingReadingTypes.Peaks
		];

		/// <summary>
		/// Gets the kinds of values the user can choose among: those the request asks for, each on its own, in the page's
		/// order. A request that names none asks for all.
		/// </summary>
		/// <param name="Asked">The kinds of values asked for.</param>
		/// <returns>The kinds to offer.</returns>
		public static IReadOnlyList<ThingReadingTypes> TypesToOffer(ThingReadingTypes Asked)
		{
			if ((Asked & ThingReadingTypes.All) == ThingReadingTypes.None)
				Asked = ThingReadingTypes.All;

			List<ThingReadingTypes> Result = [];

			foreach (ThingReadingTypes Type in typeOrder)
			{
				if ((Asked & Type) != 0)
					Result.Add(Type);
			}

			return Result;
		}

		/// <summary>
		/// Combines the kinds of values the user chose into one mask.
		/// </summary>
		/// <param name="Selected">The kinds chosen.</param>
		/// <returns>The mask.</returns>
		public static ThingReadingTypes Combine(IEnumerable<ThingReadingTypes> Selected)
		{
			ThingReadingTypes Result = ThingReadingTypes.None;

			foreach (ThingReadingTypes Type in Selected)
				Result |= Type;

			return Result & ThingReadingTypes.All;
		}

		/// <summary>
		/// Gets the names the user can choose among: the names the request asks for, and the names the thing has, without
		/// duplicates, sorted.
		/// </summary>
		/// <param name="Asked">The names asked for, or null when all are asked for.</param>
		/// <param name="Available">The names the thing has, if known.</param>
		/// <returns>The names to offer, or none if neither is known.</returns>
		public static IReadOnlyList<string> NamesToOffer(IEnumerable<string>? Asked, IEnumerable<string>? Available)
		{
			SortedSet<string> Names = new(StringComparer.CurrentCultureIgnoreCase);

			if (Asked is not null)
			{
				foreach (string Name in Asked)
				{
					if (!string.IsNullOrWhiteSpace(Name))
						Names.Add(Name);
				}
			}

			if (Available is not null)
			{
				foreach (string Name in Available)
				{
					if (!string.IsNullOrWhiteSpace(Name))
						Names.Add(Name);
				}
			}

			return [.. Names];
		}

		/// <summary>
		/// Gets if a name is chosen when the page opens: every name asked for, and every name when all are asked for.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <param name="Asked">The names asked for, or null when all are asked for.</param>
		/// <returns>If the name is chosen at first.</returns>
		public static bool IsChosenAtFirst(string Name, IEnumerable<string>? Asked)
		{
			return Asked is null || Asked.Contains(Name, StringComparer.Ordinal);
		}

		/// <summary>
		/// Gets the names an answer sends. When the request asked for all names, none are sent, which allows all, if every name
		/// offered is chosen or no names are known. Otherwise the chosen names are sent, in the order offered, also when they are
		/// all the names asked for, so a request for some values or settings is never answered as one for all of them.
		/// </summary>
		/// <param name="Asked">The names the request asked for, or null when it asked for all.</param>
		/// <param name="Offered">The names offered.</param>
		/// <param name="Chosen">The names chosen.</param>
		/// <returns>The names to send, or null for all.</returns>
		public static string[]? NamesToSend(IEnumerable<string>? Asked, IReadOnlyList<string> Offered, IEnumerable<string> Chosen)
		{
			HashSet<string> ChosenSet = new(Chosen, StringComparer.Ordinal);
			List<string> Result = [];

			foreach (string Name in Offered)
			{
				if (ChosenSet.Contains(Name))
					Result.Add(Name);
			}

			if (Asked is null && Result.Count == Offered.Count)
				return null;

			return [.. Result];
		}

		/// <summary>
		/// Gets if the user can allow: never while the thing's names are being asked for, since the answer could then allow
		/// more than the user saw. A request to read needs at least one kind of value. A request to read or control that asked
		/// for some names needs at least one of them chosen, also when none of them could be shown, since an empty list of
		/// names means all of them to the server. A request that asked for all needs at least one chosen when names are shown.
		/// Allowing nothing would be a no in disguise.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="ChosenTypes">The kinds of values chosen.</param>
		/// <param name="IsLoadingNames">If the thing's names are being asked for.</param>
		/// <param name="AskedSome">If the request asked for some names rather than all.</param>
		/// <param name="OfferedNames">How many names are offered.</param>
		/// <param name="ChosenNames">How many names are chosen.</param>
		/// <returns>If the user can allow.</returns>
		public static bool CanAllow(ThingAccessKind Kind, ThingReadingTypes ChosenTypes, bool IsLoadingNames, bool AskedSome, int OfferedNames,
			int ChosenNames)
		{
			if (Kind == ThingAccessKind.Connect)
				return true;

			if (IsLoadingNames)
				return false;

			bool NamesChosen = AskedSome ? ChosenNames > 0 : OfferedNames == 0 || ChosenNames > 0;

			if (Kind == ThingAccessKind.Read)
				return (ChosenTypes & ThingReadingTypes.All) != ThingReadingTypes.None && NamesChosen;

			return NamesChosen;
		}

		/// <summary>
		/// Gets if an answer can apply to a choice of whom. Anyone is for requests to connect only, unless
		/// <see cref="allowsAnyoneForReadAndControl"/> is on. The token scopes are for requests to read or control only, since
		/// the server takes tokens only in those answers.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="Scope">Who the answer would apply to.</param>
		/// <returns>If the answer can apply to them.</returns>
		public static bool AllowsScope(ThingAccessKind Kind, ThingAccessScope Scope)
		{
			return Scope switch
			{
				ThingAccessScope.Anyone => Kind == ThingAccessKind.Connect || allowsAnyoneForReadAndControl,
				ThingAccessScope.User or ThingAccessScope.Service or ThingAccessScope.Device => Kind != ThingAccessKind.Connect,
				_ => true
			};
		}

		/// <summary>
		/// Gets if the user can allow, rather than only say no, for a choice of whom. Anyone follows
		/// <see cref="AllowsScope"/>. A token scope is for saying no only, unless <see cref="allowsAllowByToken"/> is on.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="Scope">Who the answer would apply to.</param>
		/// <returns>If an answer that allows can apply to them.</returns>
		public static bool CanAllowFor(ThingAccessKind Kind, ThingAccessScope Scope)
		{
			if (!AllowsScope(Kind, Scope))
				return false;

			return !IsTokenScope(Scope) || allowsAllowByToken;
		}

		/// <summary>
		/// Gets if a scope applies to everyone who shows a token: a user, service or device token.
		/// </summary>
		/// <param name="Scope">Who an answer applies to.</param>
		/// <returns>If it is a token scope.</returns>
		public static bool IsTokenScope(ThingAccessScope Scope)
		{
			return Scope is ThingAccessScope.User or ThingAccessScope.Service or ThingAccessScope.Device;
		}

		/// <summary>
		/// Gets the token choices a request offers: one for each token it carries, users first, then services, then devices,
		/// each token once and exactly as it came. A token with a space or other white space in it is left out, since the
		/// library and the server split the tokens on spaces. A request to connect carries none the server takes.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The token scopes, each with its token, in the page's order.</returns>
		public static IReadOnlyList<KeyValuePair<ThingAccessScope, string>> TokenScopesFor(ThingAccessRequest Request)
		{
			return TokenScopesFor(Request, int.MaxValue, out _);
		}

		/// <summary>
		/// Gets the token choices a request offers, as <see cref="TokenScopesFor(ThingAccessRequest)"/> does, at most a number of
		/// each kind.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="MaxPerKind">How many tokens of each kind to list.</param>
		/// <param name="Unlisted">How many tokens were left out because there were more.</param>
		/// <returns>The token scopes, each with its token, in the page's order.</returns>
		public static IReadOnlyList<KeyValuePair<ThingAccessScope, string>> TokenScopesFor(ThingAccessRequest Request, int MaxPerKind,
			out int Unlisted)
		{
			IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Listed = SplitTokenScopes(Request, MaxPerKind,
				out IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Rest);

			Unlisted = Rest.Count;
			return Listed;
		}

		/// <summary>
		/// Splits the token choices a request offers into those the page lists at first, at most a number of each kind, and the
		/// rest, which the page lists when the user asks for all. Both keep the page's order, so every token can be told no.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="MaxPerKind">How many tokens of each kind to list at first.</param>
		/// <param name="Unlisted">The token choices not listed at first.</param>
		/// <returns>The token choices listed at first.</returns>
		public static IReadOnlyList<KeyValuePair<ThingAccessScope, string>> SplitTokenScopes(ThingAccessRequest Request, int MaxPerKind,
			out IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Unlisted)
		{
			List<KeyValuePair<ThingAccessScope, string>> Result = [];
			List<KeyValuePair<ThingAccessScope, string>> Rest = [];
			Unlisted = Rest;

			if (Request.Kind == ThingAccessKind.Connect)
				return Result;

			AddTokens(Result, Rest, ThingAccessScope.User, Request.UserTokens, MaxPerKind);
			AddTokens(Result, Rest, ThingAccessScope.Service, Request.ServiceTokens, MaxPerKind);
			AddTokens(Result, Rest, ThingAccessScope.Device, Request.DeviceTokens, MaxPerKind);

			return Result;
		}

		/// <summary>
		/// Gets if a token can be offered as a choice: it has characters, and none of them is white space, so it is sent back
		/// exactly as it came.
		/// </summary>
		/// <param name="Token">The token.</param>
		/// <returns>If it can be offered.</returns>
		public static bool IsUsableToken(string? Token)
		{
			return !string.IsNullOrEmpty(Token) && !Token.Any(char.IsWhiteSpace);
		}

		/// <summary>
		/// Finds the answer given on this phone that the server applies to a request, among the answers about its rule, newest
		/// first, and if each covers the request. For a request to read or control, the server keeps the answers in order and
		/// the first that matches decides (iotbroker <c>ProvisioningComponent.cs</c> lines 859-864 and 1274-1279, and
		/// <c>Rules/NodeRule.cs</c> lines 92-102, which adds each answer last), so the oldest that covers it applies. For a
		/// request to connect, the server keeps one answer for the one who asks, one for their domain and one for anyone, and
		/// changes it in place (lines 1430-1484), and looks in that order (lines 582-599), so the newest answer for the one who asks
		/// applies, else the newest for the domain, else the newest for anyone.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="Scopes">Who each answer applies to, newest first.</param>
		/// <param name="Covers">If each answer covers the request, newest first.</param>
		/// <returns>The answer's place in the lists, or -1 if none applies.</returns>
		public static int IndexOfApplying(ThingAccessKind Kind, IReadOnlyList<ThingAccessScope> Scopes, IReadOnlyList<bool> Covers)
		{
			int c = Math.Min(Scopes.Count, Covers.Count);

			if (Kind != ThingAccessKind.Connect)
			{
				for (int i = c - 1; i >= 0; i--)
				{
					if (Covers[i])
						return i;
				}

				return -1;
			}

			foreach (ThingAccessScope Scope in new[] { ThingAccessScope.Caller, ThingAccessScope.Domain, ThingAccessScope.Anyone })
			{
				for (int i = 0; i < c; i++)
				{
					if (Covers[i] && Scopes[i] == Scope)
						return i;
				}
			}

			return -1;
		}

		/// <summary>
		/// Gets if an answer can be sent after an earlier answer to the same request was not confirmed: only the same answer
		/// again, since the server may have taken the earlier one, and a different one would then change nothing.
		/// </summary>
		/// <param name="UnconfirmedAllow">If the unconfirmed answer allowed, or null if there is none.</param>
		/// <param name="Allow">If the answer to send allows.</param>
		/// <returns>If it can be sent.</returns>
		public static bool CanSendAfterUnconfirmed(bool? UnconfirmedAllow, bool Allow)
		{
			return UnconfirmedAllow is null || UnconfirmedAllow.Value == Allow;
		}

		/// <summary>
		/// Gets if the error to an answer means it is not confirmed rather than refused: no answer came in time, which the
		/// client reports as recipient-unavailable. The server may still have taken the answer.
		/// </summary>
		/// <param name="Condition">The error's condition, or null if no answer came at all.</param>
		/// <returns>If the answer is not confirmed.</returns>
		public static bool IsUnconfirmed(string? Condition)
		{
			return Condition is null or "recipient-unavailable";
		}

		/// <summary>
		/// Gets the tokens of one kind a request carries.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Scope">The kind of token, as a token scope.</param>
		/// <returns>The tokens, or none for a scope that is not a token scope.</returns>
		public static string[] TokensOf(ThingAccessRequest Request, ThingAccessScope Scope)
		{
			return Scope switch
			{
				ThingAccessScope.User => Request.UserTokens ?? [],
				ThingAccessScope.Service => Request.ServiceTokens ?? [],
				ThingAccessScope.Device => Request.DeviceTokens ?? [],
				_ => []
			};
		}

		/// <summary>
		/// Gets if an answer given on this phone covers a request, as the server's rule for it matches: an answer for the one
		/// who asked covers their requests, one for their domain anyone at it, one for anyone everyone, and one for a token only
		/// a request that shows that token, also from the same one who asked.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Token">The token the answer named, for a token scope.</param>
		/// <param name="AnsweredRemoteJid">The address of the one whose request was answered.</param>
		/// <param name="Request">The request.</param>
		/// <returns>If the answer covers the request.</returns>
		public static bool Covers(ThingAccessScope Scope, string? Token, string AnsweredRemoteJid, ThingAccessRequest Request)
		{
			return Scope switch
			{
				ThingAccessScope.Caller => string.Equals(ThingAccessRequest.BareJidOf(AnsweredRemoteJid),
					ThingAccessRequest.BareJidOf(Request.RemoteJid), StringComparison.OrdinalIgnoreCase),
				ThingAccessScope.Anyone => true,
				ThingAccessScope.Domain => string.Equals(ThingAccessRequest.DomainOf(AnsweredRemoteJid),
					ThingAccessRequest.DomainOf(Request.RemoteJid), StringComparison.OrdinalIgnoreCase),
				ThingAccessScope.User or ThingAccessScope.Service or ThingAccessScope.Device =>
					!string.IsNullOrEmpty(Token) && TokensOf(Request, Scope).Contains(Token, StringComparer.Ordinal),
				_ => false
			};
		}

		/// <summary>
		/// Gets if a request still waits for the user's answer, from the states of its copies: its message copy decides when it
		/// has come, since the push copy is only a pointer to it; else its push copy.
		/// </summary>
		/// <param name="HasMessageCopy">If the message copy has come.</param>
		/// <param name="MessageCopyWaits">If the message copy waits.</param>
		/// <param name="PushCopyWaits">If a push copy waits.</param>
		/// <returns>If the request waits.</returns>
		public static bool IsWaiting(bool HasMessageCopy, bool MessageCopyWaits, bool PushCopyWaits)
		{
			return HasMessageCopy ? MessageCopyWaits : PushCopyWaits;
		}

		/// <summary>
		/// Gets when a push copy whose message copy has not come counts as lost: a while after the app first saw it, and a
		/// while after the app connected, since a message kept for the phone comes right after it connects. Until the app is
		/// connected, it is not lost.
		/// </summary>
		/// <param name="FirstSeenUtc">When the app first saw the push copy, in UTC.</param>
		/// <param name="ConnectedSinceUtc">When the app connected, in UTC, or null while it is not connected.</param>
		/// <param name="Wait">How long to wait.</param>
		/// <returns>When it counts as lost, in UTC, or null while the app is not connected.</returns>
		public static DateTime? LostAt(DateTime FirstSeenUtc, DateTime? ConnectedSinceUtc, TimeSpan Wait)
		{
			if (ConnectedSinceUtc is not DateTime Connected)
				return null;

			DateTime Latest = FirstSeenUtc > Connected ? FirstSeenUtc : Connected;
			return Latest + Wait;
		}

		/// <summary>
		/// Gets if a push copy that has a message copy may be deleted: only once it is older than a while, so a tap on its
		/// system notification, which stores it again just before opening it, never finds it gone.
		/// </summary>
		/// <param name="StoredUtc">When the push copy was last stored, in UTC.</param>
		/// <param name="NowUtc">Now, in UTC.</param>
		/// <param name="Grace">How long a stored push copy is kept.</param>
		/// <returns>If it may be deleted.</returns>
		public static bool MayDeletePushCopy(DateTime StoredUtc, DateTime NowUtc, TimeSpan Grace)
		{
			return NowUtc - StoredUtc >= Grace;
		}

		/// <summary>
		/// Adds the token choices of one kind, each usable token once and exactly as it came: at most a number of them to the
		/// choices listed at first, and the others to the rest.
		/// </summary>
		/// <param name="Result">The choices listed at first, so far.</param>
		/// <param name="Rest">The choices not listed at first, so far.</param>
		/// <param name="Scope">The kind of token, as a token scope.</param>
		/// <param name="Tokens">The tokens, or null.</param>
		/// <param name="Max">How many to list at first.</param>
		private static void AddTokens(List<KeyValuePair<ThingAccessScope, string>> Result, List<KeyValuePair<ThingAccessScope, string>> Rest,
			ThingAccessScope Scope, string[]? Tokens, int Max)
		{
			if (Tokens is null)
				return;

			HashSet<string> Seen = new(StringComparer.Ordinal);
			int Added = 0;

			foreach (string Token in Tokens)
			{
				if (!IsUsableToken(Token) || !Seen.Add(Token))
					continue;

				KeyValuePair<ThingAccessScope, string> Choice = new(Scope, Token);

				if (Added < Max)
				{
					Result.Add(Choice);
					Added++;
				}
				else
					Rest.Add(Choice);
			}
		}

		/// <summary>
		/// Gets who an answer can apply to: only the one who asked, anyone at their domain, and anyone when
		/// <see cref="AllowsScope"/> allows it.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="RemoteJid">The address of the one who asks.</param>
		/// <returns>The choices, in the page's order. The domain is left out when the address has none.</returns>
		public static IReadOnlyList<ThingAccessScope> ScopesFor(ThingAccessKind Kind, string RemoteJid)
		{
			string Bare = ThingAccessRequest.BareJidOf(RemoteJid);
			List<ThingAccessScope> Result = [ThingAccessScope.Caller];

			if (Bare.IndexOf('@') > 0 && ThingAccessRequest.DomainOf(Bare).Length > 0)
				Result.Add(ThingAccessScope.Domain);

			if (AllowsScope(Kind, ThingAccessScope.Anyone))
				Result.Add(ThingAccessScope.Anyone);

			return Result;
		}

		/// <summary>
		/// Gets if the server's error to an answer means the request no longer waits: the server no longer knows its key, or
		/// the user no longer owns the thing. That happens after the thing's access was reset or the thing was released, for
		/// example on another phone. Any other error, such as a rule that does not match, means the answer was wrong, and the
		/// request still waits.
		/// </summary>
		/// <param name="Condition">The error's condition, such as item-not-found, or null if the error was not from the server.</param>
		/// <returns>If the request no longer waits.</returns>
		public static bool IsNoLongerWaiting(string? Condition)
		{
			return Condition is "item-not-found" or "forbidden";
		}

		/// <summary>
		/// Gets if a pushed request comes from the account's own provisioning service, the only one whose questions are kept,
		/// as the app checks the questions that come as messages: a service address, without @ or /, that is the account's.
		/// </summary>
		/// <param name="Sender">The address the push says it came from, if it says.</param>
		/// <param name="OwnService">The account's provisioning service, if known.</param>
		/// <returns>If the push comes from the account's provisioning service.</returns>
		public static bool IsFromOwnService(string? Sender, string? OwnService)
		{
			if (string.IsNullOrWhiteSpace(Sender) || string.IsNullOrWhiteSpace(OwnService))
				return false;

			string From = Sender.Trim();
			return From.IndexOfAny(['@', '/']) < 0 && string.Equals(From, OwnService.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if the server forgot a request, or an answer, when the owner reset a thing's access or released it, as the
		/// server's rules go. A request to connect goes only with the whole thing, both ways. A request to read or control
		/// goes, when the whole thing is reset, with every node; when the whole thing is released, only with the thing itself,
		/// since its nodes are released one by one; and for a node, with that node. A push copy of a request to read or control
		/// does not say its node, so it goes with any node of the thing, but not with the whole thing's release.
		/// </summary>
		/// <param name="Clearing">What the owner did.</param>
		/// <param name="WholeThing">If the owner did it to the whole thing, rather than a node.</param>
		/// <param name="Kind">What the request asks.</param>
		/// <param name="IsAboutNode">If the request is about a node.</param>
		/// <param name="IsSameNode">If the request is about the node the owner reset or released.</param>
		/// <param name="IsPushCopy">If the request is a push copy, which does not say its node.</param>
		/// <returns>If the server forgot the request.</returns>
		public static bool IsCleared(ThingAccessClearing Clearing, bool WholeThing, ThingAccessKind Kind, bool IsAboutNode, bool IsSameNode,
			bool IsPushCopy)
		{
			if (Kind == ThingAccessKind.Connect)
				return WholeThing;

			if (WholeThing)
				return Clearing == ThingAccessClearing.Reset || (!IsAboutNode && !IsPushCopy);

			return IsPushCopy || (IsAboutNode && IsSameNode);
		}

		/// <summary>
		/// Gets how to say when a request was made: today, yesterday, this week, or earlier.
		/// </summary>
		/// <param name="Local">When it was made, in local time.</param>
		/// <param name="Today">Today, in local time.</param>
		/// <returns>How to say it.</returns>
		public static ThingAskedDay AskedDayOf(DateTime Local, DateTime Today)
		{
			DateTime Day = Local.Date;
			DateTime TodayDate = Today.Date;

			if (Day >= TodayDate)
				return ThingAskedDay.Today;

			if (Day == TodayDate.AddDays(-1))
				return ThingAskedDay.Yesterday;

			if (Day > TodayDate.AddDays(-7))
				return ThingAskedDay.ThisWeek;

			return ThingAskedDay.Earlier;
		}
	}
}
