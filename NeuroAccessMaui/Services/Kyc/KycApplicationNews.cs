using System.Globalization;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Writes the one line of news on the application card on Home: what last happened to a sent application for a
	/// Personal ID, from the app's own record of it. Nothing is made up: a fact that is not known is left out, and when
	/// nothing specific is known, the line says what the ID card says for the state.
	/// </summary>
	/// <remarks>
	/// <para>
	/// While the application is checked, the line says when it was sent and who checks it. In review, it names the review
	/// service that works on it, or else who of the people the user asked confirmed and who is still waited for, or else
	/// the details that are still open, at most <see cref="MaxNamedDetails"/> by name and the rest as a number. When it
	/// needs changes, it gives the reviewer's reason as the status page shows it. Names are joined with commas and a
	/// localized "and", never with a dot.
	/// </para>
	/// <para>
	/// Texts are put together through a localizer the caller passes, which gets a text by its name and puts the values in.
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycApplicationNews
	{
		/// <summary>
		/// The most open details named in the line. The rest are counted, as in "address, photo and 3 more".
		/// </summary>
		public const int MaxNamedDetails = 2;

		private const string sentKey = "HomeApplicationSent";
		private const string checkedByKey = "HomeApplicationCheckedBy";
		private const string checkingFallbackKey = "KycCheckingBody";
		private const string confirmedOneKey = "HomeApplicationConfirmedOne";
		private const string confirmedManyKey = "HomeApplicationConfirmedMany";
		private const string waitingForKey = "HomeApplicationWaitingFor";
		private const string openOneKey = "HomeApplicationOpenOne";
		private const string openManyKey = "HomeApplicationOpenMany";
		private const string openOneNoProviderKey = "HomeApplicationOpenOneNoProvider";
		private const string openManyNoProviderKey = "HomeApplicationOpenManyNoProvider";
		private const string speedUpOneKey = "HomeApplicationSpeedUpOne";
		private const string speedUpManyKey = "HomeApplicationSpeedUpMany";
		private const string moreKey = "HomeApplicationMore";
		private const string andKey = "HomeApplicationAnd";
		private const string waitingNoneKey = "IdCardWaitingConfirmationBody";
		private const string waitingOneKey = "IdCardWaitingBodyOne";
		private const string waitingManyKey = "IdCardWaitingBodyMany";
		private const string reasonKey = "IdCardNeedsChangesReason";
		private const string needsChangesKey = "IdCardNeedsChangesBody";
		private const string finishingKey = "IdCardFinishingBody";

		/// <summary>
		/// Writes the line of news for an application.
		/// </summary>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line, or null when no application is running.</returns>
		public static string? Build(KycApplicationNewsFacts Facts, Func<string, object[], string> Localize)
		{
			ArgumentNullException.ThrowIfNull(Facts);
			ArgumentNullException.ThrowIfNull(Localize);

			return Facts.Phase switch
			{
				KycApplicationPhase.Checking => CheckingLine(Facts, Localize),
				KycApplicationPhase.InReview => InReviewLine(Facts, Localize),
				KycApplicationPhase.NeedsChanges => NeedsChangesLine(Facts, Localize),
				KycApplicationPhase.Finishing => Text(Localize, finishingKey),
				_ => null
			};
		}

		/// <summary>
		/// Gets if the user has something to do for the application now, so its button is the main one: changes to make,
		/// or open details the user can have confirmed sooner while nobody the user asked works on them.
		/// </summary>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <returns>If the application asks the user to act.</returns>
		public static bool AsksUser(KycApplicationNewsFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			switch (Facts.Phase)
			{
				case KycApplicationPhase.NeedsChanges:
					return true;

				case KycApplicationPhase.InReview:
					return Clean(Facts.ServiceName) is null &&
						NamesOf(Facts.ConfirmedPeople).Count == 0 &&
						NamesOf(Facts.PendingPeople).Count == 0 &&
						NamesOf(Facts.OpenDetails).Count > 0 &&
						Facts.CanSpeedUp;

				default:
					return false;
			}
		}

		/// <summary>
		/// Gets the people the user asked to confirm an application who confirmed it, and those who have not answered yet,
		/// each by name and in the order they were asked. The latest request to a person decides. People who said no, and
		/// review services, are left out.
		/// </summary>
		/// <param name="Requests">The requests kept on the phone.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="UnnamedName">The name to use for a person whose name is not known, such as "Someone you asked".</param>
		/// <returns>The names of those who confirmed, and of those who are waited for.</returns>
		public static (IReadOnlyList<string> Confirmed, IReadOnlyList<string> Pending) PeopleOf(IReadOnlyList<KycReviewRequest> Requests,
			string? ApplicationId, string UnnamedName)
		{
			ArgumentNullException.ThrowIfNull(Requests);

			HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);
			List<KycReviewRequest> Latest = [];

			// The requests come newest first, so the first one to each person is the one that decides.
			foreach (KycReviewRequest Request in KycReviewRequests.Listed(Requests, ApplicationId))
			{
				if (Request.Kind != KycReviewRequestKind.Person)
					continue;

				string Key = string.IsNullOrWhiteSpace(Request.ReviewerId) ? "petition:" + Request.PetitionId : Request.ReviewerId.Trim();
				if (Seen.Add(Key))
					Latest.Add(Request);
			}

			List<string> Confirmed = [];
			List<string> Pending = [];

			foreach (KycReviewRequest Request in Latest.OrderBy(Request => Request.AskedUtc))
			{
				string Name = string.IsNullOrWhiteSpace(Request.Name) ? UnnamedName : Request.Name.Trim();

				switch (Request.State)
				{
					case KycReviewRequestState.Confirmed:
					case KycReviewRequestState.Accepted:
						Confirmed.Add(Name);
						break;

					case KycReviewRequestState.Waiting:
						Pending.Add(Name);
						break;
				}
			}

			return (Confirmed, Pending);
		}

		/// <summary>
		/// Gets the reviewer's reason for asking for changes, as the status page shows it: the reason given for the one
		/// detail the review names, or else the reviewer's message. The words are the reviewer's own, which the app shows in
		/// quotes.
		/// </summary>
		/// <param name="ItemReasons">The reason given for each detail or photo the review names, or an empty text when it
		/// gives none, one per detail.</param>
		/// <param name="Message">The reviewer's message, if any.</param>
		/// <returns>The reason, or null when the review gives none.</returns>
		public static string? ReasonOf(IReadOnlyList<string?> ItemReasons, string? Message)
		{
			ArgumentNullException.ThrowIfNull(ItemReasons);

			string? Only = ItemReasons.Count == 1 ? Clean(ItemReasons[0]) : null;
			return Only ?? Clean(Message);
		}

		/// <summary>
		/// Joins names into one, with commas between them and a localized "and" before the last, such as "Johan, Sara and
		/// Lena".
		/// </summary>
		/// <param name="Names">The names. Empty ones are left out.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The names joined, or an empty text when there are none.</returns>
		public static string JoinAnd(IReadOnlyList<string> Names, Func<string, object[], string> Localize)
		{
			ArgumentNullException.ThrowIfNull(Localize);

			IReadOnlyList<string> Kept = NamesOf(Names);
			return Kept.Count switch
			{
				0 => string.Empty,
				1 => Kept[0],
				_ => Text(Localize, andKey, string.Join(", ", Kept.Take(Kept.Count - 1)), Kept[Kept.Count - 1])
			};
		}

		/// <summary>
		/// Writes the name of a detail as it reads inside a sentence: with a small first letter, as in "your address", unless
		/// the name is an abbreviation such as "ID card" or "IBAN", or the language writes nouns with a capital letter.
		/// </summary>
		/// <param name="Name">The name, as the app shows it on its own, such as "Address".</param>
		/// <param name="Culture">The culture of the app's texts.</param>
		/// <returns>The name inside a sentence.</returns>
		public static string InSentence(string Name, CultureInfo Culture)
		{
			ArgumentNullException.ThrowIfNull(Culture);

			string Trimmed = Name is null ? string.Empty : Name.Trim();

			if (Trimmed.Length < 2 || !char.IsUpper(Trimmed[0]) || !char.IsLower(Trimmed[1]))
				return Trimmed;

			if (string.Equals(Culture.TwoLetterISOLanguageName, "de", StringComparison.OrdinalIgnoreCase))
				return Trimmed;

			return char.ToLower(Trimmed[0], Culture) + Trimmed[1..];
		}

		/// <summary>
		/// Writes the line while the application is checked: when it was sent, and who checks it.
		/// </summary>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line.</returns>
		private static string CheckingLine(KycApplicationNewsFacts Facts, Func<string, object[], string> Localize)
		{
			List<string> Sentences = [];

			string? Sent = Clean(Facts.SentText);
			if (Sent is not null)
				Sentences.Add(Text(Localize, sentKey, Sent));

			string? Provider = Clean(Facts.ProviderName);
			if (Provider is not null)
				Sentences.Add(Text(Localize, checkedByKey, Provider));

			return Sentences.Count == 0 ? Text(Localize, checkingFallbackKey) : string.Join(" ", Sentences);
		}

		/// <summary>
		/// Writes the line while the application is in review: the review service that works on it, or else the people the
		/// user asked, or else the details that are still open, or else what the ID card says.
		/// </summary>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line.</returns>
		private static string InReviewLine(KycApplicationNewsFacts Facts, Func<string, object[], string> Localize)
		{
			string? Service = Clean(Facts.ServiceName);
			if (Service is not null)
				return Text(Localize, checkedByKey, Service);

			IReadOnlyList<string> Confirmed = NamesOf(Facts.ConfirmedPeople);
			IReadOnlyList<string> Pending = NamesOf(Facts.PendingPeople);
			if (Confirmed.Count > 0 || Pending.Count > 0)
				return PeopleLine(Confirmed, Pending, Localize);

			IReadOnlyList<string> Open = NamesOf(Facts.OpenDetails);
			if (Open.Count > 0)
				return OpenDetailsLine(Open, Facts, Localize);

			return Facts.ConfirmedCount switch
			{
				<= 0 => Text(Localize, waitingNoneKey),
				1 => Text(Localize, waitingOneKey),
				_ => Text(Localize, waitingManyKey, Facts.ConfirmedCount)
			};
		}

		/// <summary>
		/// Writes who of the people the user asked confirmed the details, and who is still waited for.
		/// </summary>
		/// <param name="Confirmed">The names of those who confirmed.</param>
		/// <param name="Pending">The names of those who are waited for.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line.</returns>
		private static string PeopleLine(IReadOnlyList<string> Confirmed, IReadOnlyList<string> Pending,
			Func<string, object[], string> Localize)
		{
			List<string> Sentences = [];

			if (Confirmed.Count > 0)
				Sentences.Add(Text(Localize, Confirmed.Count == 1 ? confirmedOneKey : confirmedManyKey, JoinAnd(Confirmed, Localize)));

			if (Pending.Count > 0)
				Sentences.Add(Text(Localize, waitingForKey, JoinAnd(Pending, Localize)));

			return string.Join(" ", Sentences);
		}

		/// <summary>
		/// Writes which details still need a final check, and by whom, and, when the provider offers ways, that the user can
		/// have them confirmed sooner.
		/// </summary>
		/// <param name="Open">The names of the open details, none empty.</param>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line.</returns>
		private static string OpenDetailsLine(IReadOnlyList<string> Open, KycApplicationNewsFacts Facts, Func<string, object[], string> Localize)
		{
			List<string> Shown = Open.Take(MaxNamedDetails).Select(Name => InSentence(Name, Facts.Culture)).ToList();
			int More = Open.Count - Shown.Count;
			if (More > 0)
				Shown.Add(Text(Localize, moreKey, More));

			string Details = JoinAnd(Shown, Localize);
			bool One = Open.Count == 1;
			string? Provider = Clean(Facts.ProviderName);

			string Line = Provider is null
				? Text(Localize, One ? openOneNoProviderKey : openManyNoProviderKey, Details)
				: Text(Localize, One ? openOneKey : openManyKey, Details, Provider);

			return Facts.CanSpeedUp ? Line + " " + Text(Localize, One ? speedUpOneKey : speedUpManyKey) : Line;
		}

		/// <summary>
		/// Writes the line when the application needs changes: the reviewer's reason, or else that the reviewer asked for a
		/// change.
		/// </summary>
		/// <param name="Facts">What the app knows about the application.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The line.</returns>
		private static string NeedsChangesLine(KycApplicationNewsFacts Facts, Func<string, object[], string> Localize)
		{
			string? Reason = Clean(Facts.Reason);
			return Reason is null ? Text(Localize, needsChangesKey) : Text(Localize, reasonKey, Reason);
		}

		/// <summary>
		/// Gets a localized text with values put in.
		/// </summary>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <param name="Key">The name of the text.</param>
		/// <param name="Arguments">The values.</param>
		/// <returns>The text.</returns>
		private static string Text(Func<string, object[], string> Localize, string Key, params object[] Arguments)
		{
			return Localize(Key, Arguments);
		}

		/// <summary>
		/// Gets names without the empty ones, each without white space around it.
		/// </summary>
		/// <param name="Names">The names, if any.</param>
		/// <returns>The names.</returns>
		private static IReadOnlyList<string> NamesOf(IReadOnlyList<string>? Names)
		{
			if (Names is null || Names.Count == 0)
				return Array.Empty<string>();

			return Names
				.Where(Name => !string.IsNullOrWhiteSpace(Name))
				.Select(Name => Name.Trim())
				.ToList();
		}

		/// <summary>
		/// Gets a text without white space around it.
		/// </summary>
		/// <param name="Value">The text, if any.</param>
		/// <returns>The text, or null when it is empty.</returns>
		private static string? Clean(string? Value)
		{
			return string.IsNullOrWhiteSpace(Value) ? null : Value.Trim();
		}
	}
}
