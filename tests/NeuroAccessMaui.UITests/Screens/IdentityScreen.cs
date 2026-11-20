using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UITests.Screens;

/// <summary>Checks an identity: on Show my ID, which Home opens, or on the ID page, which Profile's Personal details and a scanned
/// code open. The ID number is read on the ID page's technical details sheet.</summary>
internal sealed class IdentityScreen
{
	private readonly UiSession session;
	private MobileUi Ui => this.session.Ui;
	internal IdentityScreen(UiSession Session) => this.session = Session;

	private bool OnShowId => this.Ui.Visible(AutomationIds.ScreenIdentityShowid);

	internal void AssertApproved()
	{
		string[] Approved = [this.session.Text["IdCardChipVerified"], this.session.Text["IdCardChipBasic"]];
		// Show my ID states a verified Personal ID as a line that names the provider.
		string VerifiedBy = @"\A" + Regex.Escape(this.session.Text["IdVerifiedBy"]).Replace(Regex.Escape("{0}"), ".+") + @"\z";
		string Screen = this.Ui.Any(AutomationIds.ScreenIdentityShowid, AutomationIds.ScreenIdentityCard);
		string State = Screen == AutomationIds.ScreenIdentityShowid ? AutomationIds.LabelIdentityShowidState : AutomationIds.LabelIdentityCardState;
		this.Ui.LabelMatches(State, Value => Approved.Contains(Value) || Regex.IsMatch(Value, VerifiedBy), "an approved ID's state", Screen);
	}

	internal string ReadId()
	{
		if (this.OnShowId)
			this.OpenOwnIdPage();

		this.Ui.Reveal(AutomationIds.ButtonIdentityCardTechnical, AutomationIds.ScreenIdentityCard);
		this.Ui.Click(AutomationIds.ButtonIdentityCardTechnical, AutomationIds.ScreenIdentityCard);
		this.Ui.Find(AutomationIds.PopupIdentityCardTechnical);
		string Name = AutomationIds.ForKey(AutomationIds.LabelIdentityCardFieldname, "IDENTITY_ID");
		string Value = AutomationIds.ForKey(AutomationIds.LabelIdentityCardFieldvalue, "IDENTITY_ID");
		this.Ui.Find(Name, AutomationIds.PopupIdentityCardTechnical);
		string IdentityId = this.Ui.Read(Value, AutomationIds.PopupIdentityCardTechnical).Trim();
		this.Ui.Click(AutomationIds.ButtonSharedSheetClose, AutomationIds.PopupIdentityCardTechnical);
		this.Ui.Hidden(AutomationIds.PopupIdentityCardTechnical);
		Assert.IsTrue(Regex.IsMatch(IdentityId, @"^[^\s@]+@[^\s@]+$"), $"'{IdentityId}' is not a valid identity ID.");
		return IdentityId;
	}

	internal void AssertIdentity(string FirstName, string ExpectedId)
	{
		this.AssertApproved();
		string Screen = this.OnShowId ? AutomationIds.ScreenIdentityShowid : AutomationIds.ScreenIdentityCard;
		string NameLabel = Screen == AutomationIds.ScreenIdentityShowid ? AutomationIds.LabelIdentityShowidName : AutomationIds.LabelIdentityCardName;
		this.Ui.LabelMatches(NameLabel,
			Value => Value == FirstName || Value.StartsWith(FirstName + " ", StringComparison.Ordinal), $"a name starting with '{FirstName}'", Screen);
		Assert.AreEqual(ExpectedId, this.ReadId(), "The identity card shows another identity.");
	}

	/// <summary>Closes Show my ID or the ID page, and goes back from Profile too when the ID page was opened from there.</summary>
	internal void Close(string Destination)
	{
		if (this.OnShowId)
		{
			this.Ui.Click(AutomationIds.ButtonIdentityShowidClose, AutomationIds.ScreenIdentityShowid);
			this.Ui.Hidden(AutomationIds.ScreenIdentityShowid);
		}
		else
		{
			this.Ui.Click(AutomationIds.ButtonIdentityCardBack, AutomationIds.ScreenIdentityCard);
			this.Ui.Hidden(AutomationIds.ScreenIdentityCard);
		}

		if (Destination != AutomationIds.ScreenMainSettings && this.Ui.Any(Destination, AutomationIds.ScreenMainSettings) == AutomationIds.ScreenMainSettings)
			this.Ui.Click(AutomationIds.ButtonMainSettingsBack, AutomationIds.ScreenMainSettings);

		this.Ui.Find(Destination);
	}

	internal string CopyLink()
	{
		this.AssertApproved();
		this.session.SetClipboard("");
		this.Ui.Image(AutomationIds.ImageIdentityShowidQr, AutomationIds.ScreenIdentityShowid);
		this.Ui.Click(AutomationIds.ImageIdentityShowidQr, AutomationIds.ScreenIdentityShowid);
		// The link only lets someone ask for the ID, so copying it asks for nothing and says so in a toast.
		this.Ui.Text(this.session.Text["IdCopiedSuccessfully"]);
		string Link = this.session.GetClipboard();
		Assert.IsTrue(Uri.TryCreate(Link, UriKind.Absolute, out _) && !Link.Any(char.IsWhiteSpace), $"Copied identity link '{Link}' is not a valid URI.");
		return Link;
	}

	/// <summary>Goes from Show my ID to the user's own ID page: back to Home, then Profile and Personal details, with the PIN when
	/// the app asks for it.</summary>
	private void OpenOwnIdPage()
	{
		this.Ui.Click(AutomationIds.ButtonIdentityShowidClose, AutomationIds.ScreenIdentityShowid);
		this.Ui.Hidden(AutomationIds.ScreenIdentityShowid);
		AccountScreen Account = new AccountScreen(this.session);
		Account.OpenSettings();
		Account.SettingsAction(AutomationIds.ButtonMainSettingsPersonaldetails);
		if (this.Ui.Any(AutomationIds.ScreenIdentityCard, AutomationIds.PopupSecurityPassword) == AutomationIds.PopupSecurityPassword)
			Account.EnterPin(this.session.Settings.Pin(), AutomationIds.ScreenIdentityCard);
		this.Ui.Find(AutomationIds.ScreenIdentityCard);
	}
}
