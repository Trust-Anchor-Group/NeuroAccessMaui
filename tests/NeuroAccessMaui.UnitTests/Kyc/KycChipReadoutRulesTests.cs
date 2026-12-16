using System.Collections.Generic;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks which identity a chip readout may be sent with, when it is outdated, what a sent application that ends
/// does to it, and what sending does with a reservation the server may already hold.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycChipReadoutRulesTests
{
	private const string firstPreview = "5c2e10aa-7b3f-4f0e-9a51-2d8c1e0f4b21@legal.example.org";
	private const string secondPreview = "91d4f3b2-0c6a-48e7-b1d9-6f2a7c3e8d10@legal.example.org";

	/// <summary>A readout saved before the app kept its seed counts as outdated, with a reservation or without one.</summary>
	[TestMethod]
	public void Test_01_IsReadoutOutdated_WithoutSeed()
	{
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, null, firstPreview));
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, " ", firstPreview));
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, null, null));
		Assert.IsFalse(KycChipReadoutRules.IsReadoutCurrent(true, null, firstPreview));
	}

	/// <summary>A readout read for another preview than the one reserved now counts as outdated.</summary>
	[TestMethod]
	public void Test_02_IsReadoutOutdated_OtherReservation()
	{
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, firstPreview, secondPreview));
		Assert.IsFalse(KycChipReadoutRules.IsReadoutCurrent(true, firstPreview, secondPreview));
	}

	/// <summary>A readout held while no reservation is held counts as outdated, such as after the application was sent.</summary>
	[TestMethod]
	public void Test_03_IsReadoutOutdated_NoReservation()
	{
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, firstPreview, null));
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, firstPreview, string.Empty));
	}

	/// <summary>A readout read for the reservation held is current, whatever the case and surrounding spaces of the ids.</summary>
	[TestMethod]
	public void Test_04_IsReadoutCurrent_SameReservation()
	{
		Assert.IsTrue(KycChipReadoutRules.IsReadoutCurrent(true, firstPreview, " " + firstPreview.ToUpperInvariant() + " "));
		Assert.IsFalse(KycChipReadoutRules.IsReadoutOutdated(true, firstPreview, firstPreview));
	}

	/// <summary>Without a readout, nothing is outdated or current.</summary>
	[TestMethod]
	public void Test_05_NoReadout_NeitherOutdatedNorCurrent()
	{
		Assert.IsFalse(KycChipReadoutRules.IsReadoutOutdated(false, firstPreview, secondPreview));
		Assert.IsFalse(KycChipReadoutRules.IsReadoutCurrent(false, firstPreview, firstPreview));
	}

	/// <summary>Requires a fresh chip read when the saved reservation no longer matches.</summary>
	/// <param name="HasReadout">If the application holds a chip readout.</param>
	/// <param name="SeedId">The identifier of the reserved preview the readout was read for, or null when it is not known.</param>
	/// <param name="ReservedPreviewIdentityId">The identifier of the reserved preview held now, or null when none is.</param>
	/// <param name="CompletesReservation">Whether sending completes the existing reservation.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(true, firstPreview, firstPreview, true, KycReadoutOnSend.Attach)]
	[DataRow(true, firstPreview, secondPreview, true, KycReadoutOnSend.ReadChipAgain)]
	[DataRow(true, null, firstPreview, true, KycReadoutOnSend.ReadChipAgain)]
	[DataRow(true, firstPreview, null, false, KycReadoutOnSend.ReadChipAgain)]
	[DataRow(true, firstPreview, firstPreview, false, KycReadoutOnSend.ReadChipAgain)]
	[DataRow(true, firstPreview, null, true, KycReadoutOnSend.ReadChipAgain)]
	[DataRow(false, firstPreview, firstPreview, true, KycReadoutOnSend.SendWithout)]
	public void Test_06_OnSend(bool HasReadout, string? SeedId, string? ReservedPreviewIdentityId,
		bool CompletesReservation, KycReadoutOnSend Expected)
	{
		Assert.AreEqual(Expected, KycChipReadoutRules.OnSend(HasReadout, SeedId, ReservedPreviewIdentityId, CompletesReservation));
	}

	/// <summary>Sending again after Needs changes reads the chip again, for a new reservation, and only that read is sent.</summary>
	[TestMethod]
	public void Test_09_ResendAfterNeedsChanges_ReadsChipForNewReservation()
	{
		// The first application was sent with the chip read for its reservation, which sending let go, and was rejected.
		Assert.IsTrue(KycChipReadoutRules.DropsChipCheck(KycServerState.Ended));

		// Should the readout still be there, it is outdated, and sending never attaches it to the new identity.
		Assert.IsTrue(KycChipReadoutRules.IsReadoutOutdated(true, firstPreview, null));
		Assert.AreEqual(KycReadoutOnSend.ReadChipAgain, KycChipReadoutRules.OnSend(true, firstPreview, null, false));

		// Without a current readout, the kept scan makes the chip read due. Under Needs changes the summary comes first, and
		// sending opens the chip read.
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, false, true, false, false));

		// The chip read reserves a new preview, and its readout goes with that reservation only.
		Assert.IsTrue(KycChipReadoutRules.IsReadoutCurrent(true, secondPreview, secondPreview));
		Assert.AreEqual(KycReadoutOnSend.Attach, KycChipReadoutRules.OnSend(true, secondPreview, secondPreview, true));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(true, false, true, true, false));

		// The first readout never goes with the second reservation.
		Assert.AreEqual(KycReadoutOnSend.ReadChipAgain, KycChipReadoutRules.OnSend(true, firstPreview, secondPreview, true));
	}

	/// <summary>A required chip is read again after Needs changes too, even when the user had no scan left.</summary>
	[TestMethod]
	public void Test_10_ResendAfterNeedsChanges_RequiredChip()
	{
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, true, false, false, false));
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, true, true, false, false));
	}

	/// <summary>A sent application keeps its readout while it waits and until its final ID is made; ended ones let it go.</summary>
	[TestMethod]
	public void Test_11_BelongsToSentApplication_WhileWaitingOrFinishing()
	{
		Assert.IsTrue(KycChipReadoutRules.BelongsToSentApplication(KycServerState.Created, false));
		Assert.IsTrue(KycChipReadoutRules.BelongsToSentApplication(KycServerState.Approved, false));
		Assert.IsFalse(KycChipReadoutRules.BelongsToSentApplication(KycServerState.Approved, true));
		Assert.IsFalse(KycChipReadoutRules.BelongsToSentApplication(KycServerState.Ended, false));
		Assert.IsFalse(KycChipReadoutRules.BelongsToSentApplication(null, false));
	}

	/// <summary>The chip check is let go when a sent application ends or is gone, and stays while it waits or is approved.</summary>
	[TestMethod]
	public void Test_12_DropsChipCheck_OnlyWhenEnded()
	{
		Assert.IsTrue(KycChipReadoutRules.DropsChipCheck(KycServerState.Ended));
		Assert.IsTrue(KycChipReadoutRules.DropsChipCheck(KycServerState.NotFound));
		Assert.IsFalse(KycChipReadoutRules.DropsChipCheck(KycServerState.Created));
		Assert.IsFalse(KycChipReadoutRules.DropsChipCheck(KycServerState.Approved));
		Assert.IsFalse(KycChipReadoutRules.DropsChipCheck(KycServerState.Unreachable));
	}

	/// <summary>Chooses how to recover a reservation from its server state and attachments.</summary>
	/// <param name="State">What the server holds for the reservation.</param>
	/// <param name="HasAttachments">If the server's copy of the reservation holds files.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(KycServerState.Created, false, KycReservationRecovery.Send)]
	[DataRow(KycServerState.Created, true, KycReservationRecovery.FinishSending)]
	[DataRow(KycServerState.NotFound, false, KycReservationRecovery.StartOver)]
	[DataRow(KycServerState.Unreachable, false, KycReservationRecovery.TryLater)]
	public void Test_13_Recover(KycServerState State, bool HasAttachments, KycReservationRecovery Expected)
	{
		Assert.AreEqual(Expected, KycChipReadoutRules.Recover(State, HasAttachments));
	}

	/// <summary>An approved reservation is recorded as sent and never sent again, with files or without.</summary>
	[TestMethod]
	public void Test_14_Recover_ApprovedIsRecorded()
	{
		Assert.AreEqual(KycReservationRecovery.RecordAsSent, KycChipReadoutRules.Recover(KycServerState.Approved, true));
		Assert.AreEqual(KycReservationRecovery.RecordAsSent, KycChipReadoutRules.Recover(KycServerState.Approved, false));
		Assert.IsFalse(KycChipReadoutRules.DropsChipCheck(KycServerState.Approved));
	}

	/// <summary>A rejected or otherwise ended reservation is recorded as sent, never sent again, and lets its readout go.</summary>
	[TestMethod]
	public void Test_15_Recover_EndedIsRecorded()
	{
		Assert.AreEqual(KycReservationRecovery.RecordAsSent, KycChipReadoutRules.Recover(KycServerState.Ended, true));
		Assert.AreEqual(KycReservationRecovery.RecordAsSent, KycChipReadoutRules.Recover(KycServerState.Ended, false));
		Assert.IsTrue(KycChipReadoutRules.DropsChipCheck(KycServerState.Ended));
	}

	/// <summary>Only answers that say the reservation is gone, or not the user's, let it go; every other error keeps it.</summary>
	[TestMethod]
	public void Test_17a_StateOfError_OnlyGoneOrRefusedIsNotFound()
	{
		foreach (string Name in new[] { "item-not-found", "gone", "forbidden", "not-authorized", "not-allowed", " Item-Not-Found " })
			Assert.AreEqual(KycServerState.NotFound, KycChipReadoutRules.StateOfError(Name), Name);

		foreach (string? Name in new[] { "service-unavailable", "internal-server-error", "remote-server-timeout", "resource-constraint",
			"remote-server-not-found", "conflict", "bad-request", "undefined-condition", string.Empty, null })
		{
			Assert.AreEqual(KycServerState.Unreachable, KycChipReadoutRules.StateOfError(Name), Name ?? "null");
		}
	}

	/// <summary>Finishing a begun send uploads only the files the server lacks, and the chip readout always, since a failed
	/// chip read may have left a trace under its name.</summary>
	[TestMethod]
	public void Test_17b_FilesToUpload_MissingFilesAndTheReadout()
	{
		IReadOnlyList<string> ToUpload = KycChipReadoutRules.FilesToUpload(
			["ProfilePhoto.jpg", "Signature.png", "NFC.xml"],
			["profilephoto.jpg", "NFC.xml"],
			"NFC.xml");

		CollectionAssert.AreEqual(new[] { "Signature.png", "NFC.xml" }, new List<string>(ToUpload));
	}

	/// <summary>Without a readout among the files sent, only the missing files are uploaded, and nothing when all are there.</summary>
	[TestMethod]
	public void Test_17c_FilesToUpload_NoReadout()
	{
		CollectionAssert.AreEqual(new[] { "Signature.png" }, new List<string>(KycChipReadoutRules.FilesToUpload(
			["ProfilePhoto.jpg", "Signature.png"], ["ProfilePhoto.jpg", "NFC.xml"], null)));
		Assert.AreEqual(0, KycChipReadoutRules.FilesToUpload(["ProfilePhoto.jpg"], ["ProfilePhoto.jpg"], null).Count);
	}

	/// <summary>Only a reservation that waits and holds no files is sent from scratch, so files are never sent twice.</summary>
	[TestMethod]
	public void Test_18_Recover_OnlyBareCreatedIsSent()
	{
		foreach (KycServerState State in Enum.GetValues<KycServerState>())
		{
			Assert.AreNotEqual(KycReservationRecovery.Send, KycChipReadoutRules.Recover(State, true), State.ToString());
			if (State != KycServerState.Created)
				Assert.AreNotEqual(KycReservationRecovery.Send, KycChipReadoutRules.Recover(State, false), State.ToString());
		}
	}

	/// <summary>An approved application waits for its final ID, and is not sent again, until the final ID is there; nothing
	/// else waits for it.</summary>
	[TestMethod]
	public void Test_18a_IsAwaitingFinalIdentity_ApprovedUntilFinalIdArrives()
	{
		Assert.IsTrue(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Approved, false, false));
		Assert.IsTrue(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Created, false, true));
		Assert.IsFalse(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Approved, true, false));
		Assert.IsFalse(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Created, true, true));
		Assert.IsFalse(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Created, false, false));
		Assert.IsFalse(KycChipReadoutRules.IsAwaitingFinalIdentity(KycServerState.Ended, false, false));
		Assert.IsFalse(KycChipReadoutRules.IsAwaitingFinalIdentity(null, false, false));
	}

	/// <summary>Texts call the document a passport, an ID card, or a document when its kind is not known or nothing is scanned.</summary>
	[TestMethod]
	public void Test_19_DocumentOf_PassportIdCardOrDocument()
	{
		Assert.AreEqual(KycChipDocument.Passport, KycChipReadoutRules.DocumentOf("P<SWEBERG<<ELIN"));
		Assert.AreEqual(KycChipDocument.IdCard, KycChipReadoutRules.DocumentOf("I<SWE1234567"));
		Assert.AreEqual(KycChipDocument.IdCard, KycChipReadoutRules.DocumentOf("ID<SWE1234567"));
		Assert.AreEqual(KycChipDocument.IdCard, KycChipReadoutRules.DocumentOf(" a<SWE1234567"));
		Assert.AreEqual(KycChipDocument.Unknown, KycChipReadoutRules.DocumentOf("V<SWE1234567"));
		Assert.AreEqual(KycChipDocument.Unknown, KycChipReadoutRules.DocumentOf(null));
		Assert.AreEqual(KycChipDocument.Unknown, KycChipReadoutRules.DocumentOf(" "));
	}

	/// <summary>The texts and the summary's card read the kind of document the same way.</summary>
	[TestMethod]
	public void Test_20_DocumentOf_AgreesWithSummaryCard()
	{
		foreach (string? Mrz in new[] { "P<SWE", "PO<SWE", "I<SWE", "ID<SWE", "A<SWE", "C<SWE", "V<SWE", "X", " p<SWE", string.Empty, null })
		{
			KycChipDocument Expected = KycSummaryHeader.IsPassport(Mrz)
				? KycChipDocument.Passport
				: KycSummaryHeader.IsIdCard(Mrz) ? KycChipDocument.IdCard : KycChipDocument.Unknown;

			Assert.AreEqual(Expected, KycChipReadoutRules.DocumentOf(Mrz), Mrz ?? "null");
		}
	}
}
