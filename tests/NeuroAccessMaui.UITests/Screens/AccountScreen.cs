using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UITests.Screens;

/// <summary>Drives Home, the PIN popup and Settings.</summary>
internal sealed class AccountScreen
{
	private readonly UiSession session;
	private MobileUi Ui => this.session.Ui;
	private AppTranslations Text => this.session.Text;
	internal AccountScreen(UiSession Session) => this.session = Session;

	internal void Home() => this.Ui.Find(AutomationIds.ScreenMainHome);

	internal void OpenIdentity(bool RequirePin = false, bool Authenticated = false)
	{
		this.Home();
		// A tap on the ID card shows the ID.
		this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeIdcard, AutomationIds.ControlMainHomeScroll, Down: false);
		this.Ui.Click(AutomationIds.ButtonMainHomeIdcard, AutomationIds.ScreenMainHome);
		if (RequirePin)
			this.AssertPin();
		else if (Authenticated)
			this.Ui.Find(AutomationIds.ScreenIdentityShowid);
		else if (this.Ui.Any(AutomationIds.ScreenIdentityShowid, AutomationIds.PopupSecurityPassword) == AutomationIds.PopupSecurityPassword)
			this.EnterPin(this.session.Settings.Pin(), AutomationIds.ScreenIdentityShowid);
	}

	internal void AssertPin()
	{
		string Popup = AutomationIds.PopupSecurityPassword;
		this.Ui.Find(Popup);
		this.Ui.Find(AutomationIds.LabelSecurityPasswordTitle, Popup);
		this.Ui.Input(AutomationIds.InputSecurityPasswordValue, Popup, Expected: "");
		this.Ui.Enabled(AutomationIds.ButtonSecurityPasswordEnter, false, Popup);
		this.Ui.Find(AutomationIds.ButtonSecurityPasswordCancel, Popup, Ready: true);
	}

	internal void EnterPin(string Pin, string Destination)
	{
		this.Ui.Enter(AutomationIds.InputSecurityPasswordValue, Pin, AutomationIds.PopupSecurityPassword);
		this.Ui.Click(AutomationIds.ButtonSecurityPasswordEnter, AutomationIds.PopupSecurityPassword);
		this.Ui.Hidden(AutomationIds.PopupSecurityPassword);
		this.Ui.Find(Destination);
	}

	internal void RejectPin(string Pin)
	{
		string Popup = AutomationIds.PopupSecurityPassword;
		this.Ui.Enter(AutomationIds.InputSecurityPasswordValue, Pin, Popup);
		this.Ui.Click(AutomationIds.ButtonSecurityPasswordEnter, Popup);
		// Locks survive restarts, so the tries left depend on earlier runs: any of the wrong PIN messages is accepted.
		string[] Templates =
		[
			this.Text["UnlockWrongPinTriesUntil"],
			this.Text["UnlockWrongPinLastTryUntil"],
			this.Text["UnlockWrongPinTriesForGood"],
			this.Text["UnlockWrongPinLastTryForGood"]
		];
		this.Ui.LabelMatches(AutomationIds.LabelSecurityPasswordError, Value => Templates.Any(Template => MatchesTemplate(Template, Value)),
			"a wrong PIN message with the tries left", Popup);
		this.AssertPin();
		Assert.IsTrue(this.Ui.FindAll(AutomationIds.ScreenIdentityShowid, Visible: false).Count == 0,
			"Identity must not open after a rejected password.");
	}

	/// <summary>Checks a message made from a text whose {0} and {1} hold a count or a time.</summary>
	private static bool MatchesTemplate(string Template, string Value)
	{
		string Pattern = Regex.Escape(Template).Replace(@"\{0}", ".+").Replace(@"\{1}", ".+");
		return Regex.IsMatch(Value, @"\A" + Pattern + @"\z");
	}

	internal void OpenSettings()
	{
		this.Home();
		this.Ui.RevealWhenShown(AutomationIds.ButtonMainHomeSettings, AutomationIds.ControlMainHomeScroll, Down: false);
		this.Ui.Click(AutomationIds.ButtonMainHomeSettings, AutomationIds.ScreenMainHome);
		this.Ui.Find(AutomationIds.ScreenMainSettings);
		this.Ui.Find(AutomationIds.LabelMainSettingsTitle, AutomationIds.ScreenMainSettings);
	}

	internal void SettingsAction(string Id)
	{
		this.Ui.Reveal(Id, AutomationIds.ScreenMainSettings);
		this.Ui.Click(Id, AutomationIds.ScreenMainSettings);
	}

	internal void RevokeIdentity()
	{
		this.SettingsAction(AutomationIds.ButtonMainSettingsRevokeidentity);
		// Start over asks on its own sheet; the PIN follows.
		this.Ui.Find(AutomationIds.PopupIdentityStartover);
		this.Ui.Click(AutomationIds.ButtonIdentityStartoverConfirm, AutomationIds.PopupIdentityStartover);
		this.Ui.Hidden(AutomationIds.PopupIdentityStartover);
	}
}
