using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;
using EDaler;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Notification.Identities;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Controls.Toasts;
using NeuroAccessMaui.UI.Pages.Contacts.ContactCard;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;
using NeuroAccessMaui.UI.Pages.Contracts.NewContract;
using NeuroAccessMaui.UI.Pages.Contracts.ViewContract;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Petitions.PetitionIdentity;
using NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;
using NeuroFeatures;
using NeuroFeatures.EventArguments;
using Waher.Events;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Inventory;
using Waher.Security;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.Services.Contracts
{
	[Singleton]
	internal class ContractOrchestratorService : LoadableService, IContractOrchestratorService
	{

		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly ConcurrentDictionary<string, string> identityPetitions = new(StringComparer.Ordinal);

		/// <summary>
		/// The requests for someone's ID that this app sent to open the ID when it is shown, by request number, with the number
		/// of the ID asked for. Only an answer to one of these, or to one in <see cref="identityPetitions"/>, opens anything.
		/// </summary>
		private readonly ConcurrentDictionary<string, string> pagePetitions = new(StringComparer.Ordinal);

		/// <summary>
		/// The requests in <see cref="pagePetitions"/> that also ask to add the owner of the ID as a contact, by request number,
		/// with the ID number of the user's own ID that the request carried.
		/// </summary>
		private readonly ConcurrentDictionary<string, string> contactPetitions = new(StringComparer.Ordinal);
		private readonly ConcurrentDictionary<string, string> contractPetitions = new(StringComparer.Ordinal);
		private readonly Dictionary<string, CachedIdentityLookup> identityLookups = new(StringComparer.OrdinalIgnoreCase);
		private readonly object identityLookupsLock = new();
		private static readonly TimeSpan identityCacheDuration = TimeSpan.FromMinutes(10);
		private string? lastLegalId;

		/// <summary>
		/// Settings key under which accepted peer reviews are kept until the user adds them to the ID application.
		/// </summary>
		private const string pendingPeerReviewsKey = "PendingPeerReviews";

		/// <summary>
		/// How often, and how many times, the app checks that its main page shows before it offers a kept peer review by
		/// itself after it opens.
		/// </summary>
		private static readonly TimeSpan peerReviewReadyInterval = TimeSpan.FromSeconds(2);
		private const int peerReviewReadyChecks = 15;

		/// <summary>
		/// How long after the user chose to add a kept peer review later a page about the application asks again.
		/// </summary>
		private static readonly TimeSpan peerReviewQuietPeriod = TimeSpan.FromMinutes(5);

		/// <summary>
		/// Lets one peer review offer run at a time. It is held while the user is asked, so it never guards the stored
		/// reviews; <see cref="peerReviewStoreLock"/> does. It is shared by every instance, as the offers are.
		/// </summary>
		private static readonly SemaphoreSlim peerReviewOfferGate = new(1, 1);

		/// <summary>
		/// Guards reading and saving the kept peer reviews, only for as long as that takes. They are stored once for the app.
		/// </summary>
		private static readonly SemaphoreSlim peerReviewStoreLock = new(1, 1);

		/// <summary>
		/// When the user was last asked about each kept peer review while the app runs, by <see cref="PendingPeerReviews.Key"/>,
		/// in UTC. It lasts as long as the app runs, also across resumes, so the app asks about a review by itself only once.
		/// </summary>
		private readonly ConcurrentDictionary<string, DateTime> offeredPeerReviews = new(StringComparer.Ordinal);

		/// <summary>
		/// When the user last chose to add each kept peer review later, by <see cref="PendingPeerReviews.Key"/>, in UTC. A page
		/// about the application doesn't ask about it again within <see cref="peerReviewQuietPeriod"/>. Any other answer
		/// clears it, so a review that failed, or waited for a connection or a confirmation, is asked about again at once.
		/// </summary>
		private readonly ConcurrentDictionary<string, DateTime> laterPeerReviews = new(StringComparer.Ordinal);
		private string? lastApplicationId;

		/// <summary>
		/// 1 while the app offers kept peer reviews by itself the next time it is connected, else 0.
		/// </summary>
		private int offersPeerReviewsWhenConnected;

		public ContractOrchestratorService()
		{
		}

		/// <inheritdoc/>
		public event EventHandlerAsync<IdentityPetitionAnsweredEventArgs>? IdentityPetitionAnswered;

		/// <inheritdoc/>
		public override Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			if (this.BeginLoad(IsResuming, CancellationToken))
			{
				ServiceRef.XmppService.ConnectionStateChanged += this.Contracts_ConnectionStateChanged;
				ServiceRef.XmppService.PetitionForPeerReviewIdReceived += this.Contracts_PetitionForPeerReviewIdReceived;
				ServiceRef.XmppService.PetitionForIdentityReceived += this.Contracts_PetitionForIdentityReceived;
				ServiceRef.XmppService.PetitionForSignatureReceived += this.Contracts_PetitionForSignatureReceived;
				ServiceRef.XmppService.PetitionedIdentityResponseReceived += this.Contracts_PetitionedIdentityResponseReceived;
				ServiceRef.XmppService.PetitionedPeerReviewIdResponseReceived += this.Contracts_PetitionedPeerReviewResponseReceived;
				ServiceRef.XmppService.SignaturePetitionResponseReceived += this.Contracts_SignaturePetitionResponseReceived;
				ServiceRef.XmppService.ContractProposalReceived += this.Contracts_ContractProposalReceived;
				ServiceRef.XmppService.ContractSigned += this.Contracts_ContractSigned;
				ServiceRef.XmppService.ContractUpdated += this.Contracts_ContractUpdated;
				ServiceRef.XmppService.ContractCreated += this.Contracts_ContractCreated;
				ServiceRef.XmppService.ContractDeleted += this.Contracts_ContractDeleted;
				ServiceRef.XmppService.PetitionForContractReceived += this.Contracts_PetitionForContractReceived;
				ServiceRef.XmppService.PetitionedContractResponseReceived += this.Contracts_PetitionedContractResponseReceived;
				ServiceRef.TagProfile.OnPropertiesChanged += this.TagProfile_OnPropertiesChanged;

				this.lastLegalId = ServiceRef.TagProfile.LegalIdentity?.Id;
				this.lastApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;

				// Kept reviews of an application that changed while the app wasn't watching are dropped. Those left are offered
				// once the app is connected, unless they were offered already while the app runs.
				RunInBackground(DropPeerReviewsOfOtherApplicationsAsync);
				Interlocked.Exchange(ref this.offersPeerReviewsWhenConnected, 1);

				// The connection may already be up, for example when the app resumes.
				if (ServiceRef.XmppService.IsOnline && this.lastLegalId is not null)
					this.StartSync(false);

				if (ServiceRef.XmppService.IsOnline)
					this.StartPeerReviewOffer();

				this.EndLoad(true);
			}

			return Task.CompletedTask;
		}

		/// <inheritdoc/>
		public override Task Unload()
		{
			if (this.IsLoading || this.BeginUnload())
			{
				ServiceRef.XmppService.ConnectionStateChanged -= this.Contracts_ConnectionStateChanged;
				ServiceRef.XmppService.PetitionForPeerReviewIdReceived -= this.Contracts_PetitionForPeerReviewIdReceived;
				ServiceRef.XmppService.PetitionForIdentityReceived -= this.Contracts_PetitionForIdentityReceived;
				ServiceRef.XmppService.PetitionForSignatureReceived -= this.Contracts_PetitionForSignatureReceived;
				ServiceRef.XmppService.PetitionedIdentityResponseReceived -= this.Contracts_PetitionedIdentityResponseReceived;
				ServiceRef.XmppService.PetitionedPeerReviewIdResponseReceived -= this.Contracts_PetitionedPeerReviewResponseReceived;
				ServiceRef.XmppService.SignaturePetitionResponseReceived -= this.Contracts_SignaturePetitionResponseReceived;
				ServiceRef.XmppService.ContractProposalReceived -= this.Contracts_ContractProposalReceived;
				ServiceRef.XmppService.ContractSigned -= this.Contracts_ContractSigned;
				ServiceRef.XmppService.ContractUpdated -= this.Contracts_ContractUpdated;
				ServiceRef.XmppService.ContractCreated -= this.Contracts_ContractCreated;
				ServiceRef.XmppService.ContractDeleted -= this.Contracts_ContractDeleted;
				ServiceRef.XmppService.PetitionForContractReceived -= this.Contracts_PetitionForContractReceived;
				ServiceRef.XmppService.PetitionedContractResponseReceived -= this.Contracts_PetitionedContractResponseReceived;
				ServiceRef.TagProfile.OnPropertiesChanged -= this.TagProfile_OnPropertiesChanged;

				this.IsLoading = false;
				this.EndUnload();
			}

			return Task.CompletedTask;
		}

		#region Event Handlers

		private async Task Contracts_PetitionForPeerReviewIdReceived(object? Sender, SignaturePetitionEventArgs e)
		{
			try
			{
				// The same entry as a request opened later from Needs you: the page shows what is signed, and an application it
				// cannot show in full is declined without the user's key.
				await PeerReviewRequests.OpenAsync(e.RequestorBareJid, e.SignatoryIdentityId, e.PetitionId, e.Purpose, e.ContentToSign);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		private async Task Contracts_PetitionForIdentityReceived(object? Sender, LegalIdentityPetitionEventArgs e)
		{
			try
			{
				LegalIdentity Identity;

				if (e.RequestedIdentityId == ServiceRef.TagProfile.LegalIdentity?.Id)
					Identity = ServiceRef.TagProfile.LegalIdentity;
				else
				{
					(bool Succeeded, LegalIdentity? LegalId) = await ServiceRef.NetworkService.TryRequest(() => ServiceRef.XmppService.GetLegalIdentity(e.RequestedIdentityId));

					if (!Succeeded || LegalId is null)
						return;

					Identity = LegalId;
				}

				if (Identity is null)
				{
					ServiceRef.LogService.LogWarning("Identity is missing or cannot be retrieved, ignore.",
						new KeyValuePair<string, object?>("Type", this.GetType().Name),
						new KeyValuePair<string, object?>("Method", nameof(Contracts_PetitionForIdentityReceived)));

					return;
				}

				if (Identity.State == IdentityState.Compromised ||
					Identity.State == IdentityState.Rejected)
				{
					bool Declined = await ServiceRef.NetworkService.TryRequest(() =>
					{
						return ServiceRef.XmppService.SendPetitionIdentityResponse(
							e.RequestedIdentityId, e.PetitionId, e.RequestorBareJid, false);
					});

					if (Declined)
						await MarkPetitionAnsweredAsync(NotificationRequestKind.IdRequest, e.RequestorBareJid, e.PetitionId);
				}
				else
				{
					Identity = e.RequestorIdentity;

					if (Identity is not null)
					{
						await ServiceRef.Provider.GetRequiredService<IPopupService>().PopAsync();
						await ServiceRef.NavigationService.GoToAsync(nameof(PetitionIdentityPage), new PetitionIdentityNavigationArgs(
							Identity, e.RequestorBareJid, e.RequestedIdentityId, e.PetitionId, e.Purpose));
					}
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		private async Task Contracts_PetitionForSignatureReceived(object? Sender, SignaturePetitionEventArgs e)
		{
			try
			{
				LegalIdentity Identity;

				if (e.SignatoryIdentityId == ServiceRef.TagProfile.LegalIdentity?.Id)
					Identity = ServiceRef.TagProfile.LegalIdentity;
				else
				{
					(bool Succeeded, LegalIdentity? LegalId) = await ServiceRef.NetworkService.TryRequest(() => ServiceRef.XmppService.GetLegalIdentity(e.SignatoryIdentityId));
					if (!Succeeded || LegalId is null)
						return;

					Identity = LegalId;
				}

				if (Identity is null)
				{
					ServiceRef.LogService.LogWarning("Identity is missing or cannot be retrieved, ignore.",
						new KeyValuePair<string, object?>("Type", this.GetType().Name),
						new KeyValuePair<string, object?>("Method", nameof(Contracts_PetitionForSignatureReceived)));

					return;
				}

				if (Identity.State == IdentityState.Compromised || Identity.State == IdentityState.Rejected)
				{
					bool Declined = await ServiceRef.NetworkService.TryRequest(() =>
					{
						return ServiceRef.XmppService.SendPetitionSignatureResponse(
							e.SignatoryIdentityId, e.ContentToSign, [], e.PetitionId, e.RequestorBareJid, false);
					});

					if (Declined)
						await MarkPetitionAnsweredAsync(NotificationRequestKind.Signature, e.RequestorBareJid, e.PetitionId);
				}
				else
				{
					// Every request opens the signature request page, where the user decides. A website's request opens in place of
					// the page that waits for it after its code was scanned, and one the user cancelled waits under Needs you.
					await SignInHandOver.OpenRequestAsync(e);
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		private async Task Contracts_PetitionedIdentityResponseReceived(object? Sender, LegalIdentityPetitionResponseEventArgs e)
		{
			try
			{
				LegalIdentity? Identity = e.Response ? e.RequestedIdentity : null;
				string PetitionId = e.PetitionId ?? string.Empty;

				if (PetitionId.Length > 0 && this.identityPetitions.TryRemove(PetitionId, out string? LegalId))
				{
					await this.IdentityPetitionAnswered.Raise(this, new IdentityPetitionAnsweredEventArgs(PetitionId, LegalId, Identity is not null, Identity));

					// A contract page that asked updates the part in place.
					if (ServiceRef.NavigationService.CurrentPage is NewContractPage or ViewContractPage)
						return;
				}
				else if (PetitionId.Length == 0 || !this.pagePetitions.TryRemove(PetitionId, out LegalId))
				{
					// An answer to a request this app didn't send, or one another page handles itself, such as the send page's,
					// opens nothing: a page opened by anyone's answer would load that ID's files with no tap.
					ServiceRef.LogService.LogInformational("Answer to an ID request this app did not send here ignored.",
						new KeyValuePair<string, object?>("PetitionId", PetitionId),
						new KeyValuePair<string, object?>("Identity", e.RequestedIdentity?.Id));
					return;
				}

				this.contactPetitions.TryRemove(PetitionId, out string? SharedId);

				// The page shows only the ID that was asked for.
				if (Identity is not null && !string.Equals(Identity.Id, LegalId, StringComparison.OrdinalIgnoreCase))
				{
					ServiceRef.LogService.LogWarning("Answer to an ID request holds another ID. Ignored.",
						new KeyValuePair<string, object?>("PetitionId", PetitionId),
						new KeyValuePair<string, object?>("Asked", LegalId),
						new KeyValuePair<string, object?>("Identity", Identity.Id));
					return;
				}

				if (Identity is null)
				{
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.IdentityRequestDeclined)],
						ServiceRef.Localizer[nameof(AppResources.IdentityRequestDeclinedText)]);
				}
				else
				{
					// When the user also asked to add them as a contact, their contact card opens instead.
					bool Added = SharedId is not null && await AddAnsweredContactAsync(Identity, SharedId);

					if (!Added && ServiceRef.NavigationService.CurrentPage is not (NewContractPage or ViewContractPage))
						await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <summary>
		/// Adds the owner of an ID who shared it after the user asked for it and to add them as a contact, sends them a contact
		/// request, and opens their contact card, unless a contract page is open.
		/// </summary>
		/// <param name="Identity">Their ID: the one the user asked for.</param>
		/// <param name="SharedId">The ID number of the user's ID, which the request for their ID carried.</param>
		/// <returns>If they were added. When their ID can't be used, nothing is added, and the ID opens as for any answer.</returns>
		private static async Task<bool> AddAnsweredContactAsync(LegalIdentity Identity, string SharedId)
		{
			Contact? Card = await ContactRequests.AddSharedAsync(Identity, SharedId);
			if (Card is null)
				return false;

			if (ServiceRef.NavigationService.CurrentPage is not (NewContractPage or ViewContractPage))
				await ServiceRef.NavigationService.GoToAsync(nameof(ContactCardPage), new ContactCardNavigationArgs(Card));

			return true;
		}

		private async Task Contracts_PetitionedPeerReviewResponseReceived(object? Sender, SignaturePetitionResponseEventArgs e)
		{
			try
			{
				LegalIdentity? ReviewedIdentity = ServiceRef.TagProfile.IdentityApplication;
				if (ReviewedIdentity is null)
					return;

				if (!e.Response)
				{
					// A review service that could not confirm the user is shown on the application's page, which says the
					// application still waits. A person who said no is named here; for anyone else the words fit people and
					// services alike.
					Kyc.KycReviewRequest? Asked = await ServiceRef.KycService.ReviewRequests.AnswerAsync(e.PetitionId, false);
					if (Asked?.Kind == Kyc.KycReviewRequestKind.Service)
						return;

					string? AskedName = Asked?.Name;
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.KycNotConfirmedTitle)],
						string.IsNullOrWhiteSpace(AskedName)
							? ServiceRef.Localizer[nameof(AppResources.KycPersonDeclinedUnnamed)]
							: ServiceRef.Localizer[nameof(AppResources.KycPersonDeclined), AskedName]);

					return;
				}

				LegalIdentity ReviewerIdentity = e.RequestedIdentity;
				if (ReviewerIdentity is null)
					return;

				try
				{
					StringBuilder Xml = new();
					ReviewedIdentity.Serialize(Xml, true, true, true, true, true, true, true);
					string s = Xml.ToString();
					byte[] Data = Encoding.UTF8.GetBytes(s);
					bool? Result;

					try
					{
						Result = ServiceRef.XmppService.ValidateSignature(ReviewerIdentity, Data, e.Signature);
					}
					catch (Exception ex)
					{
						await ServiceRef.AlertService.ShowExceptionAsync(ex,
							ServiceRef.Localizer[nameof(AppResources.AlertPetitionReviewNotCheckedTitle)]);
						return;
					}

					if (!Result.HasValue || !Result.Value)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertPetitionReviewNotCheckedTitle)],
							ServiceRef.Localizer[nameof(AppResources.APeerYouRequestedToReviewHasBeenRejectedDueToSignatureError)]);
					}
					else
					{
						// The person or service confirmed the details; it counts as confirmed once the user has added it.
						await ServiceRef.KycService.ReviewRequests.AnswerAsync(e.PetitionId, true);

						PendingPeerReview Review = new()
						{
							ApplicationId = ReviewedIdentity.Id,
							ApplicationXml = s,
							ReviewerId = ReviewerIdentity.Id,
							ReviewerXml = XmppService.SerializeIdentity(ReviewerIdentity) ?? string.Empty,
							Signature = Convert.ToBase64String(e.Signature),
							Received = DateTime.UtcNow
						};

						await this.KeepAndOfferPeerReviewAsync(Review, ReviewedIdentity, ReviewerIdentity);
					}
				}
				catch (Exception ex)
				{
					ServiceRef.LogService.LogException(ex);
					await ServiceRef.AlertService.ShowExceptionAsync(ex,
						ServiceRef.Localizer[nameof(AppResources.AlertPetitionReviewNotAddedTitle)]);
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		#region Kept peer reviews

		/// <inheritdoc/>
		public async Task OfferPendingPeerReviewsAsync()
		{
			await this.OfferPendingPeerReviewsAsync(false);
		}

		/// <summary>
		/// How a run of offers of kept peer reviews ended.
		/// </summary>
		private enum PeerReviewOfferRun
		{
			/// <summary>
			/// Every review was offered, or the user put the rest off.
			/// </summary>
			Finished,

			/// <summary>
			/// A review wasn't offered, because something else was on screen.
			/// </summary>
			ScreenBusy,

			/// <summary>
			/// Nothing was offered, because another offer was open.
			/// </summary>
			GateBusy
		}

		/// <summary>
		/// Keeps an accepted peer review on the phone, and offers to add it to the user's ID application. It is saved first,
		/// under the short store lock only, so it is kept even while another offer is open and the app is closed. It is then
		/// offered when no other offer is open and nothing else is on screen, or else left to the next offer.
		/// </summary>
		/// <param name="Review">The review.</param>
		/// <param name="ReviewedIdentity">The application as it was reviewed.</param>
		/// <param name="ReviewerIdentity">The identity of the person who reviewed it.</param>
		private async Task KeepAndOfferPeerReviewAsync(PendingPeerReview Review, LegalIdentity ReviewedIdentity, LegalIdentity ReviewerIdentity)
		{
			// Kept as if put off, so it survives until the user has added it.
			string ReviewKey = PendingPeerReviews.Key(Review);
			DateTime Saved = DateTime.UtcNow;
			await UpdatePendingPeerReviewsAsync(Pending => PendingPeerReviews.Apply(Pending, Review, PeerReviewOutcome.Later));

			await peerReviewOfferGate.WaitAsync();
			try
			{
				if (!await WaitUntilQuietAsync(false))
					return;

				// Another offer may have asked about it, added it or dropped it while this one waited.
				if (this.offeredPeerReviews.TryGetValue(ReviewKey, out DateTime Asked) && Asked >= Saved)
					return;

				IReadOnlyList<PendingPeerReview> Pending = await UpdatePendingPeerReviewsAsync(Kept => Kept);

				if (Pending.Any(Kept => string.Equals(PendingPeerReviews.Key(Kept), ReviewKey, StringComparison.Ordinal)))
					await this.OfferPeerReviewAsync(Review, ReviewedIdentity, ReviewerIdentity, false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				peerReviewOfferGate.Release();
			}
		}

		/// <summary>
		/// Offers the kept peer reviews of the user's current application, one at a time, and drops those of other
		/// applications. Nothing is offered while another offer is open. When the user puts one off, isn't online, doesn't
		/// confirm, or adding it fails, the rest wait too.
		/// </summary>
		/// <param name="IsAutomatic">If the app offers by itself: each review is then offered once while the app runs, and only
		/// over the main page. A page about the application offers again, but not within a few minutes of the user choosing
		/// to add it later.</param>
		/// <returns>How the run ended.</returns>
		private async Task<PeerReviewOfferRun> OfferPendingPeerReviewsAsync(bool IsAutomatic)
		{
			if (!await peerReviewOfferGate.WaitAsync(0))
				return PeerReviewOfferRun.GateBusy;

			try
			{
				string? ApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;
				IReadOnlyList<PendingPeerReview> Pending = await UpdatePendingPeerReviewsAsync(
					Kept => PendingPeerReviews.ForApplication(Kept, ApplicationId));

				Pending = IsAutomatic
					? PendingPeerReviews.ToOffer(Pending, this.offeredPeerReviews, DateTime.UtcNow, null)
					: PendingPeerReviews.ToOffer(Pending, this.laterPeerReviews, DateTime.UtcNow, peerReviewQuietPeriod);

				foreach (PendingPeerReview Review in Pending)
				{
					PeerReviewOutcome Outcome = await this.OfferPeerReviewAsync(Review, null, null, IsAutomatic);

					if (Outcome == PeerReviewOutcome.NotShown)
						return PeerReviewOfferRun.ScreenBusy;

					if (PendingPeerReviews.StopsBatch(Outcome))
						break;
				}

				return PeerReviewOfferRun.Finished;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return PeerReviewOfferRun.Finished;
			}
			finally
			{
				peerReviewOfferGate.Release();
			}
		}

		/// <summary>
		/// Offers kept peer reviews by itself once after the app is opened and connected, when its main page shows and nothing
		/// else is open on it. If that doesn't happen within a while, it tries again the next time the app connects.
		/// </summary>
		private void StartPeerReviewOffer()
		{
			if (Interlocked.Exchange(ref this.offersPeerReviewsWhenConnected, 0) == 0)
				return;

			RunInBackground(this.OfferPendingPeerReviewsWhenReadyAsync);
		}

		/// <summary>
		/// Waits until the app's main page shows with nothing open on it, so the offer doesn't cover starting up, unlocking,
		/// a sheet or a PIN prompt, and then offers the kept peer reviews not yet offered while the app runs.
		/// </summary>
		private async Task OfferPendingPeerReviewsWhenReadyAsync()
		{
			string? ApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;
			string? Json = await ServiceRef.SettingsService.RestoreStringState(pendingPeerReviewsKey);
			IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.ForApplication(PendingPeerReviews.Deserialize(Json), ApplicationId);

			if (PendingPeerReviews.ToOffer(Pending, this.offeredPeerReviews, DateTime.UtcNow, null).Count == 0)
				return;

			for (int i = 0; i < peerReviewReadyChecks; i++)
			{
				// A busy screen or another open offer waits for the next check.
				if (await IsQuietAsync(true) && await this.OfferPendingPeerReviewsAsync(true) == PeerReviewOfferRun.Finished)
					return;

				await Task.Delay(peerReviewReadyInterval);
			}

			Interlocked.Exchange(ref this.offersPeerReviewsWhenConnected, 1);
		}

		/// <summary>
		/// Waits a while for nothing else to be open on screen, such as a sheet or a PIN prompt.
		/// </summary>
		/// <param name="RequireMainPage">If the app's main page must also show.</param>
		/// <returns>If the screen became quiet. If not, the offer is left to the next one.</returns>
		private static async Task<bool> WaitUntilQuietAsync(bool RequireMainPage)
		{
			for (int i = 0; i < peerReviewReadyChecks; i++)
			{
				if (await IsQuietAsync(RequireMainPage))
					return true;

				await Task.Delay(peerReviewReadyInterval);
			}

			return false;
		}

		/// <summary>
		/// Checks that no popup, sheet or PIN prompt is open, and if asked, that the app's main page shows.
		/// </summary>
		/// <param name="RequireMainPage">If the app's main page must show.</param>
		/// <returns>If an offer may be shown now.</returns>
		private static Task<bool> IsQuietAsync(bool RequireMainPage)
		{
			return MainThread.InvokeOnMainThreadAsync(() =>
				!ServiceRef.PopupService.HasOpenPopups &&
				(!RequireMainPage || ServiceRef.NavigationService.CurrentPage is MainPage));
		}

		/// <summary>
		/// Drops the kept peer reviews that aren't for the user's current application. The application is read while the
		/// reviews are, so a change made at the same moment isn't missed.
		/// </summary>
		private static async Task DropPeerReviewsOfOtherApplicationsAsync()
		{
			await UpdatePendingPeerReviewsAsync(Kept => PendingPeerReviews.ForApplication(Kept, ServiceRef.TagProfile.IdentityApplication?.Id));
		}

		/// <summary>
		/// Offers to add a kept peer review to the user's ID application, and keeps or drops it afterwards. Adding it signs
		/// with the user's keys, so the user chooses to add it and then confirms with a fresh PIN or a strong fingerprint or
		/// face check, once. The user is told when the review was added, that it is kept and can be added later, that it
		/// needs a connection, or that it can't be added and they can ask someone to review the application. A review the
		/// server already had is dropped without a word. The caller holds <see cref="peerReviewOfferGate"/>.
		/// </summary>
		/// <param name="Review">The kept review.</param>
		/// <param name="ReviewedIdentity">The application as it was reviewed, or null to read it from the kept review.</param>
		/// <param name="ReviewerIdentity">The reviewer's identity, or null to read it from the kept review.</param>
		/// <param name="RequireMainPage">If the offer is only shown over the app's main page.</param>
		/// <returns>What happened.</returns>
		private async Task<PeerReviewOutcome> OfferPeerReviewAsync(PendingPeerReview Review, LegalIdentity? ReviewedIdentity,
			LegalIdentity? ReviewerIdentity, bool RequireMainPage)
		{
			PeerReviewOutcome Outcome;
			string? ReviewerName = null;

			try
			{
				(Outcome, ReviewerName) = await this.TryAddPeerReviewAsync(Review, ReviewedIdentity, ReviewerIdentity, RequireMainPage);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Outcome = PeerReviewOutcome.Failed;
			}

			await UpdatePendingPeerReviewsAsync(Pending => PendingPeerReviews.Apply(Pending, Review, Outcome));

			string ReviewKey = PendingPeerReviews.Key(Review);
			if (PendingPeerReviews.StartsQuietPeriod(Outcome))
				this.laterPeerReviews[ReviewKey] = DateTime.UtcNow;
			else if (!PendingPeerReviews.KeepsQuietPeriod(Outcome))
				this.laterPeerReviews.TryRemove(ReviewKey, out _);

			string Accepted = ServiceRef.Localizer[nameof(AppResources.PeerReviewAccepted)];
			string NoConnection = ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)];
			string NotAdded = ServiceRef.Localizer[nameof(AppResources.AlertPetitionReviewNotAddedTitle)];

			// A review that is kept or added is a notice. One that waits for the connection, or can't be added, is an error.
			(string Title, string Message, bool IsError)? Notice = Outcome switch
			{
				PeerReviewOutcome.Added => (Accepted, ServiceRef.Localizer[nameof(AppResources.PeerReviewAdded)].Value, false),
				PeerReviewOutcome.Later or PeerReviewOutcome.NotConfirmed or PeerReviewOutcome.Failed =>
					(Accepted, ServiceRef.Localizer[nameof(AppResources.PeerReviewKept)].Value, false),
				PeerReviewOutcome.Offline => (NoConnection, ServiceRef.Localizer[nameof(AppResources.PeerReviewOffline)].Value, true),
				PeerReviewOutcome.Refused or PeerReviewOutcome.Unusable => (NotAdded, ReviewerName is null
					? ServiceRef.Localizer[nameof(AppResources.PeerReviewCantBeAddedUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.PeerReviewCantBeAdded), ReviewerName].Value, true),
				_ => null
			};

			if (Notice.HasValue)
			{
				if (Notice.Value.IsError)
					await ServiceRef.AlertService.ShowErrorAsync(Notice.Value.Title, Notice.Value.Message);
				else
					await ServiceRef.AlertService.ShowNoticeAsync(Notice.Value.Title, Notice.Value.Message);
			}

			return Outcome;
		}

		/// <summary>
		/// Asks the user to add a peer review to the ID application, has them confirm, and adds it. The user is only asked
		/// while the app is online and nothing else is on screen, and the connection is checked again before the PIN.
		/// </summary>
		/// <param name="Review">The kept review.</param>
		/// <param name="Reviewed">The application as it was reviewed, or null to read it from the kept review.</param>
		/// <param name="Reviewer">The reviewer's identity, or null to read it from the kept review.</param>
		/// <param name="RequireMainPage">If the user is only asked over the app's main page.</param>
		/// <returns>What happened, and the reviewer's name when it is known. A review that isn't for the current application
		/// is discarded; one that can't be read or checked is unusable.</returns>
		private async Task<(PeerReviewOutcome Outcome, string? ReviewerName)> TryAddPeerReviewAsync(PendingPeerReview Review,
			LegalIdentity? Reviewed, LegalIdentity? Reviewer, bool RequireMainPage)
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			if (Application is null || !string.Equals(Application.Id, Review.ApplicationId, StringComparison.OrdinalIgnoreCase))
				return (PeerReviewOutcome.Discarded, null);

			LegalIdentity ReviewedIdentity;
			LegalIdentity ReviewerIdentity;
			byte[] Signature;

			try
			{
				ReviewedIdentity = Reviewed ?? LegalIdentity.Parse(Review.ApplicationXml);
				ReviewerIdentity = Reviewer ?? LegalIdentity.Parse(Review.ReviewerXml);
				Signature = Convert.FromBase64String(Review.Signature);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return (PeerReviewOutcome.Unusable, null);
			}

			string? ReviewerName = await GetKnownPersonNameAsync(ReviewerIdentity.GetJid(), ReviewerIdentity, ReviewerIdentity.Id);

			// A review read back from the phone is checked again, so only a review the reviewer signed is ever added.
			if (Reviewed is null && !IsPeerReviewSignatureValid(ReviewedIdentity, ReviewerIdentity, Signature))
			{
				ServiceRef.LogService.LogWarning("A kept peer review no longer checks out, and was dropped.");
				return (PeerReviewOutcome.Unusable, ReviewerName);
			}

			// Checked right before asking, so the question never covers a sheet or a PIN prompt, and never asks while offline.
			if (!ServiceRef.XmppService.IsOnline || !await IsQuietAsync(RequireMainPage))
				return (PeerReviewOutcome.NotShown, ReviewerName);

			this.offeredPeerReviews[PendingPeerReviews.Key(Review)] = DateTime.UtcNow;

			// A review service signs with its own legal ID, so its review is named after the service the user chose.
			Kyc.KycReviewRequest? Service = await ServiceRef.KycService.ReviewRequests.ServiceOfReviewerAsync(Review.ApplicationId, Review.ReviewerId);
			string? ServiceName = Service?.Name;
			string? ConfirmedBy = string.IsNullOrWhiteSpace(ServiceName) ? ReviewerName : ServiceName;

			bool Add = await ServiceRef.Provider.GetRequiredService<Kyc.IKycReviewPrompt>().AskToAddConfirmationAsync(ConfirmedBy);

			if (!Add)
				return (PeerReviewOutcome.Later, ReviewerName);

			// Nothing is signed when the review can't be sent.
			if (!ServiceRef.XmppService.IsOnline)
				return (PeerReviewOutcome.Offline, ReviewerName);

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.SignApplication, true))
				return (PeerReviewOutcome.NotConfirmed, ReviewerName);

			try
			{
				await ServiceRef.NetworkService.TryRequest(async () =>
				{
					LegalIdentity Updated = await ServiceRef.XmppService.AddPeerReviewIdAttachment(ReviewedIdentity, ReviewerIdentity, Signature);
					await ServiceRef.TagProfile.IncrementNrPeerReviews();
					return Updated;
				}, true, false);

				// Added, so the server counts it: only now is the request to that person or service confirmed.
				try
				{
					await ServiceRef.KycService.ReviewRequests.AddedAsync(Review.ApplicationId, Review.ReviewerId);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}

				return (PeerReviewOutcome.Added, ReviewerName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				bool Refusal = IsServerRefusal(Ex, out string? ErrorText);
				return (PendingPeerReviews.OutcomeOfError(Refusal, ErrorText), ReviewerName);
			}
		}

		/// <summary>
		/// Checks if an error is the server refusing the review: Forbidden, Bad request, Item not found or Not allowed. These
		/// are final. Every other error, such as a lost connection, a timeout, a failed upload or a server error that can
		/// pass, is not.
		/// </summary>
		/// <param name="Error">The error.</param>
		/// <param name="ErrorText">The text of the error, which tells a review the server already has apart.</param>
		/// <returns>If the server refused the review.</returns>
		private static bool IsServerRefusal(Exception Error, out string? ErrorText)
		{
			Exception Inner = Error;
			while (Inner is AggregateException Aggregate && Aggregate.InnerException is not null)
				Inner = Aggregate.InnerException;

			ErrorText = Inner.Message;
			return Inner is ForbiddenException or BadRequestException or ItemNotFoundException or NotAllowedException;
		}

		/// <summary>
		/// Checks the reviewer's signature of an application.
		/// </summary>
		/// <param name="ReviewedIdentity">The application as it was reviewed.</param>
		/// <param name="ReviewerIdentity">The reviewer's identity.</param>
		/// <param name="Signature">The reviewer's signature.</param>
		/// <returns>If the signature is valid.</returns>
		private static bool IsPeerReviewSignatureValid(LegalIdentity ReviewedIdentity, LegalIdentity ReviewerIdentity, byte[] Signature)
		{
			try
			{
				StringBuilder Xml = new();
				ReviewedIdentity.Serialize(Xml, true, true, true, true, true, true, true);
				byte[] Data = Encoding.UTF8.GetBytes(Xml.ToString());

				return ServiceRef.XmppService.ValidateSignature(ReviewerIdentity, Data, Signature) == true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Reads the kept peer reviews, changes them, and saves them again if they changed. Only the read, change and save
		/// hold <see cref="peerReviewStoreLock"/>, never an offer, so an arriving review is saved at once.
		/// </summary>
		/// <param name="Change">The change.</param>
		/// <returns>The kept reviews afterwards.</returns>
		private static async Task<IReadOnlyList<PendingPeerReview>> UpdatePendingPeerReviewsAsync(
			Func<IReadOnlyList<PendingPeerReview>, IReadOnlyList<PendingPeerReview>> Change)
		{
			await peerReviewStoreLock.WaitAsync();
			try
			{
				string? Json = await ServiceRef.SettingsService.RestoreStringState(pendingPeerReviewsKey);
				IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.Deserialize(Json);
				IReadOnlyList<PendingPeerReview> Updated = Change(Pending);

				if (Updated.SequenceEqual(Pending) && (Updated.Count > 0 || string.IsNullOrEmpty(Json)))
					return Updated;

				if (Updated.Count == 0)
					await ServiceRef.SettingsService.RemoveState(pendingPeerReviewsKey);
				else
					await ServiceRef.SettingsService.SaveState(pendingPeerReviewsKey, PendingPeerReviews.Serialize(Updated));

				return Updated;
			}
			finally
			{
				peerReviewStoreLock.Release();
			}
		}

		#endregion

		/// <summary>
		/// Marks the notifications of a petition answered, so it leaves Needs you. Only that requester's request of that kind
		/// is marked, because whoever sends a petition chooses its ID.
		/// </summary>
		/// <param name="Kind">The kind of request.</param>
		/// <param name="RequestorFullJid">The address of the one who asked.</param>
		/// <param name="PetitionId">The petition ID.</param>
		private static async Task MarkPetitionAnsweredAsync(NotificationRequestKind Kind, string? RequestorFullJid, string? PetitionId)
		{
			if (string.IsNullOrEmpty(PetitionId) || string.IsNullOrEmpty(RequestorFullJid))
				return;

			try
			{
				await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(Kind, RequestorFullJid, PetitionId,
					CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets if a contract no longer waits for the user to answer an invitation to it: it was deleted, the user has signed
		/// it, here or on another phone, or it can no longer be signed.
		/// </summary>
		/// <param name="Result">The contract as just read from the server.</param>
		/// <returns>If its invitations are answered.</returns>
		private static bool InvitationHasEnded(ContractRefreshResult Result)
		{
			if (Result.Status == ContractRefreshStatus.Deleted)
				return true;

			ContractReference? Ref = Result.Reference;
			return Ref is not null && (Ref.HasSigned || Ref.IsDeletedOnServer ||
				Ref.State is ContractState.Obsoleted or ContractState.Deleted or ContractState.Failed or ContractState.Rejected);
		}

		/// <summary>
		/// Marks the invitations to sign a contract answered, so they leave Needs you.
		/// </summary>
		/// <param name="ContractId">The contract's ID.</param>
		private static async Task MarkInvitationsAnsweredAsync(string ContractId)
		{
			try
			{
				await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(
					NotificationRequestKind.ContractInvitation, null, ContractId, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static string ToBareJid(string Jid)
		{
			if (string.IsNullOrWhiteSpace(Jid))
				return Jid;

			int SlashIndex = Jid.IndexOf('/');
			return SlashIndex > -1 ? Jid.Substring(0, SlashIndex) : Jid;
		}

		private Task Contracts_ConnectionStateChanged(object _, XmppState NewState)
		{
			if (NewState == XmppState.Connected && ServiceRef.TagProfile.LegalIdentity is not null)
				this.StartSync(false);

			if (NewState == XmppState.Connected)
				this.StartPeerReviewOffer();

			return Task.CompletedTask;
		}

		private void TagProfile_OnPropertiesChanged(object? Sender, EventArgs e)
		{
			string? ApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;
			if (!string.Equals(ApplicationId, this.lastApplicationId, StringComparison.OrdinalIgnoreCase))
			{
				// Kept peer reviews were made for the application they reviewed, so they go when it does.
				this.lastApplicationId = ApplicationId;
				RunInBackground(DropPeerReviewsOfOtherApplicationsAsync);
			}

			string? LegalId = ServiceRef.TagProfile.LegalIdentity?.Id;
			if (string.IsNullOrEmpty(LegalId) || string.Equals(LegalId, this.lastLegalId, StringComparison.OrdinalIgnoreCase))
				return;

			this.lastLegalId = LegalId;

			// A new identity, for example after keys were imported during onboarding. Read the contracts it takes part in.
			if (ServiceRef.XmppService.IsOnline)
				this.StartSync(true);
		}

		private void StartSync(bool Force)
		{
			RunInBackground(() => ServiceRef.ContractSyncService.SyncAsync(Force, CancellationToken.None));
		}

		/// <summary>
		/// Runs work outside the XMPP event handler, so a server request made by the work can't hold up incoming messages.
		/// </summary>
		/// <param name="Action">The work.</param>
		private static void RunInBackground(Func<Task> Action)
		{
			_ = Task.Run(async () =>
			{
				try
				{
					await Action();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}

		private Task Contracts_ContractSigned(object? Sender, ContractSignedEventArgs e)
		{
			RunInBackground(async () =>
			{
				ContractReference? Before = await ServiceRef.ContractStore.GetAsync(e.ContractId);
				ContractRefreshResult Result = await ServiceRef.ContractSyncService.RefreshAsync(e.ContractId, ContractOrigin.Event, false, CancellationToken.None);

				if (IsMyLegalId(e.LegalId) || InvitationHasEnded(Result))
					await MarkInvitationsAnsweredAsync(e.ContractId);

				if (Result.Status == ContractRefreshStatus.Deleted)
				{
					if (Before is not null)
						await this.NotifyDeletedAsync(e.ContractId, Before);
				}
				else if (Result.Status == ContractRefreshStatus.Updated && Result.Reference is not null && !IsMyLegalId(e.LegalId))
					await this.NotifySignedAsync(Result.Reference, Result.Contract, e.LegalId, e.Role);
			});

			return Task.CompletedTask;
		}

		private Task Contracts_ContractUpdated(object? Sender, ContractReferenceEventArgs e)
		{
			RunInBackground(async () =>
			{
				ContractReference? Before = await ServiceRef.ContractStore.GetAsync(e.ContractId);
				ContractRefreshResult Result = await ServiceRef.ContractSyncService.RefreshAsync(e.ContractId, ContractOrigin.Event, false, CancellationToken.None);

				if (InvitationHasEnded(Result))
					await MarkInvitationsAnsweredAsync(e.ContractId);

				if (Result.Status == ContractRefreshStatus.Deleted)
				{
					if (Before is not null)
						await this.NotifyDeletedAsync(e.ContractId, Before);
				}
				else if (Result.Status == ContractRefreshStatus.Updated && Result.Reference is not null)
					await this.NotifyUpdatedAsync(Result.Reference);
			});

			return Task.CompletedTask;
		}

		private Task Contracts_ContractCreated(object? Sender, ContractReferenceEventArgs e)
		{
			// Created by the user's own account, for example on another device. Stored without a notification.
			RunInBackground(() => ServiceRef.ContractSyncService.RefreshAsync(e.ContractId, ContractOrigin.Created, true, CancellationToken.None));
			return Task.CompletedTask;
		}

		private Task Contracts_ContractDeleted(object? Sender, ContractReferenceEventArgs e)
		{
			RunInBackground(async () =>
			{
				ContractReference? Before = await ServiceRef.ContractStore.GetAsync(e.ContractId);
				await ServiceRef.ContractStore.MarkDeletedAsync(e.ContractId);
				await MarkInvitationsAnsweredAsync(e.ContractId);

				// When the user deleted the contract, the row is already gone, and nothing is said.
				if (Before is not null)
					await this.NotifyDeletedAsync(e.ContractId, Before);
			});

			return Task.CompletedTask;
		}

		private Task Contracts_ContractProposalReceived(object? Sender, ContractProposalEventArgs e)
		{
			RunInBackground(() => this.HandleInvitationAsync(e));
			return Task.CompletedTask;
		}

		/// <summary>
		/// Keeps an invitation to sign a contract, with the contract when it can be read, and tells the user about it.
		/// Nothing opens by itself.
		/// </summary>
		/// <param name="e">The invitation.</param>
		private async Task HandleInvitationAsync(ContractProposalEventArgs e)
		{
			Contract? Contract = null;

			try
			{
				Contract = await ServiceRef.XmppService.GetContract(e.ContractId);
			}
			catch (ForbiddenException)
			{
				// Access may not have been granted yet. The invitation is kept without the contract.
			}
			catch (ItemNotFoundException)
			{
				return;
			}
			catch (Exception Ex)
			{
				if (!ContractSyncService.IsConnectionError(Ex))
					ServiceRef.LogService.LogException(Ex);
			}

			if (Contract?.State == ContractState.Deleted)
				return;

			ContractInvitation Invitation = new(e.ContractId, e.Role, e.FromBareJID, e.MessageText, DateTime.UtcNow);
			ContractReference Ref = await ServiceRef.ContractStore.RecordInvitationAsync(Invitation, Contract);

			string Sender = await GetPersonNameAsync(e.FromBareJID, null, null);
			string Title = Ref.ContractLoaded
				? ServiceRef.Localizer[nameof(AppResources.NotificationInvitationTitle), GetContractName(Ref, e.ContractId)]
				: ServiceRef.Localizer[nameof(AppResources.NotificationInvitationTitleUnnamed)];
			string Body = string.IsNullOrEmpty(e.Role)
				? ServiceRef.Localizer[nameof(AppResources.NotificationInvitationBodyNoRole), Sender]
				: ServiceRef.Localizer[nameof(AppResources.NotificationInvitationBody), Sender, e.Role];

			NotificationIntent Intent = CreateContractIntent(e.ContractId, Title, Body);
			Intent.Extras["role"] = e.Role ?? string.Empty;
			Intent.Extras["fromJid"] = e.FromBareJID ?? string.Empty;
			Intent.Extras["message"] = e.MessageText ?? string.Empty;
			Intent.Extras["kind"] = "invitation";

			await AddNotificationAsync(Intent, null);
			await this.ShowToastAsync(Intent);
		}

		private Task Contracts_PetitionForContractReceived(object? Sender, ContractPetitionEventArgs e)
		{
			RunInBackground(() => this.HandleContractPetitionAsync(e));
			return Task.CompletedTask;
		}

		/// <summary>
		/// Tells the user that someone asks to see one of their contracts. The request is answered from the petition page.
		/// </summary>
		/// <param name="e">The request.</param>
		private async Task HandleContractPetitionAsync(ContractPetitionEventArgs e)
		{
			ContractReference? Ref = await ServiceRef.ContractStore.GetAsync(e.RequestedContractId);
			string Requester = await GetPersonNameAsync(ToBareJid(e.RequestorBareJid), e.RequestorIdentity, null);
			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationContractPetitionTitle), Requester, GetContractName(Ref, e.RequestedContractId)];
			string Body = string.IsNullOrWhiteSpace(e.Purpose)
				? ServiceRef.Localizer[nameof(AppResources.NotificationPetitionContractBody)]
				: e.Purpose;

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Petitions,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenPetition,
				EntityId = e.RequestorBareJid,
				CorrelationId = e.PetitionId,
				Presentation = NotificationPresentation.StoreOnly
			};

			Intent.Extras["contractId"] = e.RequestedContractId ?? string.Empty;
			Intent.Extras["petitionId"] = e.PetitionId ?? string.Empty;
			Intent.Extras["requestorIdentityId"] = e.RequestorIdentity?.Id ?? string.Empty;
			Intent.Extras["purpose"] = e.Purpose ?? string.Empty;

			await AddNotificationAsync(Intent, XmppService.SerializeIdentity(e.RequestorIdentity));
			await this.ShowToastAsync(Intent);
		}

		private Task Contracts_PetitionedContractResponseReceived(object? Sender, ContractPetitionResponseEventArgs e)
		{
			if (string.IsNullOrEmpty(e.PetitionId) || !this.contractPetitions.TryRemove(e.PetitionId, out string? ContractId))
				return Task.CompletedTask;

			RunInBackground(() => this.HandleContractAccessAnswerAsync(ContractId, e.Response));
			return Task.CompletedTask;
		}

		/// <summary>
		/// Handles the answer to a request to see a contract. The contract that comes with the answer isn't decrypted, so
		/// it is read again. When the request was declined, the contract that came with the answer is dropped.
		/// </summary>
		/// <param name="ContractId">The ID of the requested contract.</param>
		/// <param name="Accepted">If the request was accepted.</param>
		private async Task HandleContractAccessAnswerAsync(string ContractId, bool Accepted)
		{
			if (!Accepted)
			{
				await ServiceRef.AlertService.ShowNoticeAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionContractAccessDeclinedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionContractAccessDeclinedBody)]);
				return;
			}

			ContractRefreshResult Result = await ServiceRef.ContractSyncService.RefreshAsync(ContractId, ContractOrigin.Opened, false, CancellationToken.None);
			if (Result.Contract is null)
				return;

			ViewContractViewModel? OpenPage = await MainThread.InvokeOnMainThreadAsync(() =>
				ServiceRef.NavigationService.CurrentPage is ViewContractPage { BindingContext: ViewContractViewModel ViewModel } &&
				string.Equals(ViewModel.Contract?.ContractId, ContractId, StringComparison.OrdinalIgnoreCase) ? ViewModel : null);

			if (OpenPage is not null)
			{
				await OpenPage.ShowAccessGrantedContractAsync(Result.Contract);
				return;
			}

			string Name = Result.Reference is not null ? GetContractName(Result.Reference, ContractId) : await ContractModel.GetCategory(Result.Contract) ?? ContractId;
			NotificationIntent Intent = CreateContractIntent(ContractId,
				ServiceRef.Localizer[nameof(AppResources.NotificationContractAccessGrantedTitle), Name],
				ServiceRef.Localizer[nameof(AppResources.NotificationContractAccessGrantedBody)]);

			await AddNotificationAsync(Intent, null);
			await this.ShowToastAsync(Intent);
		}

		#region Notifications and toasts

		private async Task NotifySignedAsync(ContractReference Ref, Contract? Contract, string? LegalId, string? Role)
		{
			string? BareJid = Contract?.ClientSignatures?.FirstOrDefault(Signature =>
				string.Equals(Signature.LegalId, LegalId, StringComparison.OrdinalIgnoreCase))?.BareJid;

			string Signer = await GetPersonNameAsync(BareJid, null, LegalId);
			string Name = GetContractName(Ref, Ref.ContractId?.Value ?? string.Empty);
			string Body = string.IsNullOrEmpty(Role)
				? ServiceRef.Localizer[nameof(AppResources.NotificationContractSignedByBodyNoRole), Signer]
				: ServiceRef.Localizer[nameof(AppResources.NotificationContractSignedByBody), Signer, Role];

			NotificationIntent Intent = CreateContractIntent(Ref.ContractId?.Value ?? string.Empty,
				ServiceRef.Localizer[nameof(AppResources.NotificationContractWasSignedTitle), Name], Body);

			await AddNotificationAsync(Intent, null);
		}

		private async Task NotifyUpdatedAsync(ContractReference Ref)
		{
			string Name = GetContractName(Ref, Ref.ContractId?.Value ?? string.Empty);
			string Title = Ref.State == ContractState.Obsoleted
				? ServiceRef.Localizer[nameof(AppResources.NotificationContractWasWithdrawnTitle), Name]
				: ServiceRef.Localizer[nameof(AppResources.NotificationContractWasUpdatedTitle), Name];

			NotificationIntent Intent = CreateContractIntent(Ref.ContractId?.Value ?? string.Empty, Title,
				ServiceRef.Localizer[nameof(AppResources.NotificationContractUpdatedBody)]);

			await AddNotificationAsync(Intent, null);
		}

		private async Task NotifyDeletedAsync(string ContractId, ContractReference Before)
		{
			string Name = GetContractName(Before, ContractId);
			NotificationIntent Intent = CreateContractIntent(ContractId,
				ServiceRef.Localizer[nameof(AppResources.NotificationContractWasDeletedTitle), Name],
				ServiceRef.Localizer[nameof(AppResources.NotificationContractDeletedBody)]);

			Intent.Extras["kind"] = "deleted";

			await AddNotificationAsync(Intent, null);
		}

		private static NotificationIntent CreateContractIntent(string ContractId, string Title, string Body)
		{
			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Contracts,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenContract,
				EntityId = ContractId,
				CorrelationId = ContractId,
				Presentation = NotificationPresentation.StoreOnly
			};

			Intent.Extras["contractId"] = ContractId;
			return Intent;
		}

		private static async Task AddNotificationAsync(NotificationIntent Intent, string? RawPayload)
		{
			try
			{
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				await NotificationService.AddAsync(Intent, NotificationSource.Xmpp, RawPayload, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows a notification as a toast, when the app is in the foreground. Tapping the toast opens what the notification
		/// points to, and marks it as handled.
		/// </summary>
		/// <param name="Intent">The notification.</param>
		private async Task ShowToastAsync(NotificationIntent Intent)
		{
			try
			{
				NotificationToastView? Toast = await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Application.Current is null || Application.Current.Windows.Count == 0 || ServiceRef.NavigationService.CurrentPage is null)
						return null;

					return new NotificationToastView(Intent.Title, Intent.Body, () => this.OnToastTappedAsync(Intent));
				});

				if (Toast is null)
					return;

				await ServiceRef.ToastService.ShowAsync(Toast, new ToastOptions()
				{
					Duration = TimeSpan.FromSeconds(6)
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private async Task OnToastTappedAsync(NotificationIntent Intent)
		{
			try
			{
				await ServiceRef.ToastService.HideAsync();
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				if (!await NotificationService.OpenEventAsync(Intent.Channel, Intent.Action, Intent.CorrelationId, Intent.EntityId, CancellationToken.None))
					await ServiceRef.Provider.GetRequiredService<INotificationIntentRouter>().RouteAsync(Intent, true, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Removes stored notifications for a contract or a petition.
		/// </summary>
		/// <param name="Channel">The notification channel.</param>
		/// <param name="CorrelationId">The correlation ID: a contract ID or a petition ID.</param>
		private static async Task DeleteNotificationsAsync(string Channel, string CorrelationId)
		{
			try
			{
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				IReadOnlyList<NotificationRecord> Records = await NotificationService.GetAsync(new NotificationQuery()
				{
					Channels = [Channel]
				}, CancellationToken.None);

				List<string> Ids = [];
				foreach (NotificationRecord Record in Records)
				{
					if (string.Equals(Record.CorrelationId, CorrelationId, StringComparison.OrdinalIgnoreCase) ||
						string.Equals(Record.EntityId, CorrelationId, StringComparison.OrdinalIgnoreCase))
					{
						Ids.Add(Record.Id);
					}
				}

				if (Ids.Count > 0)
					await NotificationService.DeleteAsync(Ids, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets the name a notification uses for a contract: its title, else the names of the other parties, else its ID.
		/// </summary>
		private static string GetContractName(ContractReference? Ref, string ContractId)
		{
			if (Ref?.ContractLoaded == true)
			{
				if (!string.IsNullOrWhiteSpace(Ref.Category))
					return Ref.Category;

				if (!string.IsNullOrWhiteSpace(Ref.Name))
					return Ref.Name;
			}

			return ContractId;
		}

		/// <summary>
		/// Gets the name a notification uses for a person: from contacts, else from their identity, else their bare JID.
		/// </summary>
		/// <param name="BareJid">The person's bare JID, if known.</param>
		/// <param name="Identity">The person's legal identity, if known.</param>
		/// <param name="LegalId">The person's legal ID, if known.</param>
		/// <returns>A display name.</returns>
		private static async Task<string> GetPersonNameAsync(string? BareJid, LegalIdentity? Identity, string? LegalId)
		{
			try
			{
				if (!string.IsNullOrEmpty(BareJid))
				{
					ContactInfo? Info = await ContactInfo.FindByBareJid(BareJid);
					if (!string.IsNullOrEmpty(Info?.FriendlyName))
						return Info.FriendlyName;
				}

				if (!string.IsNullOrEmpty(LegalId))
				{
					ContactInfo? Info = await ContactInfo.FindByLegalId(LegalId);
					if (!string.IsNullOrEmpty(Info?.FriendlyName))
						return Info.FriendlyName;

					Identity ??= Info?.LegalIdentity;
				}

				if (Identity is not null)
				{
					string Name = ContactInfo.GetFriendlyName(Identity);
					if (!string.IsNullOrEmpty(Name))
						return Name;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			if (!string.IsNullOrEmpty(BareJid))
				return BareJid;

			return LegalId ?? string.Empty;
		}

		/// <summary>
		/// Gets the name a prompt uses for a person: from contacts, else from their identity. An address or an ID isn't a
		/// name, so null is returned when only those are known, and the prompt is worded without a name.
		/// </summary>
		/// <param name="BareJid">The person's bare JID, if known.</param>
		/// <param name="Identity">The person's legal identity, if known.</param>
		/// <param name="LegalId">The person's legal ID, if known.</param>
		/// <returns>The name, or null.</returns>
		private static async Task<string?> GetKnownPersonNameAsync(string? BareJid, LegalIdentity? Identity, string? LegalId)
		{
			try
			{
				if (!string.IsNullOrEmpty(BareJid))
				{
					ContactInfo? Info = await ContactInfo.FindByBareJid(BareJid);
					string? Name = Info?.FriendlyName;

					if (IsPlainName(Name, BareJid, LegalId))
						return Name;
				}

				if (!string.IsNullOrEmpty(LegalId))
				{
					ContactInfo? Info = await ContactInfo.FindByLegalId(LegalId);
					string? Name = Info?.FriendlyName;

					if (IsPlainName(Name, BareJid, LegalId))
						return Name;

					Identity ??= Info?.LegalIdentity;
				}

				if (Identity is not null)
				{
					string Name = ContactInfo.GetFriendlyName(Identity);

					if (IsPlainName(Name, BareJid, Identity.Id))
						return Name;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return null;
		}

		/// <summary>
		/// Checks if a name is a name a person would recognize, rather than an address or an ID.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <param name="BareJid">The person's bare JID, if known.</param>
		/// <param name="LegalId">The person's legal ID, if known.</param>
		/// <returns>If it is a plain name.</returns>
		private static bool IsPlainName([NotNullWhen(true)] string? Name, string? BareJid, string? LegalId)
		{
			if (string.IsNullOrWhiteSpace(Name))
				return false;

			if (string.Equals(Name, BareJid, StringComparison.OrdinalIgnoreCase))
				return false;

			if (!string.IsNullOrEmpty(LegalId) && Name.Contains(LegalId, StringComparison.OrdinalIgnoreCase))
				return false;

			return !(Name.Contains('@') && !Name.Contains(' '));
		}

		private static bool IsMyLegalId(string? LegalId)
		{
			return !string.IsNullOrEmpty(LegalId) &&
				string.Equals(LegalId, ServiceRef.TagProfile.LegalIdentity?.Id, StringComparison.OrdinalIgnoreCase);
		}

		#endregion

		#endregion

		protected static async Task ReDownloadLegalIdentity()
		{
			if (ServiceRef.XmppService is null ||
				!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect) ||
				!ServiceRef.XmppService.IsOnline ||
				ServiceRef.TagProfile.LegalIdentity is null)
			{
				return;
			}

			LegalIdentity? Identity;

			try
			{
				Identity = await ServiceRef.XmppService!.GetLegalIdentity(ServiceRef.TagProfile.LegalIdentity.Id);
			}
			catch (ForbiddenException)    // Old ID belonging to a previous account, for example. Simply discard.
			{
				await ServiceRef.TagProfile.ClearLegalIdentity();
				await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.FullSetup });
				return;
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
				return;
			}

			if (Identity is not null)
			{
				MainThread.BeginInvokeOnMainThread(async () =>
				{
					try
					{

						string? UserTitle = null;
						string? UserMessage = null;
						bool GotoRegistrationPage = false;

						if (Identity.State == IdentityState.Compromised)
						{
							UserTitle = ServiceRef.Localizer[nameof(AppResources.AlertSignatureIdCompromisedTitle)];
							UserMessage = ServiceRef.Localizer[nameof(AppResources.AlertSignatureIdUnusableBody)];
							await ServiceRef.TagProfile.CompromiseLegalIdentity(Identity);
							GotoRegistrationPage = true;
						}
						else if (Identity.State == IdentityState.Obsoleted)
						{
							UserTitle = ServiceRef.Localizer[nameof(AppResources.AlertSignatureIdObsoletedTitle)];
							UserMessage = ServiceRef.Localizer[nameof(AppResources.AlertSignatureIdUnusableBody)];
							await ServiceRef.TagProfile.RevokeLegalIdentity(Identity);
							GotoRegistrationPage = true;
						}
						else if (Identity.State == IdentityState.Approved)
						{
							bool HasPrivateKeys = false;
							try
							{
								HasPrivateKeys = await ServiceRef.XmppService.HasUsableKeyAsync(Identity);

							}
							catch (Exception Ex)
							{
								ServiceRef.LogService.LogException(Ex);
							}

							if (HasPrivateKeys)
							{
								await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
								return;
							}

							// Closing the app is the main action, so Back or a stray tap goes on with the app instead of closing it.
							bool CloseApp = await ServiceRef.AlertService.ConfirmAsync(
								ServiceRef.Localizer[nameof(AppResources.AlertSignatureKeysMissingTitle)],
								ServiceRef.Localizer[nameof(AppResources.AlertSignatureKeysMissingBody)],
								ServiceRef.Localizer[nameof(AppResources.AlertSignatureKeysCloseAppAction)],
								ServiceRef.Localizer[nameof(AppResources.AlertSignatureKeysContinueAction)]);

							if (!CloseApp)
								await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
							else
							{
								try
								{
									File.WriteAllText(Path.Combine(ServiceRef.StorageService.DataFolder, "Start.txt"),
										DateTime.Now.AddHours(1).Ticks.ToString(CultureInfo.InvariantCulture));
								}
								catch (Exception ex)
								{
									ServiceRef.LogService.LogException(ex);
								}

								await App.StopAsync();
								return;
							}
						}
						else
							await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);

						if (GotoRegistrationPage)
						{
							//await App.SetRegistrationPageAsync();

							// After navigating to the registration page, show the user why this happened.
							if (UserTitle is not null && !string.IsNullOrWhiteSpace(UserMessage))
							{
								// Do a begin invoke here so the page animation has time to finish,
								// and the view model loads state et.c. before showing the alert.
								// This gives a better UX experience.
								MainThread.BeginInvokeOnMainThread(async () =>
								{
									await ServiceRef.AlertService.ShowNoticeAsync(UserTitle, UserMessage);
								});
							}
						}
					}
					catch (Exception E)
					{
						ServiceRef.LogService.LogException(E);
					}
				});
			}
		}

		/// <summary>
		/// Downloads the specified <see cref="LegalIdentity"/> and opens the corresponding page in the app to show it.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity to show.</param>
		/// <param name="Purpose">The purpose to state if the identity can't be downloaded and needs to be petitioned instead.</param>
		public async Task OpenLegalIdentity(string LegalId, string Purpose)
		{
			try
			{
				bool Connected = await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect);

				if (!Connected)
					throw new TimeoutException();

				LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentity(LegalId);
				MainThread.BeginInvokeOnMainThread(async () =>
				{
					await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
				});
			}
			catch (ForbiddenException)
			{
				// This happens if you try to view someone else's legal identity.
				// When this happens, try to send a petition to view it instead.
				// Normal operation. Should not be logged.

				await this.PetitionLegalIdentity(LegalId, Purpose);
			}
			catch (TimeoutException)
			{
				if (await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdNotOpenedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertContractOfflineBody)],
					ServiceRef.Localizer[nameof(AppResources.TryAgain)]))
				{
					await this.OpenLegalIdentity(LegalId, Purpose);
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				await ServiceRef.AlertService.ShowExceptionAsync(ex,
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdNotOpenedTitle)]);
			}
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The petition is signed with the user's keys, and carries the user's whole ID. The user first sees, on a sheet, that
		/// the owner gets the user's ID, with a link to what that is, and then confirms with a fresh PIN or a strong fingerprint
		/// or face check, with a line that names the owner. Nothing is sent if the user stops or doesn't confirm. A petition
		/// that also asks to add the owner as a contact says so by its number (<see cref="ContactPairingRules.NewPetitionId"/>),
		/// which apps that don't know it ignore. Once it is sent, a short note says so, and nothing waits for the user to close.
		/// </remarks>
		public Task PetitionLegalIdentity(string LegalId, string Purpose, bool AddsContact = false)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					string? Owner = await GetKnownPersonNameAsync(null, null, LegalId);

					if (!await this.ConfirmIdentityPetitionAsync(Owner, 1, LegalId, AddsContact))
						return;

					// The request is kept, so only its answer opens the ID, or adds its owner as a contact.
					string PetitionId = ContactPairingRules.NewPetitionId(AddsContact);
					string? OwnId = ServiceRef.TagProfile.LegalIdentity?.Id;
					this.pagePetitions[PetitionId] = LegalId;

					if (AddsContact && OwnId is not null)
						this.contactPetitions[PetitionId] = OwnId;

					bool Succeeded = await ServiceRef.NetworkService.TryRequest(() => ServiceRef.XmppService.PetitionIdentity(LegalId, PetitionId, Purpose));
					if (!Succeeded)
					{
						this.pagePetitions.TryRemove(PetitionId, out _);
						this.contactPetitions.TryRemove(PetitionId, out _);
					}
					else
						await ServiceRef.ToastService.ShowDoneAsync(RequestSentText(Owner));
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// Gets the short note that an ID request was sent: "Request sent to Anna Karlsson", or "Request sent" when the app
		/// has no name for the one asked.
		/// </summary>
		/// <param name="Owner">The name of the one asked, if the app has one. It is cleaned and shortened before it is shown.</param>
		/// <returns>The note.</returns>
		private static string RequestSentText(string? Owner)
		{
			string? Name = IdShareRules.CleanName(Owner);

			return Name is null
				? ServiceRef.Localizer[nameof(AppResources.IdRequestSentToast)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdRequestSentTo), Name].Value;
		}

		/// <summary>
		/// Asks the user before a request to see someone's identity, which is signed with the user's keys and carries the
		/// user's whole ID: a sheet that says so, with a link to what the owner gets, and then a fresh PIN or a strong
		/// fingerprint or face check, every time, with a line that names who is asked. The same sheet and line are used
		/// everywhere the app asks for an identity.
		/// </summary>
		/// <param name="Owner">The name of the one asked, if the app has one.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="LegalId">The ID asked for, shown in full when the app has no name for its owner, when one is asked.</param>
		/// <param name="AddsContact">If the request also asks to add the one asked as a contact, which the sheet then says.</param>
		/// <returns>If the user went on and confirmed.</returns>
		private Task<bool> ConfirmIdentityPetitionAsync(string? Owner, int Count, string? LegalId, bool AddsContact = false)
		{
			return OwnIdActions.ConfirmIdRequestAsync(this.authenticationService, false, Owner, Count, LegalId, AddsContact);
		}

		/// <summary>
		/// Tries to get a legal identity.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity to show.</param>
		/// <param name="Purpose">The purpose to state if the identity can't be downloaded and needs to be petitioned instead.</param>
		/// <returns>Legal Identity, if possible to get, null otherwise.</returns>
		/// <remarks>
		/// Identities that were found are kept for <see cref="identityCacheDuration"/>, and parts of the app asking for the
		/// same identity at the same time share one request. Protected identities and failed lookups aren't kept, so they
		/// are asked for again the next time.
		/// </remarks>
		public Task<LegalIdentity?> TryGetLegalIdentity(string LegalId, string Purpose)
		{
			lock (this.identityLookupsLock)
			{
				if (this.identityLookups.TryGetValue(LegalId, out CachedIdentityLookup? Cached) && Cached.Expires > DateTime.UtcNow)
					return Cached.Lookup;

				CachedIdentityLookup Entry = new(this.LookUpLegalIdentityAsync(LegalId), DateTime.UtcNow.Add(identityCacheDuration));
				this.identityLookups[LegalId] = Entry;
				_ = this.ForgetIfNotFoundAsync(LegalId, Entry);

				return Entry.Lookup;
			}
		}

		/// <summary>
		/// Gets a legal identity from the server.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity to get.</param>
		/// <returns>Legal Identity, if possible to get, null otherwise.</returns>
		private async Task<LegalIdentity?> LookUpLegalIdentityAsync(string LegalId)
		{
			try
			{
				return await ServiceRef.XmppService.GetLegalIdentity(LegalId);
			}
			catch (ForbiddenException)
			{
				// The identity is protected. Normal operation, not logged. A petition is only sent when the user asks for one.
				return null;
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				return null;
			}
		}

		/// <summary>
		/// Removes an identity lookup from the cache when it found nothing, so the identity is asked for again next time.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity.</param>
		/// <param name="Entry">The cached lookup.</param>
		private async Task ForgetIfNotFoundAsync(string LegalId, CachedIdentityLookup Entry)
		{
			LegalIdentity? Identity = await Entry.Lookup;
			if (Identity is not null)
				return;

			lock (this.identityLookupsLock)
			{
				if (this.identityLookups.TryGetValue(LegalId, out CachedIdentityLookup? Current) && ReferenceEquals(Current, Entry))
					this.identityLookups.Remove(LegalId);
			}
		}

		/// <inheritdoc/>
		public Task OpenContract(string ContractId, string Purpose, Dictionary<CaseInsensitiveString, object>? ParameterValues)
		{
			return this.OpenContractAsync(ContractId, new ContractOpenOptions()
			{
				ParameterValues = ParameterValues
			});
		}

		/// <inheritdoc/>
		public Task OpenContract(Contract Contract, Dictionary<CaseInsensitiveString, object>? ParameterValues)
		{
			return this.OpenContractAsync(Contract, new ContractOpenOptions()
			{
				ParameterValues = ParameterValues
			});
		}

		/// <inheritdoc/>
		public async Task PetitionContract(string ContractId, string Purpose)
		{
			try
			{
				await this.OfferContractAccessRequestAsync(ContractId, null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public async Task<bool> OpenContractAsync(CaseInsensitiveString ContractId, ContractOpenOptions? Options)
		{
			try
			{
				if (string.IsNullOrEmpty(ContractId?.Value))
					return false;

				ContractReference? Ref = await ServiceRef.ContractStore.GetAsync(ContractId);
				Contract? Saved = null;

				if (Ref?.ContractLoaded == true)
				{
					try
					{
						Saved = await Ref.GetContract();
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				// Show the saved copy at once. The contract page refreshes it in the background. Templates are read again,
				// since the wizard needs the current state.
				if (Saved is not null && Saved.PartsMode != ContractParts.TemplateOnly)
				{
					await this.OpenContractPageAsync(Saved, Ref, Options);
					return true;
				}

				if (!ServiceRef.XmppService.IsOnline)
					await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect);

				ContractRefreshResult Result = await ServiceRef.ContractSyncService.RefreshAsync(ContractId, ContractOrigin.Opened, false, CancellationToken.None);

				switch (Result.Status)
				{
					case ContractRefreshStatus.Updated:
					case ContractRefreshStatus.Unchanged:
						// The contract was just read, so the page doesn't read it again.
						await this.OpenContractAsync(Result.Contract!, Result.Reference ?? Ref, Options, true);
						return true;

					case ContractRefreshStatus.Deleted:
						if (Result.Reference?.ContractLoaded == true && await Result.Reference.GetContract() is Contract KeptCopy)
						{
							await this.OpenContractPageAsync(KeptCopy, Result.Reference, Options);
							return true;
						}

						// The server says the contract is gone, so its invitations wait for nothing.
						await MarkInvitationsAnsweredAsync(ContractId);

						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedTitle)],
							ServiceRef.Localizer[nameof(AppResources.ContractWasDeleted)]);
						return false;

					case ContractRefreshStatus.Forbidden:
						if (Saved is not null)
						{
							await this.OpenContractAsync(Saved, Ref, Options);
							return true;
						}

						await this.OfferContractAccessRequestAsync(ContractId, Ref);
						return false;

					case ContractRefreshStatus.Offline:
						if (Saved is not null)
						{
							await this.OpenContractAsync(Saved, Ref, Options);
							return true;
						}

						if (await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertContractOfflineBody)],
							ServiceRef.Localizer[nameof(AppResources.TryAgain)]))
						{
							return await this.OpenContractAsync(ContractId, Options);
						}

						return false;

					default:
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedBody)]);
						return false;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedTitle)],
					ContractErrorMessages.GetMessage(Ex),
					SupportDetails: AlertRules.SupportText(Ex));
				return false;
			}
		}

		/// <inheritdoc/>
		public async Task OpenContractAsync(Contract Contract, ContractOpenOptions? Options)
		{
			try
			{
				ContractReference? Ref = await ServiceRef.ContractStore.GetAsync(Contract.ContractId);

				if (Contract.PartsMode == ContractParts.TemplateOnly)
				{
					// Reading the template through the sync service also keeps it in the list of templates.
					ContractRefreshResult Result = await ServiceRef.ContractSyncService.RefreshAsync(Contract.ContractId, ContractOrigin.Opened, false, CancellationToken.None);
					Contract = Result.Contract ?? Contract;
					Ref = Result.Reference ?? Ref;
				}

				await this.OpenContractAsync(Contract, Ref, Options);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertContractNotOpenedTitle)],
					ContractErrorMessages.GetMessage(Ex),
					SupportDetails: AlertRules.SupportText(Ex));
			}
		}

		/// <summary>
		/// Opens a contract where it belongs: approved templates in the new-contract wizard, and everything else on the contract page.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="Ref">The stored contract, if any.</param>
		/// <param name="Options">How the contract is opened.</param>
		/// <param name="IsCurrent">If the contract was just read from the server.</param>
		private async Task OpenContractAsync(Contract Contract, ContractReference? Ref, ContractOpenOptions? Options, bool IsCurrent = false)
		{
			if (Contract.PartsMode == ContractParts.TemplateOnly && Contract.State == ContractState.Approved)
				await this.OpenTemplateAsync(Contract, Options?.ParameterValues, Options?.ServiceTerms);
			else
				await this.OpenContractPageAsync(Contract, Ref, Options, IsCurrent);
		}

		/// <summary>
		/// Opens an approved template in the new-contract wizard. Token and payment templates get the creation attributes
		/// of the user's trust provider as parameter values.
		/// </summary>
		/// <param name="Template">The template.</param>
		/// <param name="ParameterValues">Values for the contract's parameters and roles, if any.</param>
		/// <param name="ServiceTerms">Gets the terms of the payment service the contract is made for, if any.</param>
		private async Task OpenTemplateAsync(Contract Template, Dictionary<CaseInsensitiveString, object>? ParameterValues,
			Func<CancellationToken, Task<IDictionary<CaseInsensitiveString, object>[]>>? ServiceTerms)
		{
			if (Template.ForMachinesNamespace == NeuroFeaturesClient.NamespaceNeuroFeatures ||
				Template.ForMachinesNamespace == Constants.ContractMachineNames.PaymentInstructionsNamespace)
			{
				CreationAttributesEventArgs CreationAttr = await ServiceRef.XmppService.GetNeuroFeatureCreationAttributes();
				ServiceRef.TagProfile.TrustProviderId = CreationAttr.TrustProviderId;
				ParameterValues ??= [];
				ParameterValues.TryAdd(new CaseInsensitiveString("TrustProvider"), CreationAttr.TrustProviderId);
				ParameterValues.TryAdd(new CaseInsensitiveString("Currency"), CreationAttr.Currency);
				ParameterValues.TryAdd(new CaseInsensitiveString("CommissionPercent"), CreationAttr.Commission);
			}

			NewContractNavigationArgs Args = new(Template, ParameterValues)
			{
				ServiceTerms = ServiceTerms
			};

			await MainThread.InvokeOnMainThreadAsync(() =>
				ServiceRef.NavigationService.GoToAsync(nameof(NewContractPage), Args, BackMethod.CurrentPage));
		}

		/// <summary>
		/// Opens the contract page. An open invitation that the caller didn't pass is taken from the stored contract, so
		/// the page shows its banner and preselects the role.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="Ref">The stored contract, if any.</param>
		/// <param name="Options">How the contract is opened.</param>
		/// <param name="IsCurrent">If the contract was just read from the server, so the page doesn't read it again.</param>
		private async Task OpenContractPageAsync(Contract Contract, ContractReference? Ref, ContractOpenOptions? Options, bool IsCurrent = false)
		{
			bool HasInvitation = Ref?.HasOpenInvitation == true;
			string? Role = Options?.InvitedRole ?? (HasInvitation ? Ref!.InvitedRole : null);
			string? Message = Options?.InvitationMessage ?? (HasInvitation ? Ref!.InvitationMessage : null);
			string? From = Options?.InvitedBy ?? (HasInvitation ? Ref!.InvitedBy : null);

			ViewContractNavigationArgs Args = new(Contract, Options?.IsReadOnly ?? false, Role, Message, From, null, Ref)
			{
				IsCurrent = IsCurrent
			};

			await MainThread.InvokeOnMainThreadAsync(() =>
				ServiceRef.NavigationService.GoToAsync(nameof(ViewContractPage), Args, BackMethod.Pop));
		}

		/// <summary>
		/// Tells the user that a contract can't be read, and offers what can be done: declining an unreadable invitation,
		/// or asking the people who signed the contract for access.
		/// </summary>
		/// <param name="ContractId">The ID of the contract.</param>
		/// <param name="Ref">The stored contract, if any.</param>
		private async Task OfferContractAccessRequestAsync(CaseInsensitiveString ContractId, ContractReference? Ref)
		{
			if (Ref?.HasOpenInvitation == true)
			{
				string Sender = await GetPersonNameAsync(Ref.InvitedBy, null, null);

				bool Decline = await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.ContractCantBeRead)],
					ServiceRef.Localizer[nameof(AppResources.InvitationUnreadable), Sender],
					ServiceRef.Localizer[nameof(AppResources.AlertContractDeclineAction)],
					ServiceRef.Localizer[nameof(AppResources.Close)]);

				if (Decline)
					await this.DeclineInvitationAsync(ContractId);

				return;
			}

			bool Ask = await ServiceRef.AlertService.AskAsync(
				ServiceRef.Localizer[nameof(AppResources.ContractCantBeRead)],
				ServiceRef.Localizer[nameof(AppResources.ContractForbiddenAskAccess)],
				ServiceRef.Localizer[nameof(AppResources.AskForAccess)]);

			if (Ask)
				await this.RequestContractAccessAsync(ContractId);
		}

		/// <inheritdoc/>
		public async Task DeclineInvitationAsync(CaseInsensitiveString ContractId)
		{
			await ServiceRef.ContractStore.RemoveAsync(ContractId);
			await DeleteNotificationsAsync(Constants.PushChannels.Contracts, ContractId);
		}

		/// <inheritdoc/>
		public async Task<bool> RequestContractAccessAsync(CaseInsensitiveString ContractId)
		{
			ContractReference? Ref = await ServiceRef.ContractStore.GetAsync(ContractId);
			Contract? Saved = Ref?.ContractLoaded == true ? await Ref.GetContract() : null;

			if (Saved is not null && (Saved.ClientSignatures?.Length ?? 0) == 0)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionNoOneToAskTitle)],
					ServiceRef.Localizer[nameof(AppResources.ContractAccessNoSignatures)]);
				return false;
			}

			// A blank answer sends the default purpose, so the field shows it as its hint.
			string? Purpose = await ServiceRef.AlertService.PromptAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertPetitionContractAccessTitle)],
				ServiceRef.Localizer[nameof(AppResources.ContractAccessPurposePrompt)],
				ServiceRef.Localizer[nameof(AppResources.AlertPetitionSendRequestAction)],
				Placeholder: ServiceRef.Localizer[nameof(AppResources.ContractAccessPurposeDefault)]);

			if (Purpose is null)
				return false;

			if (string.IsNullOrWhiteSpace(Purpose))
				Purpose = ServiceRef.Localizer[nameof(AppResources.ContractAccessPurposeDefault)];

			// The request is signed with the user's keys, so the user confirms it once the purpose is given.
			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.SignPetition, true))
				return false;

			string PetitionId = Guid.NewGuid().ToString();
			this.contractPetitions[PetitionId] = ContractId;

			try
			{
				await ServiceRef.XmppService.PetitionContract(ContractId, PetitionId, Purpose.Trim());
			}
			catch (Exception Ex)
			{
				this.contractPetitions.TryRemove(PetitionId, out _);
				ServiceRef.LogService.LogException(Ex);

				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionRequestNotSentTitle)],
					ContractErrorMessages.GetMessage(Ex),
					SupportDetails: AlertRules.SupportText(Ex));
				return false;
			}

			await ServiceRef.AlertService.ShowNoticeAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertPetitionRequestSentTitle)],
				ServiceRef.Localizer[nameof(AppResources.ContractAccessRequestSent)]);

			return true;
		}

		/// <inheritdoc/>
		public async Task RespondToContractPetitionAsync(ContractPetitionRequest Request, bool Accept)
		{
			await ServiceRef.XmppService.SendPetitionContractResponse(Request.ContractId, Request.PetitionId, Request.RequestorFullJid, Accept);
			await MarkPetitionAnsweredAsync(NotificationRequestKind.ContractAccess, Request.RequestorFullJid, Request.PetitionId);
		}

		/// <inheritdoc/>
		public async Task<string?> RequestIdentityAsync(CaseInsensitiveString LegalId, string Purpose)
		{
			string? Owner = await GetKnownPersonNameAsync(null, null, LegalId.Value);

			if (!await this.ConfirmIdentityPetitionAsync(Owner, 1, LegalId.Value))
				return null;

			try
			{
				return await this.SendIdentityPetitionAsync(LegalId, Purpose);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdRequestNotSentTitle)],
					ContractErrorMessages.GetMessage(Ex),
					SupportDetails: AlertRules.SupportText(Ex));
				return null;
			}
		}

		/// <inheritdoc/>
		public async Task<IReadOnlyList<string>> RequestIdentitiesAsync(IReadOnlyList<CaseInsensitiveString> LegalIds, string Purpose)
		{
			List<CaseInsensitiveString> ToRequest = [.. LegalIds
				.Where(LegalId => !string.IsNullOrEmpty(LegalId?.Value))
				.DistinctBy(LegalId => LegalId.Value, StringComparer.OrdinalIgnoreCase)];

			if (ToRequest.Count == 0)
				return [];

			string? Owner = ToRequest.Count == 1 ? await GetKnownPersonNameAsync(null, null, ToRequest[0].Value) : null;

			if (!await this.ConfirmIdentityPetitionAsync(Owner, ToRequest.Count, ToRequest[0].Value))
				return [];

			List<string> Sent = [];
			Exception? FirstError = null;

			foreach (CaseInsensitiveString LegalId in ToRequest)
			{
				try
				{
					await this.SendIdentityPetitionAsync(LegalId, Purpose);
					Sent.Add(LegalId.Value);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					FirstError ??= Ex;
				}
			}

			if (FirstError is not null)
			{
				string Title = Sent.Count > 0
					? ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdRequestsPartlySentTitle)]
					: ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdRequestNotSentTitle)];

				await ServiceRef.AlertService.ShowErrorAsync(Title, ContractErrorMessages.GetMessage(FirstError),
					SupportDetails: AlertRules.SupportText(FirstError));
			}

			return Sent;
		}

		/// <summary>
		/// Sends a request to see a legal identity, and remembers it so the answer can be shown on the part. The caller has
		/// had the user confirm it, since it is signed with the user's keys.
		/// </summary>
		/// <param name="LegalId">The legal ID to request.</param>
		/// <param name="Purpose">The purpose shown to the owner.</param>
		/// <returns>The petition ID.</returns>
		private async Task<string> SendIdentityPetitionAsync(CaseInsensitiveString LegalId, string Purpose)
		{
			string PetitionId = Guid.NewGuid().ToString();
			this.identityPetitions[PetitionId] = LegalId;

			try
			{
				await ServiceRef.XmppService.PetitionIdentity(LegalId, PetitionId, Purpose);
				return PetitionId;
			}
			catch
			{
				this.identityPetitions.TryRemove(PetitionId, out _);
				throw;
			}
		}

		/// <inheritdoc/>
		public bool IsIdentityRequestPending(CaseInsensitiveString LegalId)
		{
			return this.identityPetitions.Values.Any(Requested => string.Equals(Requested, LegalId.Value, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// A code to sign in to a website was scanned. Opens the page that starts the sign-in at once and waits for the
		/// website's signature request, which then opens in its place. Nothing is signed until the user signs on that request
		/// page, with the PIN or a strong fingerprint or face check.
		/// </summary>
		/// <param name="Request">The code's request, after the scheme.</param>
		/// <returns>A task that completes when the page is open.</returns>
		public Task TagSignature(string Request)
		{
			// Back from the page closes only that page, whatever page it opened over.
			return ServiceRef.NavigationService.GoToAsync(nameof(SignInPage), new SignInNavigationArgs(Request), BackMethod.Pop);
		}

		private async Task Contracts_SignaturePetitionResponseReceived(object? Sender, SignaturePetitionResponseEventArgs e)
		{
			try
			{
				LegalIdentity? Identity = e.RequestedIdentity;

				if (!e.Response || Identity is null)
				{
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.SignatureRequestDeclined)],
						ServiceRef.Localizer[nameof(AppResources.SignatureRequestDeclinedText)]);
				}
				else
				{
					// The app doesn't keep the content of signature requests it sends, so the signature can't be checked
					// against it here. The user is told who signed, and no unrelated page opens.
					string Signer = await GetPersonNameAsync(Identity.GetJid(), Identity, Identity.Id);

					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.SignatureRequestAccepted)],
						ServiceRef.Localizer[nameof(AppResources.SignatureRequestAcceptedText), Signer]);
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <summary>
		/// A lookup of a legal identity, kept until it expires.
		/// </summary>
		/// <param name="Lookup">The lookup. It returns null when the identity couldn't be read.</param>
		/// <param name="Expires">When the result should no longer be used.</param>
		private sealed class CachedIdentityLookup(Task<LegalIdentity?> Lookup, DateTime Expires)
		{
			/// <summary>
			/// The lookup. It returns null when the identity couldn't be read.
			/// </summary>
			public Task<LegalIdentity?> Lookup { get; } = Lookup;

			/// <summary>
			/// When the result should no longer be used.
			/// </summary>
			public DateTime Expires { get; } = Expires;
		}
	}
}
