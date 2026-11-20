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
		/// <see cref="allowsAnyoneForReadAndControl"/> is on.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <param name="Scope">Who the answer would apply to.</param>
		/// <returns>If the answer can apply to them.</returns>
		public static bool AllowsScope(ThingAccessKind Kind, ThingAccessScope Scope)
		{
			return Scope != ThingAccessScope.Anyone || Kind == ThingAccessKind.Connect || allowsAnyoneForReadAndControl;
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
