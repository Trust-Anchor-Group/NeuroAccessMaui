using System.Security.Cryptography;
using System.Text;
using System.Xml;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Identity.ShowId;
using NeuroAccessMaui.UI.Pages.Identity.TransferIdentity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Onboarding;
using Waher.Content.Xml;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// The actions on the user's own ID: showing it and sending it to someone, and the ones that move it or can't be undone,
	/// moving it to a new phone, reporting it as misused, and starting over with a new ID. Each asks the user, once, to
	/// confirm who they are, after the user has chosen and seen what happens.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Every way the app shows or sends the user's ID goes through <see cref="ShareAsync"/>: Show my ID, the share sheet,
	/// contact requests, the ID in a chat, and saying yes to a request for the ID. How it asks is decided by
	/// <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/>. The user's ID, as XML that can be sent, is only made here.
	/// </para>
	/// <para>
	/// Reporting the ID and starting over are strong purposes (see
	/// <see cref="NeuroAccessMaui.Services.Authentication.Policy.UnlockPolicy.RequiresStrongConfirmation"/>), so they always
	/// need a fresh PIN or a strong fingerprint or face check, and the PIN sheet and the fingerprint prompt show a line that
	/// says what the user confirms. Moving the ID needs the PIN itself, which goes into the transfer. Profile and Your ID both
	/// use these actions, so they behave the same.
	/// </para>
	/// </remarks>
	/// <param name="AuthenticationService">Confirms who the user is.</param>
	public sealed class OwnIdActions(IAuthenticationService AuthenticationService)
	{
		/// <summary>
		/// Lets one share run at a time, so a second tap, or a second page, can't open a second sheet or PIN prompt while one
		/// is open. One instance for the whole app is right, since the user can answer only one prompt at a time.
		/// </summary>
		private static readonly SemaphoreSlim shareLock = new(1, 1);

		private readonly IAuthenticationService authenticationService = AuthenticationService;

		/// <summary>
		/// Moves the user's ID to a new phone: after the user has chosen to and entered the PIN, the app makes a one-time code
		/// for the new phone to scan, and shows it.
		/// </summary>
		/// <param name="SetBusy">Tells the page that the code is being made, and when it is done.</param>
		/// <returns>A task that completes when the code is shown, or the user stopped.</returns>
		public async Task MoveToNewPhoneAsync(Action<bool> SetBusy)
		{
			if (ServiceRef.TagProfile.LegalIdentity is null)
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.Move))
					return;

				string? Password = await this.authenticationService.InputPasswordAsync(AuthenticationPurpose.TransferIdentity);
				if (Password is null)
					return;

				SetBusy(true);

				try
				{
					string? Url = await CreateTransferLinkAsync(Password);

					if (Url is null)
					{
						await ServiceRef.UiService.DisplayAlert(
							ServiceRef.Localizer[nameof(AppResources.ErrorTitle)],
							ServiceRef.Localizer[nameof(AppResources.UnexpectedResponse)]);
						return;
					}

					await ServiceRef.NavigationService.GoToAsync(nameof(TransferIdentityPage), new TransferIdentityNavigationArgs(Url));
				}
				finally
				{
					SetBusy(false);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Reports the user's ID as misused, after the user has chosen to and confirmed who they are, so nobody can use it any
		/// more, and lets the user get a new ID.
		/// </summary>
		/// <returns>A task that completes when the ID is reported, or the user stopped.</returns>
		public async Task ReportMisusedAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.Report))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdReportMisusedDetails)];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ReportAsCompromized, true, Details))
					return;

				(bool Succeeded, LegalIdentity? CompromisedIdentity) = await ServiceRef.NetworkService.TryRequest(
					() => ServiceRef.XmppService.CompromiseLegalIdentity(Identity.Id));

				if (Succeeded && CompromisedIdentity is not null)
				{
					await ServiceRef.TagProfile.CompromiseLegalIdentity(CompromisedIdentity);
					await GetNewIdAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Starts over with a new ID, after the user has chosen to and confirmed who they are: the ID is removed from the app,
		/// and the user applies again.
		/// </summary>
		/// <returns>A task that completes when the ID is removed, or the user stopped.</returns>
		public async Task StartOverAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.StartOver))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdStartOverDetails)];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RevokeIdentity, true, Details))
					return;

				(bool Succeeded, LegalIdentity? RevokedIdentity) = await ServiceRef.NetworkService.TryRequest(async () =>
				{
					try
					{
						return await ServiceRef.XmppService.ObsoleteLegalIdentity(Identity.Id);
					}
					catch (ForbiddenException)
					{
						// The server no longer lets this ID be changed, so it is only removed from the app.
						return null;
					}
				});

				if (Succeeded)
				{
					if (RevokedIdentity is not null)
						await ServiceRef.TagProfile.RevokeLegalIdentity(RevokedIdentity);
					else
						await ServiceRef.TagProfile.ClearLegalIdentity();

					await GetNewIdAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		#region Showing and sending the ID

		/// <summary>
		/// Shows or sends the user's ID one way, once the user has agreed: every way the app does so goes through here. As
		/// <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/> decides, a sheet first lists what the other person gets when no
		/// page has, and then the user confirms who they are, with a line on the PIN sheet that says what they confirm. Only
		/// then is the ID shown or sent.
		/// </summary>
		/// <param name="Act">The way the ID is shown or sent.</param>
		/// <param name="RecipientName">The name of the one who gets the ID, from their checked ID or the user's own contact, if
		/// known. It is cleaned and shortened before it is shown.</param>
		/// <param name="Send">Shows or sends the ID, once the user has agreed. Returns if it did.</param>
		/// <param name="RecipientAddress">The chat address of the one who gets the ID, if known. Without a name, it is shown in
		/// full, so a name someone chose for themselves never stands in for who they are.</param>
		/// <param name="WaitsForTurn">If the share waits while another one is open, as one that runs in the background does,
		/// such as asking back after a request. A share the user just tapped is refused instead, and the user is told to
		/// finish the one that is open.</param>
		/// <returns>If the ID was shown or sent. False when the user stopped, when another share was open, and when nothing was
		/// shown or sent.</returns>
		public static async Task<bool> ShareAsync(OwnIdShareAct Act, string? RecipientName, Func<Task<bool>> Send,
			string? RecipientAddress = null, bool WaitsForTurn = false)
		{
			ArgumentNullException.ThrowIfNull(Send);

			// Only one share at a time, so only one sheet or prompt about the user's ID is ever open.
			if (WaitsForTurn)
				await shareLock.WaitAsync();
			else if (!await shareLock.WaitAsync(0))
			{
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.IdShareBusy)]);
				return false;
			}

			try
			{
				OwnIdShareCheck Check = IdShareRules.CheckFor(Act);
				string? Name = IdShareRules.RecipientLabel(RecipientName, RecipientAddress);

				if (Check.AsksWhatTheyGet && !await IdSendSheet.AskAsync(Act, Name, ServiceRef.TagProfile.LegalIdentity))
					return false;

				string? Details = DetailsOf(Act, Check.NamesRecipient ? Name : null);
				if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(Check.Purpose, Check.Force, Details))
					return false;

				return await Send();
			}
			finally
			{
				shareLock.Release();
			}
		}

		/// <summary>
		/// Opens Show my ID, the user's ID for a person in front of them, with the code of the ID to scan, once the user has
		/// confirmed who they are.
		/// </summary>
		/// <param name="FromYourId">If Your ID opens it, so its "See all details" goes back to Your ID.</param>
		/// <returns>If the page was opened.</returns>
		public static Task<bool> ShowMyIdAsync(bool FromYourId = false)
		{
			return ShareAsync(OwnIdShareAct.ShowCode, null, async () =>
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ShowIdPage), new ShowIdNavigationArgs(FromYourId));
				return true;
			});
		}

		/// <summary>
		/// Opens Your ID, the page where the user looks after their ID, once the user has confirmed who they are, as Profile
		/// does.
		/// </summary>
		/// <returns>If the page was opened.</returns>
		public static async Task<bool> OpenYourIdAsync()
		{
			if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(AuthenticationPurpose.ViewId))
				return false;

			await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage));
			return true;
		}

		/// <summary>
		/// Sends someone a contact request, which carries the user's whole ID, once the user has seen what they get and
		/// confirmed who they are. A user without an ID sends a request without one, and is not asked. A request that can't
		/// be sent, such as while the app is offline, is reported to the user.
		/// </summary>
		/// <param name="Address">The chat address the request goes to.</param>
		/// <param name="VerifiedName">The name in the checked ID of the one who gets it, or the user's own name for them, if
		/// any. Without one, the sheet and the PIN sheet show the whole address.</param>
		/// <param name="Prepare">Runs once the user has agreed, before the request is sent, such as saving the contact. Not
		/// run when the user stops.</param>
		/// <param name="WaitsForTurn">If the request waits while another share is open, as a request sent back in the
		/// background does, instead of being refused.</param>
		/// <returns>If the request was sent.</returns>
		public static async Task<bool> SendContactRequestAsync(string Address, string? VerifiedName, Func<Task>? Prepare = null,
			bool WaitsForTurn = false)
		{
			ArgumentException.ThrowIfNullOrEmpty(Address);

			if (!ServiceRef.XmppService.IsOnline)
			{
				await ServiceRef.UiService.DisplayAlert(
					ServiceRef.Localizer[nameof(AppResources.AppNotConnected)],
					ServiceRef.Localizer[nameof(AppResources.PleaseTryAgain)]);
				return false;
			}

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;

			if (Identity is null)
			{
				// The request carries nothing about the user, so nothing is shared and nothing is asked.
				if (Prepare is not null)
					await Prepare();

				return await SendRequestAsync(Address, string.Empty);
			}

			return await ShareAsync(OwnIdShareAct.ContactRequest, VerifiedName, async () =>
			{
				if (Prepare is not null)
					await Prepare();

				return await SendRequestAsync(Address, IdentityXml(Identity));
			}, Address, WaitsForTurn);
		}

		/// <summary>
		/// Sends a contact request, and tells the user if it could not be sent: when writing it fails, or when the connection
		/// was lost meanwhile, so it may never have left the phone. Only a request that was written while connected counts as
		/// sent.
		/// </summary>
		/// <param name="Address">The chat address the request goes to.</param>
		/// <param name="IdXml">The user's ID as XML, or an empty text for none.</param>
		/// <returns>If the request was sent.</returns>
		private static async Task<bool> SendRequestAsync(string Address, string IdXml)
		{
			try
			{
				await ServiceRef.XmppService.RequestPresenceSubscription(Address, IdXml);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
				return false;
			}

			if (ServiceRef.XmppService.IsOnline)
				return true;

			await ServiceRef.UiService.DisplayAlert(
				ServiceRef.Localizer[nameof(AppResources.AppNotConnected)],
				ServiceRef.Localizer[nameof(AppResources.PleaseTryAgain)]);
			return false;
		}

		/// <summary>
		/// Sends the user's whole ID in a chat message, once the user has seen what the other person gets and confirmed who
		/// they are.
		/// </summary>
		/// <param name="VerifiedName">The name in the checked ID of the one the chat is with, or the group's name, if any.
		/// Without one, the sheet and the PIN sheet show the whole chat address.</param>
		/// <param name="Address">The chat address of the one the chat is with, or of the group.</param>
		/// <param name="Send">Sends the message, given the user's ID as XML.</param>
		/// <param name="ToGroup">If the chat is a group, so the sheet says that every member gets the ID.</param>
		/// <returns>If the ID was sent.</returns>
		public static Task<bool> SendInChatAsync(string? VerifiedName, string? Address, Func<string, Task> Send, bool ToGroup = false)
		{
			ArgumentNullException.ThrowIfNull(Send);

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return Task.FromResult(false);

			return ShareAsync(ToGroup ? OwnIdShareAct.GroupMessage : OwnIdShareAct.ChatMessage, VerifiedName, async () =>
			{
				await Send(IdentityXml(Identity));
				return true;
			}, Address);
		}

		/// <summary>
		/// Gets the name the sheets may use for someone, from an ID the app has stored for them: only when the ID's own chat
		/// address is theirs. Otherwise, or without an ID, the sheets show their whole address.
		/// </summary>
		/// <param name="Identity">The ID stored for them, if any.</param>
		/// <param name="ChatAddress">Their chat address.</param>
		/// <returns>The name in the ID, or null.</returns>
		public static string? CheckedNameOf(LegalIdentity? Identity, string? ChatAddress)
		{
			if (Identity is null || !AttachedIdRules.IsOwnedBy(Identity.GetJid(), ChatAddress))
				return null;

			return ContactInfo.GetFriendlyName(Identity);
		}

		/// <summary>
		/// Asks the user before the app asks someone, or several people, to show their ID: a sheet says that the request
		/// carries the user's whole ID and lists what they get, and then the user confirms who they are, with a line that names
		/// who is asked. This is a different act from sharing the user's ID with <see cref="ShareAsync"/>, with its own
		/// purpose, but the one asked gets the user's ID by design.
		/// </summary>
		/// <param name="Authentication">Confirms who the user is.</param>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message, which the sheet then says.</param>
		/// <param name="Name">The name of the one asked, if the app has one. It is cleaned and shortened before it is shown.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="Address">What the app has instead of a name, such as the ID's number, shown in full when there is no
		/// name.</param>
		/// <returns>If the user went on and confirmed who they are. Nothing is asked of anyone otherwise.</returns>
		public static async Task<bool> ConfirmIdRequestAsync(IAuthenticationService Authentication, bool ForPayment, string? Name,
			int Count = 1, string? Address = null)
		{
			ArgumentNullException.ThrowIfNull(Authentication);

			string? Cleaned = Count > 1 ? null : IdShareRules.RecipientLabel(Name, Address);
			IdRequestWording Wording = IdRequestRules.WordingFor(ForPayment, Count, Cleaned is not null);

			if (!await IdRequestSheet.AskAsync(ForPayment, Wording, Cleaned, Count, ServiceRef.TagProfile.LegalIdentity))
				return false;

			string Details = Wording switch
			{
				IdRequestWording.Named => ServiceRef.Localizer[nameof(AppResources.IdRequestDetails), Cleaned ?? string.Empty].Value,
				IdRequestWording.Payment => Cleaned is null
					? ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentDetailsUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentDetails), Cleaned].Value,
				IdRequestWording.Many => ServiceRef.Localizer[nameof(AppResources.IdRequestDetailsMany), Count].Value,
				_ => ServiceRef.Localizer[nameof(AppResources.IdRequestDetailsUnnamed)].Value
			};

			return await Authentication.AuthenticateUserAsync(AuthenticationPurpose.PetitionIdentity, true, Details);
		}

		/// <summary>
		/// Gets the ID card's view of an identity's state.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The state, or <see cref="IdCardIdentityStatus.None"/> without an identity.</returns>
		public static IdCardIdentityStatus StatusOf(LegalIdentity? Identity)
		{
			if (Identity is null)
				return IdCardIdentityStatus.None;

			return Identity.State switch
			{
				IdentityState.Created => IdCardIdentityStatus.Created,
				IdentityState.Approved => IdCardIdentityStatus.Approved,
				IdentityState.Rejected => IdCardIdentityStatus.Rejected,
				IdentityState.Obsoleted => IdCardIdentityStatus.Obsoleted,
				IdentityState.Compromised => IdCardIdentityStatus.Compromised,
				_ => IdCardIdentityStatus.None
			};
		}

		/// <summary>
		/// Gets the line the PIN sheet and the fingerprint prompt show for a way of showing or sending the ID.
		/// </summary>
		/// <param name="Act">The way the ID is shown or sent.</param>
		/// <param name="Name">The cleaned name of the one who gets it, when the line names them.</param>
		/// <returns>The line, or null for none.</returns>
		private static string? DetailsOf(OwnIdShareAct Act, string? Name)
		{
			// The code and the link give nothing without the user's later yes, so they keep the plain check with no line.
			if (Act is OwnIdShareAct.ShowCode or OwnIdShareAct.ShareCode or OwnIdShareAct.CopyLink)
				return null;

			if (Act == OwnIdShareAct.GroupMessage)
			{
				return Name is null
					? ServiceRef.Localizer[nameof(AppResources.IdSendGroupDetailsUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSendGroupDetails), Name].Value;
			}

			if (Name is null)
				return ServiceRef.Localizer[nameof(AppResources.IdShareDetails)].Value;

			return Act == OwnIdShareAct.AnswerRequest
				? ServiceRef.Localizer[nameof(AppResources.PetitionShareIdDetails), Name].Value
				: ServiceRef.Localizer[nameof(AppResources.IdSendDetails), Name].Value;
		}

		/// <summary>
		/// The user's whole ID as XML, as a contact request or a chat message carries it.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>The XML.</returns>
		private static string IdentityXml(LegalIdentity Identity)
		{
			StringBuilder Xml = new();
			Identity.Serialize(Xml, true, true, true, true, true, true, true);
			return Xml.ToString();
		}

		#endregion

		/// <summary>
		/// Takes the user to get a new ID, after the old one was reported or removed.
		/// </summary>
		/// <returns>A task that completes when the user has been taken there.</returns>
		private static Task GetNewIdAsync()
		{
			return ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage),
				new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ReverifyIdentity });
		}

		/// <summary>
		/// Makes the one-time link the new phone scans to take over the ID: the signing keys, the PIN and the account are
		/// encrypted with a new key, the server keeps the encrypted part for a minute, and the link holds the server's code
		/// and the key.
		/// </summary>
		/// <param name="Password">The user's PIN, which the new phone takes over.</param>
		/// <returns>The link, or null if the server did not answer with a code.</returns>
		private static async Task<string?> CreateTransferLinkAsync(string Password)
		{
			StringBuilder Xml = new();
			XmlWriterSettings Settings = XML.WriterSettings(false, true);

			using (XmlWriter Output = XmlWriter.Create(Xml, Settings))
			{
				Output.WriteStartElement("Transfer", ContractsClient.NamespaceOnboarding);

				await ServiceRef.XmppService.ExportSigningKeys(Output);

				Output.WriteStartElement("Pin");
				Output.WriteAttributeString("pin", Password);
				Output.WriteEndElement();

				Output.WriteStartElement("Account", ContractsClient.NamespaceOnboarding);
				Output.WriteAttributeString("domain", ServiceRef.TagProfile.Domain);
				Output.WriteAttributeString("userName", ServiceRef.TagProfile.Account);
				Output.WriteAttributeString("password", ServiceRef.TagProfile.XmppPasswordHash);

				if (!string.IsNullOrEmpty(ServiceRef.TagProfile.XmppPasswordHashMethod))
					Output.WriteAttributeString("passwordMethod", ServiceRef.TagProfile.XmppPasswordHashMethod);

				Output.WriteEndElement();
				Output.WriteEndElement();
			}

			using RandomNumberGenerator Rnd = RandomNumberGenerator.Create();
			byte[] Data = Encoding.UTF8.GetBytes(Xml.ToString());
			byte[] Key = new byte[16];
			byte[] IV = new byte[16];

			Rnd.GetBytes(Key);
			Rnd.GetBytes(IV);

			using Aes Aes = Aes.Create();
			Aes.BlockSize = 128;
			Aes.KeySize = 256;
			Aes.Mode = CipherMode.CBC;
			Aes.Padding = PaddingMode.PKCS7;

			using ICryptoTransform Transform = Aes.CreateEncryptor(Key, IV);
			byte[] Encrypted = Transform.TransformFinalBlock(Data, 0, Data.Length);

			Xml.Clear();

			using (XmlWriter Output = XmlWriter.Create(Xml, Settings))
			{
				Output.WriteStartElement("Info", ContractsClient.NamespaceOnboarding);
				Output.WriteAttributeString("base64", Convert.ToBase64String(Encrypted));
				Output.WriteAttributeString("once", "true");
				Output.WriteAttributeString("expires", XML.Encode(DateTime.UtcNow.AddMinutes(1)));
				Output.WriteEndElement();
			}

			XmlElement Response = await ServiceRef.XmppService.IqSetAsync(Constants.Domains.OnboardingDomain, Xml.ToString());

			foreach (XmlNode N in Response.ChildNodes)
			{
				if (N is XmlElement Info && Info.LocalName == "Code" && Info.NamespaceURI == ContractsClient.NamespaceOnboarding)
				{
					string Code = XML.Attribute(Info, "code");
					string Url = "obinfo:" + Constants.Domains.IdDomain + ":" + Code + ":" +
						Convert.ToBase64String(Key) + ":" + Convert.ToBase64String(IV);

					await ServiceRef.XmppService.AddTransferCode(Code);
					return Url;
				}
			}

			return null;
		}
	}
}
