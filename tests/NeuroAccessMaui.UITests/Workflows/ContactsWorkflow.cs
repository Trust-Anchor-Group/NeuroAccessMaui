using NeuroAccessMaui.UITests.Screens;

namespace NeuroAccessMaui.UITests.Workflows;

/// <summary>Exchanges identities with a peer through QR links and petitions, and checks the saved contact.</summary>
internal sealed class ContactsWorkflow
{
	private readonly UiSession session;
	internal ContactsWorkflow(UiSession Session) => this.session = Session;

	/// <summary>Opens a peer's identity link and returns true when the peer has to accept a petition first.</summary>
	internal bool Request(string Link)
	{
		ScannerScreen Scanner = new ScannerScreen(this.session);
		Scanner.OpenManual();
		Scanner.EnterLink(Link);
		return new ContactsScreen(this.session).AwaitPetitionSent();
	}

	/// <summary>Opens an approved peer's identity link, checks the identity and saves it as a contact.</summary>
	internal void AddScanned(string Link, string ExpectedId)
	{
		Assert.IsFalse(this.Request(Link), "The peer has not accepted the identity petition.");
		IdentityScreen Identity = new IdentityScreen(this.session);
		Identity.AssertApproved();
		Assert.AreEqual(ExpectedId, Identity.ReadId(), "The scanned identity differs from the peer's.");
		new ContactsScreen(this.session).AddContact();
	}

	/// <summary>Accepts the peer's incoming identity petition with the PIN and saves the peer as a contact.</summary>
	internal void AcceptRequest()
	{
		ContactsScreen Contacts = new ContactsScreen(this.session);
		if (!Contacts.OpenPetition())
		{
			Contacts.AcceptPetition();
			new AccountScreen(this.session).EnterPin(this.session.Settings.Pin(), AutomationIds.ScreenPetitionsIdentity);
			Contacts.AwaitPetitionApproved();
		}
		Contacts.AddContact();
	}

	/// <summary>Opens the saved peer's contact card, which shows the peer's ID number, and checks that the ID is verified.</summary>
	/// <remarks>The card has no way to the identity page any more. Its verified chip shows only when the app found the peer's ID
	/// approved, so it stands in for the identity page's Approved state.</remarks>
	internal void VerifySaved(string Peer)
	{
		ContactsScreen Contacts = new ContactsScreen(this.session);
		Contacts.OpenDetails(Peer);
		Contacts.AssertVerified();
	}
}
