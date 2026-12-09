namespace NeuroAccessMaui.UITests.Screens.Kyc;

/// <summary>Drives the Applications page: opens a template or the current application and checks its state.</summary>
internal sealed class ApplicationsScreen
{
	private readonly UiSession session;
	private MobileUi Ui => this.session.Ui;
	internal ApplicationsScreen(UiSession Session) => this.session = Session;

	internal void AssertDisplayed()
	{
		this.Ui.Find(AutomationIds.ScreenApplicationsCatalog);
		this.Ui.Find(AutomationIds.LabelApplicationsCatalogTitle, AutomationIds.ScreenApplicationsCatalog);
	}

	internal void OpenFromHome()
	{
		this.Ui.Find(AutomationIds.ScreenMainHome);
		// The ID card's button opens the list while no application shows under the card. With an application, the row under
		// the card opens that application, its form or its status, never the list, so the list opens from Profile instead.
		string Entry = this.Ui.Any(AutomationIds.ButtonMainHomeApplyidentity, AutomationIds.ButtonMainHomeApplicationrow);
		if (Entry == AutomationIds.ButtonMainHomeApplyidentity)
		{
			this.Ui.Click(AutomationIds.ButtonMainHomeApplyidentity, AutomationIds.ScreenMainHome);
			this.AssertDisplayed();
		}
		else
			this.OpenFromProfile();
	}

	// Opens the list through Profile and settings, whatever the ID card on Home shows.
	internal void OpenFromProfile()
	{
		this.Ui.Find(AutomationIds.ScreenMainHome);
		this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeSettings, AutomationIds.ControlMainHomeScroll, Down: false);
		this.Ui.Click(AutomationIds.ButtonMainHomeSettings, AutomationIds.ScreenMainHome);
		this.Ui.Find(AutomationIds.ScreenMainSettings);
		this.Ui.Reveal(AutomationIds.ButtonMainSettingsIdapplications, AutomationIds.ScreenMainSettings);
		this.Ui.Click(AutomationIds.ButtonMainSettingsIdapplications, AutomationIds.ScreenMainSettings);
		this.AssertDisplayed();
	}

	internal void OpenNew()
	{
		this.AssertDisplayed();
		string Key = this.session.Settings.Required("KYC_TEMPLATE_ITEM_ID");
		string Item = AutomationIds.ForKey(AutomationIds.ItemApplicationsCatalogTemplate, Key);
		this.Ui.Reveal(Item, AutomationIds.ControlApplicationsCatalogScroll);
		this.Ui.Click(Item, AutomationIds.ScreenApplicationsCatalog);
		// A document/NFC template must fail here; never bypass its evidence requirement.
		this.Ui.Find(AutomationIds.ScreenKycProcess);
	}

	internal void OpenExisting()
	{
		this.AssertDisplayed();
		string Draft = AutomationIds.ForKey(AutomationIds.LabelApplicationsCatalogState, "notsent");
		string Found = this.Ui.Any(Draft,
			AutomationIds.ForKey(AutomationIds.LabelApplicationsCatalogState, "checking"),
			AutomationIds.ForKey(AutomationIds.LabelApplicationsCatalogState, "waitingforconfirmation"));
		bool Review = Found != Draft;
		this.Ui.Click(AutomationIds.ButtonApplicationsCatalogCurrent, AutomationIds.ScreenApplicationsCatalog);
		if (Review)
		{
			this.Ui.Find(AutomationIds.ScreenKycStatus);
			// The state key tells the states apart; a pending review may still be checked or already wait for confirmation.
			string[] States = this.session.Settings.Required("KYC_REVIEW_STAGE") == "finalizing"
				? new[] { AutomationIds.ForKey(AutomationIds.ControlKycStatusState, "finishing") }
				: new[]
				{
					AutomationIds.ForKey(AutomationIds.ControlKycStatusState, "checking"),
					AutomationIds.ForKey(AutomationIds.ControlKycStatusState, "waitingforpeople")
				};
			this.Ui.Any(States);
			// The status page closes with the Close button in its header, which has an icon and a spoken name only.
			this.Ui.Find(AutomationIds.ButtonKycStatusApplications, AutomationIds.ScreenKycStatus);
			// While the application waits, seeing what was sent is a quiet link; in review, a row in the Your application card.
			string Sent = this.Ui.Any(AutomationIds.ButtonKycStatusSentdetails, AutomationIds.ButtonKycStatusSentrow);
			this.Ui.Action(Sent, this.session.Text["KycSeeWhatYouSent"], true, AutomationIds.ScreenKycStatus);
			this.Ui.Click(Sent, AutomationIds.ScreenKycStatus);
		}
		this.Ui.Find(AutomationIds.ScreenKycProcess);
	}

	internal void AssertApproved()
	{
		this.AssertDisplayed();
		this.Ui.Until(() => this.Ui.Visible(AutomationIds.ForKey(AutomationIds.LabelApplicationsCatalogState, "approved"),
			AutomationIds.ScreenApplicationsCatalog), "the current application to be approved");
		this.Ui.Find(AutomationIds.ButtonApplicationsCatalogCurrent, AutomationIds.ScreenApplicationsCatalog, Ready: true);
	}

	internal void OpenApproved()
	{
		this.AssertApproved();
		this.Ui.Click(AutomationIds.ButtonApplicationsCatalogCurrent, AutomationIds.ScreenApplicationsCatalog);
		this.Ui.Find(AutomationIds.ScreenIdentityCard);
	}

	internal void ReturnHome()
	{
		this.AssertDisplayed();
		this.Ui.Click(AutomationIds.ButtonApplicationsCatalogBack, AutomationIds.ScreenApplicationsCatalog);
		this.Ui.Hidden(AutomationIds.ScreenApplicationsCatalog);
		// The list opened from Profile and settings returns there first.
		if (this.Ui.Any(AutomationIds.ScreenMainHome, AutomationIds.ScreenMainSettings) == AutomationIds.ScreenMainSettings)
			this.Ui.Click(AutomationIds.ButtonMainSettingsBack, AutomationIds.ScreenMainSettings);
		this.Ui.Find(AutomationIds.ScreenMainHome);
	}
}
