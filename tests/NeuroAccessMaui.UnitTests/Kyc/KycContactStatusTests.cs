using System.Xml.Linq;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what the application status page shows for an application the server rejected because its phone number
/// and email address could not be confirmed, and that its texts exist in the languages kept by hand.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycContactStatusTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Shows the rejection for the phone number and email address on its own, whether the server's answer reached the
	/// application as rejected, as a rejected preview, or with the review alone.</summary>
	[TestMethod]
	public void Test_01_StatusPageStateOf_OnlyContactRejection_ContactNotConfirmed()
	{
		foreach (IdCardApplicationStatus Status in new[]
		{
			IdCardApplicationStatus.Rejected, IdCardApplicationStatus.PreviewRejected, IdCardApplicationStatus.PendingReview,
			IdCardApplicationStatus.PreviewPendingReview
		})
		{
			Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StateOf(Status, ContactRejection(), 0), Status.ToString());
			Assert.AreEqual(KycStatusState.ContactNotConfirmed, KycStatusRules.StatusPageStateOf(Status, ContactRejection(), 0), Status.ToString());
		}
	}

	/// <summary>Keeps asking for changes when the review names other details too, so the user fixes them in the form.</summary>
	[TestMethod]
	public void Test_02_StatusPageStateOf_OtherDetailsNamed_NeedsChanges()
	{
		ApplicationReview WithAddress = ContactRejection();
		WithAddress.InvalidClaims = ["PHONE", "EMAIL", "ADDR"];

		Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StatusPageStateOf(IdCardApplicationStatus.Rejected, WithAddress, 0));
	}

	/// <summary>Shows every other application as before.</summary>
	[TestMethod]
	public void Test_03_StatusPageStateOf_OtherApplications_AsBefore()
	{
		ApplicationReview OtherChanges = new()
		{
			InvalidClaims = ["ADDR"],
			InvalidClaimDetails = [new ApplicationReviewClaimDetail("ADDR", "Wrong", "en", "Mismatch", null)]
		};

		foreach (IdCardApplicationStatus Status in Enum.GetValues<IdCardApplicationStatus>())
		{
			foreach (ApplicationReview? Review in new[] { null, OtherChanges, new ApplicationReview { UnvalidatedClaims = ["ADDR"] } })
			{
				Assert.AreEqual(KycStatusRules.StateOf(Status, Review, 0), KycStatusRules.StatusPageStateOf(Status, Review, 0), Status.ToString());
				Assert.AreEqual(KycStatusRules.StateOf(Status, Review, 2), KycStatusRules.StatusPageStateOf(Status, Review, 2), Status.ToString());
			}
		}

		Assert.AreEqual(KycStatusState.Approved, KycStatusRules.StatusPageStateOf(IdCardApplicationStatus.Approved, ContactRejection(), 0),
			"An approved application is not turned down by an old review.");
	}

	/// <summary>Shows the state with a red Not approved chip and its own key, no step bar, no timeline and no offer of
	/// notifications, and offers to confirm the phone number and email address as the main button.</summary>
	[TestMethod]
	public void Test_04_ContactNotConfirmed_ChipKeyAndAction()
	{
		KycStatusState State = KycStatusState.ContactNotConfirmed;

		Assert.AreEqual("contactnotconfirmed", KycStatusRules.KeyOf(State));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(State));
		Assert.AreEqual(KycStatusAction.ConfirmContact, KycStatusRules.ActionOf(State));
		Assert.IsFalse(KycStatusRules.ShowsActionAsLink(State));
		Assert.IsFalse(KycStatusRules.ShowsStepBar(State));
		Assert.AreEqual(0, KycStatusRules.StepsOf(State).Count);
		Assert.AreEqual(0, KycStatusRules.TimelineOf(State).Count);
		Assert.IsFalse(KycStatusRules.ShowsNotificationsOffer(State, false, true));

		KycStatusSections Sections = KycStatusRules.SectionsOf(State, 0, 0, false, false, false);
		Assert.IsFalse(Sections.ShowsSentLink);
		Assert.IsFalse(Sections.ShowsWithdrawLink);
	}

	/// <summary>Has the texts of the state, the summary's card and the page that asks for the codes in every language kept by
	/// hand, with the place for the value where one goes, and without a middle dot, an em dash or a percent sign.</summary>
	[TestMethod]
	public void Test_05_ContactTexts_ExistInHandKeptLanguages()
	{
		string[] Keys =
		[
			"KycContactRejectedTitle", "KycContactRejectedBody", "KycContactRejectedBodyPassportChip", "KycContactRejectedBodyIdChip",
			"KycContactRejectedBodyDocumentChip", "KycConfirmAndReadChip", "KycConfirmAndSend", "KycContactCardTitle",
			"KycContactCardBodyNoDate", "KycConfirmPhoneTitle", "KycConfirmEmailTitle", "KycConfirmThenSend", "KycConfirmSendingCode"
		];
		string[] WithValue = ["KycContactCardBody", "KycConfirmCodeSent", "KycConfirmThenEmail"];

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (string Key in Keys.Concat(WithValue))
			{
				Assert.IsTrue(Values.TryGetValue(Key, out string? Value) && !string.IsNullOrWhiteSpace(Value), $"{Code}: missing {Key}.");
				Assert.IsFalse(Value.Contains('\u00B7') || Value.Contains('\u2014') || Value.Contains('%'), $"{Code}: {Key} has a sign it must not have.");
			}

			foreach (string Key in WithValue)
				Assert.IsTrue(Values[Key].Contains("{0}", StringComparison.Ordinal), $"{Code}: {Key} lacks {{0}}.");
		}
	}

	private static ApplicationReview ContactRejection()
	{
		return new ApplicationReview
		{
			InvalidClaims = ["PHONE", "EMAIL"],
			InvalidClaimDetails =
			[
				new ApplicationReviewClaimDetail("PHONE", "Could not be confirmed.", "en", "EMailOrPhoneInvalid", null),
				new ApplicationReviewClaimDetail("EMAIL", "Could not be confirmed.", "en", "EMailOrPhoneInvalid", null)
			]
		};
	}

	private static Dictionary<string, string> ReadResources(string Code)
	{
		string Name = Code == "en" ? "AppResources.resx" : $"AppResources.{Code}.resx";
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "LocalizationSources", Name));
		Dictionary<string, string> Values = new(StringComparer.Ordinal);

		foreach (XElement Entry in Document.Root!.Elements("data"))
		{
			string? Key = (string?)Entry.Attribute("name");
			string? Value = Entry.Element("value")?.Value;

			if (Key is not null && Value is not null)
				Values[Key] = Value;
		}

		return Values;
	}
}
