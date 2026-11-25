using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Kyc;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// Reads what Home shows about a sent application for a Personal ID that is not finished: the card that takes the ID
	/// card's place, the row at the bottom of a verified ID card, and the item under Needs you when it needs changes.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The phase comes from the ID card (<see cref="IdCard"/>), so Home and the ID card agree. The line of news is written
	/// by <see cref="KycApplicationNews"/> from what the app keeps about the application: the identity application the
	/// profile holds, the review stored with the application, and the people and review services the user asked
	/// (<see cref="KycReviewRequestStore"/>). The names of open details are those the status page shows, from the form's
	/// labels, and are kept while the details stay the same, so the form is not read again on every refresh.
	/// </para>
	/// <para>
	/// Whether the provider offers ways to have open details confirmed sooner is asked from the server once per application,
	/// in the background, one question at a time; until it is known, the card says nothing about it. When the answer adds to
	/// the card, or the card moved on to another application while the question was out, the caller is told to read the card
	/// again.
	/// </para>
	/// </remarks>
	/// <param name="WaysRead">Called, on any thread, when the card should be read again: when it became known that the
	/// provider offers ways to have open details confirmed sooner, or when the answer came for an application the card no
	/// longer shows, so the current one is asked.</param>
	public sealed class HomeApplicationReader(Action WaysRead)
	{
		/// <summary>
		/// How long each question to the server about the provider's ways may take.
		/// </summary>
		private static readonly TimeSpan waysTimeout = TimeSpan.FromSeconds(6);

		private readonly Action waysRead = WaysRead;

		/// <summary>
		/// What the provider offers for the application asked about last, or null before it is known.
		/// </summary>
		private volatile ProviderWays? ways;

		/// <summary>
		/// The application the card last needed the provider's ways for, or null.
		/// </summary>
		private volatile string? waysWantedFor;

		/// <summary>
		/// The names of the open details last read from the form, and what they were read for.
		/// </summary>
		private volatile OpenDetailNames? openDetailNames;

		/// <summary>
		/// 1 while the provider's ways are being asked, else 0.
		/// </summary>
		private int readingWays;

		/// <summary>
		/// Reads what Home shows about the application the ID card knows.
		/// </summary>
		/// <param name="Card">The ID card, as just worked out.</param>
		/// <param name="IsConnected">If the app is connected, so the server can be asked.</param>
		/// <returns>What Home shows, or <see cref="HomeApplicationView.None"/> when no application is running.</returns>
		public async Task<HomeApplicationView> ReadAsync(IdCard Card, bool IsConnected)
		{
			ArgumentNullException.ThrowIfNull(Card);

			// Before the user has finished signing up, the ID card leads there, as before.
			if (Card.NeedsOnboarding)
				return HomeApplicationView.None;

			bool HasVerifiedId = Card.State is IdCardState.Verified or IdCardState.ExpiresSoon;
			KycReference? Reference = Card.Reference;
			string? ActiveId = KycApplicationStatusResolver.Resolve(Reference, null, ServiceRef.TagProfile.IdentityApplication).ActiveIdentityId;
			ApplicationReview? StoredReview = Reference?.ApplicationReview;
			ApplicationReview? Review = IdCardStateMapper.IsFor(StoredReview, ActiveId) ? StoredReview : null;

			// The same rules as the ID card's (IdCardService): a verified ID decides the card, so a new application is read
			// on its own, unless it is the identity in use.
			KycApplicationPhase Phase = HasVerifiedId
				? KycApplicationProgress.RenewalPhaseOf(Card.ApplicationStage, IdCardStateMapper.AsksForChanges(StoredReview),
					IdCardStateMapper.LeavesDetailsOpen(Review), Card.ConfirmedPeerReviews, IsIdentityInUse(Card, ActiveId))
				: KycApplicationProgress.PhaseOf(Card.State);

			if (!KycApplicationProgress.IsRunning(Phase))
				return HomeApplicationView.None;

			// The row on a verified ID card says only the state, so only an application that needs changes is read further,
			// for its item under Needs you.
			if (HasVerifiedId && Phase != KycApplicationPhase.NeedsChanges)
				return new HomeApplicationView(null, HomeApplicationCard.From(Phase, null, false), null);

			KycApplicationNewsFacts Facts = await this.FactsOfAsync(Phase, Card, Review, IsConnected);
			string? News = KycApplicationNews.Build(Facts, HomeApplicationCard.Localize);
			HomeApplicationCard Shown = HomeApplicationCard.From(Phase, News, KycApplicationNews.AsksUser(Facts));

			NeedsYouItem? Item = Phase == KycApplicationPhase.NeedsChanges
				? NeedsYouItem.ForApplication(ServiceRef.Localizer[nameof(AppResources.IdCardNeedsChangesTitle)], News, StoredReview?.ReceivedUtc)
				: null;

			return HasVerifiedId
				? new HomeApplicationView(null, HomeApplicationCard.From(Phase, null, false), Item)
				: new HomeApplicationView(Shown, null, Item);
		}

		/// <summary>
		/// Checks if the application the ID card's stage comes from is the identity in use: the stored application made it,
		/// or, without a stored application, the identity application the profile holds is it. Right after an approval the
		/// stored application can still wait for approval, and it is then not a new application.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <param name="ActiveId">The identifier of the application the stage comes from, if known.</param>
		/// <returns>If the application is the identity in use.</returns>
		private static bool IsIdentityInUse(IdCard Card, string? ActiveId)
		{
			string? InUseId = Card.Identity?.Id;
			if (string.IsNullOrWhiteSpace(InUseId))
				return false;

			if (Card.Reference?.MatchesIdentityId(InUseId) == true)
				return true;

			return !string.IsNullOrWhiteSpace(ActiveId) &&
				string.Equals(ActiveId.Trim(), InUseId.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gathers what the app knows about the application, for its line of news.
		/// </summary>
		/// <param name="Phase">Where the application is.</param>
		/// <param name="Card">The ID card.</param>
		/// <param name="Review">The review stored with the application, when it is for that application, or null.</param>
		/// <param name="IsConnected">If the app is connected, so the server can be asked.</param>
		/// <returns>The facts.</returns>
		private async Task<KycApplicationNewsFacts> FactsOfAsync(KycApplicationPhase Phase, IdCard Card, ApplicationReview? Review, bool IsConnected)
		{
			LegalIdentity? Sent = SentApplicationOf(Card);

			switch (Phase)
			{
				case KycApplicationPhase.Checking:
					return new KycApplicationNewsFacts
					{
						Phase = Phase,
						SentText = Sent is null || Sent.Created == DateTime.MinValue ? null : WhenText(Sent.Created),
						ProviderName = IdentityViewRules.ProviderNameOf(Sent?.Provider)
					};

				case KycApplicationPhase.InReview:
					return await this.InReviewFactsAsync(Card, Review, Sent, IsConnected);

				case KycApplicationPhase.NeedsChanges:
					return new KycApplicationNewsFacts
					{
						Phase = Phase,
						Reason = ReasonOf(Card.Reference?.ApplicationReview)
					};

				default:
					return new KycApplicationNewsFacts
					{
						Phase = Phase
					};
			}
		}

		/// <summary>
		/// Gathers what the app knows about an application in review: the review service that works on it, the people the
		/// user asked, or the details still open and if the provider offers ways to have them confirmed sooner.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <param name="Review">The review stored with the application, when it is for that application, or null.</param>
		/// <param name="Sent">The application as sent, if known.</param>
		/// <param name="IsConnected">If the app is connected, so the server can be asked.</param>
		/// <returns>The facts.</returns>
		private async Task<KycApplicationNewsFacts> InReviewFactsAsync(IdCard Card, ApplicationReview? Review, LegalIdentity? Sent, bool IsConnected)
		{
			string? ApplicationId = Sent?.Id;
			IReadOnlyList<KycReviewRequest> Requests = await RequestsOfAsync(ApplicationId);
			string Unnamed = ServiceRef.Localizer[nameof(AppResources.KycAskedUnnamed)];

			KycReviewRequest? Service = KycReviewRequests.PendingService(Requests, ApplicationId);
			(IReadOnlyList<string> Confirmed, IReadOnlyList<string> Pending) = KycApplicationNews.PeopleOf(Requests, ApplicationId, Unnamed);

			bool SomeoneWorks = Service is not null || Confirmed.Count > 0 || Pending.Count > 0;
			IReadOnlyList<string> Open = SomeoneWorks || !IdCardStateMapper.LeavesDetailsOpen(Review) || Card.Reference is null || Review is null
				? Array.Empty<string>()
				: await this.OpenDetailNamesAsync(Card.Reference, Review);

			return new KycApplicationNewsFacts
			{
				Phase = KycApplicationPhase.InReview,
				ProviderName = IdentityViewRules.ProviderNameOf(Sent?.Provider),
				ServiceName = Service is null ? null : string.IsNullOrWhiteSpace(Service.Name) ? Unnamed : Service.Name,
				ConfirmedPeople = Confirmed,
				PendingPeople = Pending,
				OpenDetails = Open,
				CanSpeedUp = Open.Count > 0 && ApplicationId is not null && this.CanSpeedUp(ApplicationId, IsConnected),
				ConfirmedCount = Card.ConfirmedPeerReviews,
				Culture = LocalizationManager.Current.CurrentCulture
			};
		}

		/// <summary>
		/// Gets the application as sent: the identity application the profile holds, when it is the one the application on
		/// the phone was sent as, or else the identity in use while it waits for approval.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <returns>The application, or null when it is not known.</returns>
		private static LegalIdentity? SentApplicationOf(IdCard Card)
		{
			LegalIdentity? Sent = KycApplicationWithdrawal.SentApplicationOf(Card.Reference);
			if (Sent is not null)
				return Sent;

			return Card.Identity?.State == IdentityState.Created ? Card.Identity : null;
		}

		/// <summary>
		/// Reads the people and review services the user asked to confirm an application.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application, if known.</param>
		/// <returns>The requests, or none when they can't be read.</returns>
		private static async Task<IReadOnlyList<KycReviewRequest>> RequestsOfAsync(string? ApplicationId)
		{
			if (string.IsNullOrWhiteSpace(ApplicationId))
				return Array.Empty<KycReviewRequest>();

			try
			{
				return await ServiceRef.KycService.ReviewRequests.ForApplicationAsync(ApplicationId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Array.Empty<KycReviewRequest>();
			}
		}

		/// <summary>
		/// Gets the reviewer's reason for asking for changes, as the status page shows it.
		/// </summary>
		/// <param name="Review">The review stored with the application, if any.</param>
		/// <returns>The reason, or null when the review gives none.</returns>
		private static string? ReasonOf(ApplicationReview? Review)
		{
			if (Review is null)
				return null;

			KycNeedsChangesList Changes = KycNeedsChanges.Build(Review, Mapping => null, Mapping => false);
			return KycApplicationNews.ReasonOf(Changes.Items.Select(Item => (string?)Item.Description).ToList(), Changes.Message);
		}

		/// <summary>
		/// Gets the names of the details the automatic check left open, as the status page names them: the form's label, or
		/// else the app's own name, or else the mapping. They are read from the form only when the open details change.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <param name="Review">The review of the application.</param>
		/// <returns>The names, in the order the review lists them.</returns>
		private async Task<IReadOnlyList<string>> OpenDetailNamesAsync(KycReference Reference, ApplicationReview Review)
		{
			KycReviewDetailList Unnamed = KycReviewDetails.Build(Review, (Mapping, IsPhoto) => null);
			if (Unnamed.Open.Count == 0)
				return Array.Empty<string>();

			string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			string Key = string.Join("|", Reference.ObjectId ?? string.Empty, Language,
				string.Join(",", Unnamed.Open.Select(Item => Item.Mapping)));

			OpenDetailNames? Kept = this.openDetailNames;
			if (Kept is not null && string.Equals(Kept.Key, Key, StringComparison.Ordinal))
				return Kept.Names;

			KycProcess? Process = null;
			try
			{
				Process = await Reference.GetProcess(Language);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			KycReviewDetailList Named = KycReviewDetails.Build(Review, (Mapping, IsPhoto) =>
				(Process is null ? null : FieldLabelOf(Process, Mapping)) ?? KnownNameOf(Mapping));
			IReadOnlyList<string> Names = Named.Open.Select(Item => Item.Title).ToList();

			this.openDetailNames = new OpenDetailNames(Key, Names);
			return Names;
		}

		/// <summary>
		/// Finds the label the form uses for a detail, as the status page finds it.
		/// </summary>
		/// <param name="Process">The form.</param>
		/// <param name="Mapping">The mapping of the detail. A birth date stands for its three parts.</param>
		/// <returns>The label, or null when the form has no such detail.</returns>
		private static string? FieldLabelOf(KycProcess Process, string Mapping)
		{
			List<ObservableKycField> Fields = Process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)))
				.Where(Field => !string.IsNullOrWhiteSpace(Field.Label?.Text))
				.ToList();

			// The field with the very mapping names the detail best; otherwise the field the form opens for it.
			ObservableKycField? Field = Fields.FirstOrDefault(Candidate =>
					Candidate.Mappings.Any(Map => string.Equals(Map.Key, Mapping, StringComparison.OrdinalIgnoreCase))) ??
				Fields.FirstOrDefault(Candidate => Candidate.Mappings.Any(Map => KycMappingMatcher.Matches(Mapping, Map.Key)));

			return Field?.Label?.Text;
		}

		/// <summary>
		/// Gets the app's own name for a detail the form has no label for.
		/// </summary>
		/// <param name="Mapping">The mapping of the detail.</param>
		/// <returns>The name, or null when the app knows none.</returns>
		private static string? KnownNameOf(string Mapping)
		{
			string? Key = KycDetailNames.KeyOf(Mapping);
			return Key is null ? null : ServiceRef.Localizer[Key].Value;
		}

		/// <summary>
		/// Gets if the provider offers ways to have the open details of an application confirmed sooner. When that is not
		/// known yet, it is asked in the background, and the answer is no for now.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="IsConnected">If the app is connected, so the server can be asked.</param>
		/// <returns>If the provider offers ways.</returns>
		private bool CanSpeedUp(string ApplicationId, bool IsConnected)
		{
			this.waysWantedFor = ApplicationId;

			ProviderWays? Known = this.ways;
			if (Known is not null && string.Equals(Known.ApplicationId, ApplicationId, StringComparison.OrdinalIgnoreCase))
				return Known.Any;

			if (IsConnected && Interlocked.CompareExchange(ref this.readingWays, 1, 0) == 0)
				_ = this.ReadWaysAsync(ApplicationId);

			return false;
		}

		/// <summary>
		/// Asks the server if the provider offers ways to have open details confirmed sooner, keeps the answer for the
		/// application, and asks for the card to be read again when there are ways, or when the card needs them for another
		/// application by now.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		private async Task ReadWaysAsync(string ApplicationId)
		{
			bool ReadAgain = false;

			try
			{
				bool? Any = await ProviderOffersWaysAsync();
				if (Any.HasValue)
				{
					this.ways = new ProviderWays(ApplicationId, Any.Value);

					// The card said nothing about ways while they were not known, so only ways that exist change it.
					ReadAgain = Any.Value;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				Interlocked.Exchange(ref this.readingWays, 0);
			}

			// Only one question is out at a time, so an application the card moved on to meanwhile was not asked about. Reading
			// the card again asks for it.
			string? Wanted = this.waysWantedFor;
			if (Wanted is not null && !string.Equals(Wanted, ApplicationId, StringComparison.OrdinalIgnoreCase))
				ReadAgain = true;

			if (ReadAgain)
				this.waysRead();
		}

		/// <summary>
		/// Asks the server if the provider offers people who know the user, or review services, to confirm details, as the
		/// status page offers them.
		/// </summary>
		/// <returns>If it does, or null when the provider's settings could not be read.</returns>
		private static async Task<bool?> ProviderOffersWaysAsync()
		{
			Task<IdApplicationAttributesEventArgs?> AttributesTask = AttributesAsync();
			Task<ServiceProviderWithLegalId[]> ServicesTask = ServiceRef.XmppService.GetServiceProvidersForPeerReviewAsync();

			IdApplicationAttributesEventArgs? Attributes = await WithinTimeLimitAsync(AttributesTask, null);
			ServiceProviderWithLegalId[] Services = await WithinTimeLimitAsync(ServicesTask, Array.Empty<ServiceProviderWithLegalId>());

			bool OffersPeople = Attributes is not null && Attributes.PeerReview && Attributes.NrReviewers > 0;
			bool OffersServices = Services.Any(Provider => Provider is not null &&
				!string.IsNullOrWhiteSpace(Provider.LegalId) &&
				!string.IsNullOrWhiteSpace(Provider.Name));

			if (OffersPeople || OffersServices)
				return true;

			return Attributes is null ? null : false;
		}

		/// <summary>
		/// Reads the provider's settings for applications.
		/// </summary>
		/// <returns>The settings.</returns>
		private static async Task<IdApplicationAttributesEventArgs?> AttributesAsync()
		{
			return await ServiceRef.XmppService.GetIdApplicationAttributes();
		}

		/// <summary>
		/// Waits for a read, at most <see cref="waysTimeout"/>.
		/// </summary>
		/// <typeparam name="T">The type of what is read.</typeparam>
		/// <param name="Work">The read.</param>
		/// <param name="Fallback">What to use when the read fails or takes too long.</param>
		/// <returns>What was read, or the fallback.</returns>
		private static async Task<T> WithinTimeLimitAsync<T>(Task<T> Work, T Fallback)
		{
			Task Finished = await Task.WhenAny(Work, Task.Delay(waysTimeout));
			if (Finished != Work)
			{
				// The read goes on; its failure, if any, is observed so it is not reported as unobserved.
				_ = Work.ContinueWith(Failed => Failed.Exception, TaskContinuationOptions.OnlyOnFaulted);
				return Fallback;
			}

			try
			{
				return await Work;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Fallback;
			}
		}

		/// <summary>
		/// Writes when an application was sent, as the status page writes moments: the time today, such as "today at
		/// 18:20", or else the date, such as "12 Mar 2025".
		/// </summary>
		/// <param name="Utc">The moment, in UTC.</param>
		/// <returns>The moment in words.</returns>
		private static string WhenText(DateTime Utc)
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = IdCardStateMapper.ToUtc(Utc).ToLocalTime();

			return Local.Date == DateTime.Today
				? ServiceRef.Localizer[nameof(AppResources.ChatTimeToday), Local.ToString("t", Culture)].Value
				: Local.ToString("d MMM yyyy", Culture);
		}

		/// <summary>
		/// What a provider offers to have open details confirmed sooner, for one application.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="Any">If it offers people or review services.</param>
		private sealed record ProviderWays(string ApplicationId, bool Any);

		/// <summary>
		/// The names of the open details of an application, and what they were read for.
		/// </summary>
		/// <param name="Key">The application, the language and the open details they were read for.</param>
		/// <param name="Names">The names.</param>
		private sealed record OpenDetailNames(string Key, IReadOnlyList<string> Names);
	}
}
