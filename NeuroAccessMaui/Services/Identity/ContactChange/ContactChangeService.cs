using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Pages.Identity;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Security;

namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// Changes the user's phone number or email address. The provider keeps both on the ID, so a change gives a new basic ID
	/// that replaces the ID in use, whatever kind it is. The ID in use keeps working until the new one is approved, and is
	/// only then marked as replaced.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The new ID carries what sign-up puts on the basic ID: the phone number, the email address, the country and the chat
	/// address. It is signed with the keys in use, so the ID in use can still sign while the new one waits. Both details are
	/// confirmed with fresh codes before it is sent, which the provider needs to approve it by itself.
	/// </para>
	/// <para>
	/// The change is kept with <see cref="ContactChangeStore"/> before the application is marked ready, so every step can
	/// be taken again when the app was closed in the middle: on each connection (<see cref="RefreshAsync"/>), when the
	/// server tells of the application (<see cref="Notice"/>), and when the page asks. An approved new ID is taken into use
	/// only when it carries exactly the details applied for, holds the user's chat address, checks out with its provider and
	/// can be signed with on this phone. Only after that is the ID it replaces marked as replaced. A turned down new ID
	/// changes nothing on the ID in use. One lock keeps two of these steps from running at once.
	/// </para>
	/// </remarks>
	public static class ContactChangeService
	{
		private static readonly SemaphoreSlim gate = new(1, 1);

		/// <summary>
		/// Gets the phone number, email address and country of the ID in use: what the ID carries, or else what sign-up
		/// confirmed.
		/// </summary>
		/// <returns>The three, each an empty string when unknown.</returns>
		public static (string Phone, string EMail, string Country) CurrentDetails()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;

			return (
				ValueOf(Identity, Constants.XmppProperties.Phone, ServiceRef.TagProfile.PhoneNumber),
				ValueOf(Identity, Constants.XmppProperties.EMail, ServiceRef.TagProfile.EMail),
				ValueOf(Identity, Constants.XmppProperties.Country, ServiceRef.TagProfile.SelectedCountry));
		}

		/// <summary>
		/// Applies for the new ID and marks it ready for approval. When an application kept from an earlier try with the same
		/// details was not yet marked ready, that one is marked ready instead of applying again.
		/// </summary>
		/// <param name="Kind">What the user changed.</param>
		/// <param name="Phone">The phone number the new ID carries, in international form, or an empty string.</param>
		/// <param name="EMail">The email address the new ID carries, or an empty string.</param>
		/// <param name="Country">The country the new ID carries, as its two-letter code.</param>
		/// <returns>If the application was sent. False when it could not be, when the ID in use is not approved, or when
		/// another change waits.</returns>
		public static async Task<bool> SendAsync(ContactChangeKind Kind, string Phone, string EMail, string Country)
		{
			await gate.WaitAsync();
			try
			{
				LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
				if (InUse is null || InUse.State != IdentityState.Approved)
					return false;

				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				bool SendsKept = Kept is not null && Kept.Stage == ContactChangeStage.Applied &&
					OwnIdRules.SameId(Kept.ReplacesId, InUse.Id) && ContactChangeRules.MatchesApplied(Kept, Phone, EMail, Country);

				if (!SendsKept)
				{
					if (Kept is not null && (ContactChangeRules.IsWaiting(Kept.Stage) || Kept.Stage == ContactChangeStage.Approved))
						return false;

					LegalIdentity Application = await ServiceRef.XmppService.ApplyLegalIdentity(PropertiesOf(Phone, EMail, Country), false);

					// Kept before it is marked ready, so the provider's decision always finds it, also when the app stops now.
					Kept = new KeptContactChange()
					{
						Kind = Kind,
						ApplicationId = Application.Id,
						ReplacesId = InUse.Id,
						Phone = Phone,
						EMail = EMail,
						Country = Country,
						Stage = ContactChangeStage.Applied,
						SentUtc = DateTime.UtcNow
					};
					if (!await ContactChangeStore.SaveAsync(Kept))
					{
						// Nothing would follow the application, so it is withdrawn rather than marked ready.
						await ObsoleteQuietlyAsync(Application.Id);
						return false;
					}
				}

				KeptContactChange Applied = Kept!;
				await ServiceRef.XmppService.ReadyLegalIdentityForApproval(Applied.ApplicationId);
				await ContactChangeStore.SaveAsync(Applied with { Stage = ContactChangeStage.Sent, SentUtc = DateTime.UtcNow });

				// Only now can the server's date for the phone number and email address have moved.
				await KycContactStore.PromotePendingAsync(Phone, EMail);
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Send"));
				return false;
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Gets if the application for a new ID waits for the provider, so no application for another ID is started
		/// meanwhile. Sending one would remove the waiting application on the server.
		/// </summary>
		/// <returns>If a change waits.</returns>
		public static async Task<bool> IsUnderWayAsync()
		{
			KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
			return Kept is not null && ContactChangeRules.IsWaiting(Kept.Stage);
		}

		/// <summary>
		/// Follows the server's news about one of the user's IDs. When it is the application for the new ID, the change goes
		/// on in the background, so the chat connection is never held up.
		/// </summary>
		/// <param name="Identity">The ID as the server sent it.</param>
		public static void Notice(LegalIdentity Identity)
		{
			_ = Task.Run(() => FollowAsync(Identity));
		}

		/// <summary>
		/// Asks the server about the application for the new ID, and takes the change on from where it was left. Nothing is
		/// done without a kept change.
		/// </summary>
		/// <returns>A task that completes when the change has gone as far as it can now.</returns>
		public static async Task RefreshAsync()
		{
			await gate.WaitAsync();
			try
			{
				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				if (Kept is null)
					return;

				if (Kept.Stage == ContactChangeStage.Approved)
				{
					await ReplaceOldAsync(Kept);
					return;
				}

				if (!ContactChangeRules.IsWaiting(Kept.Stage))
					return;

				(ContactChangeServerState State, LegalIdentity? OnServer) = await ReadApplicationAsync(Kept.ApplicationId);
				await ActAsync(Kept, State, OnServer);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Refresh"));
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Stops a change that waits for the provider: the application for the new ID is marked as replaced, so it is never
		/// approved, and the change is forgotten. The ID in use stays as it is. A new ID approved meanwhile is taken into use
		/// instead.
		/// </summary>
		/// <returns>If the change was stopped, or none waited. False when the new ID was approved meanwhile, or the server
		/// could not be asked.</returns>
		public static async Task<bool> StopAsync()
		{
			await gate.WaitAsync();
			try
			{
				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				if (Kept is null)
					return true;

				if (!ContactChangeRules.IsWaiting(Kept.Stage))
					return Kept.Stage != ContactChangeStage.Approved;

				(ContactChangeServerState State, LegalIdentity? OnServer) = await ReadApplicationAsync(Kept.ApplicationId);

				if (State == ContactChangeServerState.Approved)
				{
					await ActAsync(Kept, State, OnServer);
					return false;
				}

				// An application the server could not withdraw may still be approved, so the change is kept and followed.
				if (State == ContactChangeServerState.Waiting && !await ObsoleteQuietlyAsync(Kept.ApplicationId))
					return false;

				await ContactChangeStore.ClearAsync();
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Stop"));
				return false;
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Forgets a change that has ended, once the user has seen how it ended. A change that waits, or whose ID it replaces
		/// is still to be marked, is kept.
		/// </summary>
		/// <returns>A task that completes when it is forgotten, or kept.</returns>
		public static async Task ForgetEndedAsync()
		{
			await gate.WaitAsync();
			try
			{
				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				if (Kept is not null && Kept.Stage is ContactChangeStage.Done or ContactChangeStage.Rejected)
					await ContactChangeStore.ClearAsync();
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Keeps why the provider turned down the new ID, from its review of the application.
		/// </summary>
		/// <param name="Review">The review the server sent.</param>
		/// <returns>If the review is of the application for the new ID, so it is not kept for any other application.</returns>
		public static async Task<bool> KeepReviewAsync(ApplicationReview Review)
		{
			if (string.IsNullOrWhiteSpace(Review.ApplicationId))
				return false;

			await gate.WaitAsync();
			try
			{
				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				if (Kept is null || !OwnIdRules.SameId(Kept.ApplicationId, Review.ApplicationId))
					return false;

				IEnumerable<string?> Codes = Review.InvalidClaimDetails.Select(Detail => Detail.ReasonCode)
					.Concat(Review.Errors.Select(Error => Error.Code))
					.Append(Review.Code);
				ContactChangeRejection Rejection = ContactChangeRules.RejectionOf(Codes);

				if (Rejection != ContactChangeRejection.Other)
					await ContactChangeStore.SaveAsync(Kept with { Rejection = Rejection });

				return true;
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Takes the change on after the server's news about an ID, when the news is about the application for the new ID.
		/// </summary>
		/// <param name="Identity">The ID as the server sent it.</param>
		/// <returns>A task that completes when the change has gone as far as it can now.</returns>
		private static async Task FollowAsync(LegalIdentity Identity)
		{
			await gate.WaitAsync();
			try
			{
				KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
				if (Kept is null || !OwnIdRules.SameId(Kept.ApplicationId, Identity.Id))
					return;

				await ActAsync(Kept, StateOf(Identity), Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Follow"));
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Does what <see cref="ContactChangeRules.ActionOf"/> decides for a kept change. Runs under the lock.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		/// <param name="State">What the server says about the application.</param>
		/// <param name="OnServer">The application as the server gave it, if it did.</param>
		/// <returns>A task that completes when it is done.</returns>
		private static async Task ActAsync(KeptContactChange Kept, ContactChangeServerState State, LegalIdentity? OnServer)
		{
			switch (ContactChangeRules.ActionOf(Kept.Stage, State))
			{
				case ContactChangeAction.MarkReady:
					await ServiceRef.XmppService.ReadyLegalIdentityForApproval(Kept.ApplicationId);
					await ContactChangeStore.SaveAsync(Kept with { Stage = ContactChangeStage.Sent, SentUtc = DateTime.UtcNow });
					await KycContactStore.PromotePendingAsync(Kept.Phone, Kept.EMail);
					break;

				case ContactChangeAction.TakeIn:
					KeptContactChange? Taken = OnServer is null ? null : await TakeInAsync(Kept, OnServer);
					if (Taken is not null)
						await ReplaceOldAsync(Taken);
					break;

				case ContactChangeAction.ReplaceOld:
					await ReplaceOldAsync(Kept);
					break;

				case ContactChangeAction.Reject:
					ServiceRef.LogService.LogInformational("ContactChangeNotApproved",
						new KeyValuePair<string, object?>("State", State.ToString()));
					await ContactChangeStore.SaveAsync(Kept with { Stage = ContactChangeStage.Rejected });
					break;
			}
		}

		/// <summary>
		/// Takes the approved new ID into use, with its phone number, email address and country, once it checks out, and saves
		/// the profile at once. The ID it replaces is left as it is here.
		/// </summary>
		/// <remarks>
		/// The profile is saved before the change is kept as approved, so a change kept as approved always has the new ID in
		/// the saved profile, and the old ID is never marked replaced while the saved profile still holds it. A new ID that
		/// can't be used, or that waited while the ID in use changed some other way, is withdrawn and the change is turned
		/// down. One that could not be checked now is tried again later.
		/// </remarks>
		/// <param name="Kept">The kept change.</param>
		/// <param name="Approved">The new ID as the server gave it.</param>
		/// <returns>The change as now kept, or null when the new ID was not taken into use.</returns>
		private static async Task<KeptContactChange?> TakeInAsync(KeptContactChange Kept, LegalIdentity Approved)
		{
			LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
			bool AlreadyInUse = OwnIdRules.SameId(InUse?.Id, Approved.Id);
			bool ReplacesInUse = InUse is not null && InUse.State == IdentityState.Approved && OwnIdRules.SameId(InUse.Id, Kept.ReplacesId);

			// The ID in use changed some other way while the new one waited, as when the user started over.
			if (!AlreadyInUse && !ReplacesInUse)
			{
				ServiceRef.LogService.LogWarning("ContactChangeIdInUseChanged");
				await DropAsync(Kept);
				return null;
			}

			bool? Usable = await IsUsableAsync(Kept, Approved);
			if (Usable is null)
			{
				ServiceRef.LogService.LogWarning("ContactChangeApprovedIdNotChecked");
				return null;
			}

			if (Usable == false)
			{
				ServiceRef.LogService.LogWarning("ContactChangeApprovedIdNotUsable");
				await DropAsync(Kept);
				return null;
			}

			if (!AlreadyInUse)
				await ServiceRef.TagProfile.SetLegalIdentity(Approved, true);

			if (!string.IsNullOrEmpty(Kept.Phone))
				ServiceRef.TagProfile.SetPhone(Kept.Country, Kept.Phone);

			if (!string.IsNullOrEmpty(Kept.EMail))
				ServiceRef.TagProfile.EMail = Kept.EMail;

			if (App.Current is not null)
				await App.Current.ForceSaveAsync();

			KeptContactChange Taken = Kept with { Stage = ContactChangeStage.Approved };
			return await ContactChangeStore.SaveAsync(Taken) ? Taken : null;
		}

		/// <summary>
		/// Gets if the approved new ID can be taken into use: it is the application sent, approved, carries exactly the details
		/// applied for and the user's chat address, checks out with its provider now, and can be signed with on this phone.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		/// <param name="Approved">The new ID as the server gave it.</param>
		/// <returns>True when it can be used, false when it never can, and null when it could not be checked now.</returns>
		private static async Task<bool?> IsUsableAsync(KeptContactChange Kept, LegalIdentity Approved)
		{
			if (Approved.State != IdentityState.Approved || !OwnIdRules.SameId(Approved.Id, Kept.ApplicationId))
				return false;

			if (!string.Equals(Approved.GetJid(), ServiceRef.XmppService.BareJid, StringComparison.OrdinalIgnoreCase))
				return false;

			if (!ContactChangeRules.MatchesApplied(Kept, Approved[Constants.XmppProperties.Phone],
				Approved[Constants.XmppProperties.EMail], Approved[Constants.XmppProperties.Country]))
			{
				return false;
			}

			(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Approved);
			if (Check == IdCheck.NotAuthentic)
				return false;

			if (Check != IdCheck.Checked || !ReceivedIdCheck.IsCurrent(Approved))
				return null;

			try
			{
				return await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Approved);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Withdraws the new ID and turns the change down, when it can't be taken into use. The ID in use is not touched.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		/// <returns>A task that completes when the change is turned down.</returns>
		private static async Task DropAsync(KeptContactChange Kept)
		{
			if (!await ObsoleteQuietlyAsync(Kept.ApplicationId))
				ServiceRef.LogService.LogWarning("ContactChangeNewIdNotWithdrawn");

			await ContactChangeStore.SaveAsync(Kept with { Stage = ContactChangeStage.Rejected });
		}

		/// <summary>
		/// Marks the ID the new one replaces as replaced on the server, and the user's other approved IDs made before the new
		/// one (<see cref="ContactChangeRules.OlderApprovedIds"/>), unless they have ended already, and ends the change. So no
		/// approved ID with the old details is left for the app to go back to later, such as a basic ID kept under a Personal
		/// ID. Nothing is marked unless the server says the new ID is approved, and the other IDs only while the new ID is the
		/// approved ID in use. The ID in use and the new ID are never marked. When the server can't be asked, or doesn't
		/// confirm, the change is kept, and the next try marks what is left.
		/// </summary>
		/// <param name="Kept">The kept change, with the new ID in use.</param>
		/// <returns>A task that completes when the ID is marked, or the change was kept for later.</returns>
		private static async Task ReplaceOldAsync(KeptContactChange Kept)
		{
			string OldId = Kept.ReplacesId;

			// The profile still holds the old ID, so the new one is taken in again before anything is marked.
			if (OwnIdRules.SameId(ServiceRef.TagProfile.LegalIdentity?.Id, OldId))
			{
				ServiceRef.LogService.LogWarning("ContactChangeOldIdStillInUse");
				(ContactChangeServerState NewState, LegalIdentity? NewId) = await ReadApplicationAsync(Kept.ApplicationId);
				KeptContactChange Waiting = Kept with { Stage = ContactChangeStage.Sent };

				if (NewState == ContactChangeServerState.Approved && NewId is not null)
				{
					KeptContactChange? Taken = await TakeInAsync(Waiting, NewId);
					if (Taken is null || OwnIdRules.SameId(ServiceRef.TagProfile.LegalIdentity?.Id, OldId))
						return;

					Kept = Taken;
				}
				else if (NewState != ContactChangeServerState.Waiting)
				{
					await ContactChangeStore.SaveAsync(Waiting with { Stage = ContactChangeStage.Rejected });
					return;
				}
				else
				{
					return;
				}
			}

			// Nothing is marked unless the new ID is still approved, so the user is never left without an approved ID.
			(ContactChangeServerState NewIdState, LegalIdentity? _) = await ReadApplicationAsync(Kept.ApplicationId);
			if (NewIdState != ContactChangeServerState.Approved)
			{
				if (NewIdState != ContactChangeServerState.Waiting)
				{
					ServiceRef.LogService.LogWarning("ContactChangeNewIdEnded",
						new KeyValuePair<string, object?>("State", NewIdState.ToString()));
					await ContactChangeStore.SaveAsync(Kept with { Stage = ContactChangeStage.Rejected });
				}

				return;
			}

			List<string> ToReplace = [];
			if (!string.IsNullOrWhiteSpace(OldId))
				ToReplace.Add(OldId);

			LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
			if (InUse is not null && IsNewIdInUse(Kept))
				ToReplace.AddRange(await OlderApprovedIdsAsync(Kept.ApplicationId, InUse.Created));

			foreach (string Id in ToReplace.Distinct(StringComparer.OrdinalIgnoreCase))
			{
				if (OwnIdRules.SameId(Id, Kept.ApplicationId))
					continue;

				(ContactChangeServerState _, LegalIdentity? Old) = await ReadApplicationAsync(Id);
				if (Old is null || Old.IsDiscarded())
					continue;

				// The profile can change while the server is asked, so it is looked at right before each mark. The ID in use is
				// never marked, and the others than the replaced ID only while the new ID is the approved ID in use.
				if (OwnIdRules.SameId(Id, ServiceRef.TagProfile.LegalIdentity?.Id))
					continue;

				if (!OwnIdRules.SameId(Id, OldId) && !IsNewIdInUse(Kept))
					return;

				if (!await ObsoleteQuietlyAsync(Id))
					return;
			}

			await ContactChangeStore.SaveAsync(Kept with { Stage = ContactChangeStage.Done });
			ServiceRef.LogService.LogInformational("ContactChangeDone",
				new KeyValuePair<string, object?>("Replaced", ToReplace.Count));
		}

		/// <summary>
		/// Gets if the profile's ID is the new ID, and approved.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		/// <returns>If the new ID is the approved ID in use.</returns>
		private static bool IsNewIdInUse(KeptContactChange Kept)
		{
			LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
			return InUse is not null && InUse.State == IdentityState.Approved && OwnIdRules.SameId(InUse.Id, Kept.ApplicationId);
		}

		/// <summary>
		/// Lists the user's IDs on the server, and gets the approved ones made before the new ID.
		/// </summary>
		/// <param name="NewId">The new ID's number.</param>
		/// <param name="NewCreated">When the new ID was made, from the checked copy in use.</param>
		/// <returns>Their numbers.</returns>
		private static async Task<IReadOnlyList<string>> OlderApprovedIdsAsync(string NewId, DateTime NewCreated)
		{
			LegalIdentity[] Listed = await ServiceRef.XmppService.GetLegalIdentities();
			string? Address = OwnIdReading.OwnAddress();

			IEnumerable<ContactChangeListedId> Facts = Listed
				.Where(Identity => Identity is not null)
				.Select(Identity => new ContactChangeListedId(Identity.Id, Identity.State == IdentityState.Approved,
					AttachedIdRules.IsOwnedBy(Identity.GetJid(), Address), Identity.IsOrganizational(), Identity.Created.ToUniversalTime()));

			return ContactChangeRules.OlderApprovedIds(Facts, NewId, NewCreated.ToUniversalTime());
		}

		/// <summary>
		/// Marks one of the user's IDs as replaced on the server, without the server's update being stored as news.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>If the server confirmed it.</returns>
		private static async Task<bool> ObsoleteQuietlyAsync(string IdentityId)
		{
			IDisposable Quiet = OwnIdNotifications.IgnoreFor(IdentityId, IdentityState.Obsoleted);

			try
			{
				LegalIdentity Answer = await ServiceRef.XmppService.ObsoleteLegalIdentity(IdentityId);
				if (Answer.State == IdentityState.Obsoleted && OwnIdRules.SameId(Answer.Id, IdentityId))
					return true;

				ServiceRef.LogService.LogWarning("ContactChangeObsoleteNotConfirmed",
					new KeyValuePair<string, object?>("State", Answer.State.ToString()));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Obsolete"));
			}

			Quiet.Dispose();
			return false;
		}

		/// <summary>
		/// Reads one of the user's IDs from its provider, never from a copy kept with the contacts, which can be old.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>What the server says about it, and the ID when it has it. Other errors than a missing ID are thrown.</returns>
		private static async Task<(ContactChangeServerState State, LegalIdentity? Identity)> ReadApplicationAsync(string IdentityId)
		{
			try
			{
				LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentityFromProvider(IdentityId);
				return (StateOf(Identity), Identity);
			}
			catch (ItemNotFoundException)
			{
				return (ContactChangeServerState.Missing, null);
			}
		}

		/// <summary>
		/// Gets what an ID's state means for the change.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>Waiting, approved, or ended.</returns>
		private static ContactChangeServerState StateOf(LegalIdentity Identity)
		{
			return Identity.State switch
			{
				IdentityState.Approved => ContactChangeServerState.Approved,
				IdentityState.Created => ContactChangeServerState.Waiting,
				_ => ContactChangeServerState.Ended
			};
		}

		/// <summary>
		/// Gets the properties of the new ID, as sign-up gives the basic ID: the country, the phone number, the email address
		/// and the chat address.
		/// </summary>
		/// <param name="Phone">The phone number, or an empty string.</param>
		/// <param name="EMail">The email address, or an empty string.</param>
		/// <param name="Country">The country's two-letter code.</param>
		/// <returns>The properties, without empty ones.</returns>
		private static Property[] PropertiesOf(string Phone, string EMail, string Country)
		{
			List<Property> Properties = [];
			AddProperty(Properties, Constants.XmppProperties.Country, Country);
			AddProperty(Properties, Constants.XmppProperties.Phone, Phone);
			AddProperty(Properties, Constants.XmppProperties.EMail, EMail);
			AddProperty(Properties, Constants.XmppProperties.Jid, ServiceRef.XmppService.BareJid);
			return [.. Properties];
		}

		/// <summary>
		/// Adds a property to the new ID, trimmed, unless it is empty.
		/// </summary>
		/// <param name="Properties">The properties so far.</param>
		/// <param name="Name">The property's name.</param>
		/// <param name="Value">The value, if any.</param>
		private static void AddProperty(List<Property> Properties, string Name, string? Value)
		{
			string Clean = Value?.Trim() ?? string.Empty;
			if (Clean.Length > 0)
				Properties.Add(new Property(Name, Clean));
		}

		/// <summary>
		/// Gets one detail of the ID in use, or else the value sign-up confirmed.
		/// </summary>
		/// <param name="Identity">The ID in use, if any.</param>
		/// <param name="Name">The property's name.</param>
		/// <param name="Fallback">The value sign-up confirmed, if any.</param>
		/// <returns>The value, trimmed, or an empty string.</returns>
		private static string ValueOf(LegalIdentity? Identity, string Name, string? Fallback)
		{
			string? Value = Identity?[Name];
			if (string.IsNullOrWhiteSpace(Value))
				Value = Fallback;

			return Value?.Trim() ?? string.Empty;
		}
	}
}
