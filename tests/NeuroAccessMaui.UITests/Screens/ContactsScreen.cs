using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UITests.Screens;

/// <summary>Drives the contact list, contact cards, chats, identity petitions and the add-contact action on a peer's identity.</summary>
internal sealed class ContactsScreen
{
	private const int maxListScrolls = 30;
	private const int maxCardScrolls = 6;
	private readonly UiSession session;
	private readonly Dictionary<string, string> chatAddresses = new Dictionary<string, string>(StringComparer.Ordinal);
	private MobileUi Ui => this.session.Ui;
	private AppTranslations Text => this.session.Text;
	internal ContactsScreen(UiSession Session) => this.session = Session;

	internal void OpenList()
	{
		this.Ui.Find(AutomationIds.ScreenMainHome);
		// Home keeps its scroll, so it goes back to the top first, and the Contacts row is then found scrolling down.
		this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeSettings, AutomationIds.ControlMainHomeScroll, Down: false);
		this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeContacts, AutomationIds.ControlMainHomeScroll);
		this.Ui.Click(AutomationIds.ButtonMainHomeContacts, AutomationIds.ScreenMainHome);
		this.Ui.Find(AutomationIds.ScreenContactsList);
	}

	/// <summary>Opens the contact card of the peer with the given identity ID, and notes the peer's chat address, which keys their chat.</summary>
	/// <remarks>Contact rows are keyed by the contact card's own ID, which the test can't know, so each contact's card is opened in
	/// turn until one shows the peer's ID number.</remarks>
	internal void OpenDetails(string Peer)
	{
		this.OpenList();
		By Rows = this.session.Platform.LocatorStartingWith(AutomationIds.ItemContactsListContact + "_key_", this.session.Settings.AppId);
		HashSet<string> Checked = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i <= maxListScrolls; i++)
		{
			IWebElement List = this.Ui.Find(AutomationIds.ControlContactsListScroll, AutomationIds.ScreenContactsList);
			string[] Keys = List.FindElements(Rows).Where(this.Ui.IsVisible).Select(RowId).Where(Key => Key.Length > 0 && !Checked.Contains(Key)).ToArray();
			if (i > 0 && Keys.Length == 0)
				break;
			foreach (string Key in Keys)
			{
				Checked.Add(Key);
				this.Ui.Reveal(Key, AutomationIds.ControlContactsListScroll, maxListScrolls);
				this.Ui.Click(Key, AutomationIds.ScreenContactsList);
				this.Ui.Find(AutomationIds.ScreenContactsCard);
				if (this.ReadCardLegalId() == Peer)
				{
					this.chatAddresses[Peer] = this.ReadCardChatAddress();
					return;
				}
				this.Ui.Click(AutomationIds.ButtonContactsCardBack, AutomationIds.ScreenContactsCard);
				this.Ui.Hidden(AutomationIds.ScreenContactsCard);
				this.Ui.Find(AutomationIds.ScreenContactsList);
			}
			this.Ui.Scroll(AutomationIds.ControlContactsListScroll);
		}
		Assert.Fail($"No saved contact shows the ID {Peer}.");
	}

	/// <summary>Checks that the open contact card says the contact's ID is verified, which it does only for an approved ID.</summary>
	internal void AssertVerified()
	{
		this.RevealOnCard(AutomationIds.LabelContactsCardVerified, false);
		this.Ui.Find(AutomationIds.LabelContactsCardVerified, AutomationIds.ScreenContactsCard);
	}

	/// <summary>Opens the chat with the peer from their contact card.</summary>
	internal void OpenChat(string Peer)
	{
		this.OpenDetails(Peer);
		this.RevealOnCard(AutomationIds.ButtonContactsCardMessage, false);
		this.Ui.Click(AutomationIds.ButtonContactsCardMessage, AutomationIds.ScreenContactsCard);
		this.AssertChat(Peer);
	}

	/// <summary>Checks that the chat with the peer is open. Its heading is keyed by the peer's chat address, noted when their card was opened.</summary>
	internal void AssertChat(string Peer)
	{
		Assert.IsTrue(this.chatAddresses.TryGetValue(Peer, out string? Address), $"The chat address of {Peer} is unknown; open their chat with OpenChat first.");
		this.Ui.Find(AutomationIds.ScreenContactsChat);
		this.Ui.Find(AutomationIds.ForKey(AutomationIds.LabelContactsChatPeer, Address!), AutomationIds.ScreenContactsChat);
	}

	internal void Send(string Message, string Peer)
	{
		this.AssertChat(Peer);
		this.Ui.Enter(AutomationIds.InputContactsChatMessage, Message, AutomationIds.ScreenContactsChat);
		this.Ui.Click(AutomationIds.ButtonContactsChatSend, AutomationIds.ScreenContactsChat);
		this.AwaitMessage(Message, Peer, true);
	}

	internal void AwaitMessage(string Message, string Peer, bool Sent = false)
	{
		this.AssertChat(Peer);
		By Bubbles = this.session.Platform.LocatorStartingWith(
			(Sent ? AutomationIds.ItemContactsChatSent : AutomationIds.ItemContactsChatReceived) + "_key_", this.session.Settings.AppId);
		this.Ui.Until(() =>
		{
			IWebElement Scroll = this.Ui.Find(AutomationIds.ControlContactsChatScroll, AutomationIds.ScreenContactsChat);
			int Matches = Scroll.FindElements(Bubbles).Sum(Bubble => this.Ui.TextElements(Value => Value.Trim() == Message, Bubble).Count);
			Assert.IsTrue(Matches <= 1, $"'{Message}' appears {Matches} times in the chat.");
			return Matches == 1;
		}, Sent ? $"the sent message '{Message}'" : $"the received message '{Message}'", Sent ? 30 : 120);
	}

	/// <summary>Waits for the result of opening a peer's identity link and returns true when a petition was sent instead of the identity opening.</summary>
	internal bool AwaitPetitionSent()
	{
		string Result = this.Ui.Wait(() => this.Ui.TextElements(Value => Value == this.Text["PetitionSent"]).Count > 0
			? "sent" : this.Ui.Visible(AutomationIds.ScreenIdentityCard) ? "approved" : null, "the petition to be sent or the identity to open", 120);
		if (Result == "sent")
			this.Ui.Text(this.Text["Ok"]).Click();
		return Result == "sent";
	}

	/// <summary>Opens an incoming identity petition, which the app usually opens by itself, and returns whether it is already approved.</summary>
	internal bool OpenPetition()
	{
		string Petition = AutomationIds.ScreenPetitionsIdentity;
		try { this.Ui.Until(() => this.Ui.Visible(Petition), "the identity petition to open", 120); }
		catch (AssertFailedException)
		{
			this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeNotifications, AutomationIds.ControlMainHomeScroll, Down: false);
			this.Ui.Click(AutomationIds.ButtonMainHomeNotifications, AutomationIds.ScreenMainHome);
			this.Ui.Find(AutomationIds.ScreenMainNotifications);
			string Pattern = "\\A" + Regex.Escape(this.Text["NotificationPetitionIdentityTitle"]).Replace(Regex.Escape("{0}"), ".+") + "\\z";
			IWebElement Request = this.Ui.Wait(() => this.Ui.TextElements(Value => Regex.IsMatch(Value, Pattern),
				this.Ui.Find(AutomationIds.ScreenMainNotifications)).FirstOrDefault(), "the identity petition notification");
			Request.Click();
			this.Ui.Find(Petition);
		}
		return this.Ui.Read(AutomationIds.LabelPetitionsIdentityState, Petition) == this.Text["IdentityState_Approved"];
	}

	/// <summary>Taps Accept on the open petition; the app then asks for the PIN.</summary>
	internal void AcceptPetition()
	{
		this.Ui.Reveal(AutomationIds.ButtonPetitionsIdentityAccept, AutomationIds.ScreenPetitionsIdentity, 15);
		this.Ui.Click(AutomationIds.ButtonPetitionsIdentityAccept, AutomationIds.ScreenPetitionsIdentity);
	}

	internal void AwaitPetitionApproved() =>
		this.Ui.Until(() => this.Ui.Read(AutomationIds.LabelPetitionsIdentityState, AutomationIds.ScreenPetitionsIdentity)
			== this.Text["IdentityState_Approved"], "the petition identity to be approved");

	/// <summary>Opens the technical details on the open contact card and reads the contact's ID number, or null when it has none.</summary>
	private string? ReadCardLegalId()
	{
		this.RevealOnCard(AutomationIds.ButtonContactsCardTechnical, true);
		this.Ui.Click(AutomationIds.ButtonContactsCardTechnical, AutomationIds.ScreenContactsCard);
		return this.RevealOnCard(AutomationIds.LabelContactsCardLegalid, true)
			? this.Ui.Read(AutomationIds.LabelContactsCardLegalid, AutomationIds.ScreenContactsCard).Trim()
			: null;
	}

	/// <summary>Reads the chat address in the technical details of the open contact card, which ReadCardLegalId has opened.</summary>
	private string ReadCardChatAddress()
	{
		Assert.IsTrue(this.RevealOnCard(AutomationIds.LabelContactsCardChataddress, false), "The contact card shows no chat address.");
		return this.Ui.Read(AutomationIds.LabelContactsCardChataddress, AutomationIds.ScreenContactsCard).Trim();
	}

	/// <summary>Scrolls the open contact card until a control is visible, and returns whether it became visible.</summary>
	private bool RevealOnCard(string Id, bool Down)
	{
		for (int i = 0; i <= maxCardScrolls; i++)
		{
			if (this.Ui.Visible(Id, AutomationIds.ScreenContactsCard))
				return true;
			if (i < maxCardScrolls)
				this.Ui.Scroll(AutomationIds.ControlContactsCardScroll, Down);
		}
		return false;
	}

	/// <summary>The automation ID of a list row, as the platform reports it: the resource ID on Android and the name on iOS.</summary>
	private static string RowId(IWebElement Row) => Row.GetAttribute("resource-id") ?? Row.GetAttribute("name") ?? "";

	/// <summary>Saves the peer shown on the open identity or petition screen as a contact, unless it already is one.</summary>
	internal void AddContact()
	{
		for (int i = 0; i < 15; i++)
		{
			if (this.Ui.TextElements(Value => Value == this.Text["RemoveContact"]).Count > 0)
				return;
			if (this.Ui.TextElements(Value => Value == this.Text["AddContact"]).Count > 0)
			{
				this.Ui.Text(this.Text["AddContact"]).Click();
				this.Ui.Text(this.Text["RemoveContact"]);
				Assert.IsTrue(this.Ui.TextElements(Value => Value == this.Text["AddContact"]).Count == 0, "Add Contact remains visible after saving.");
				return;
			}
			this.Ui.Scroll();
		}
		Assert.Fail("Contact actions could not be reached by scrolling.");
	}
}
