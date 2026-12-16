using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks how the app words a request for someone's ID, and what the send page does when it needs a payment's
/// recipient's ID to encrypt the message.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdRequestRulesTests
{
	/// <summary>Chooses request text for one or many identities and for payments.</summary>
	/// <param name="ForPayment">If the ID is needed to encrypt a payment's message. The words then always say so, with a name or without.</param>
	/// <param name="Count">How many people are asked at once.</param>
	/// <param name="HasName">If the app has a name for the one asked.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(false, 1, true, IdRequestWording.Named)]
	[DataRow(false, 1, false, IdRequestWording.Unnamed)]
	[DataRow(false, 3, false, IdRequestWording.Many)]
	[DataRow(false, 2, true, IdRequestWording.Many)]
	[DataRow(true, 1, true, IdRequestWording.Payment)]
	[DataRow(true, 1, false, IdRequestWording.Payment)]
	public void Test_01_WordingFor(bool ForPayment, int Count, bool HasName, IdRequestWording Expected)
	{
		Assert.AreEqual(Expected, IdRequestRules.WordingFor(ForPayment, Count, HasName));
	}

	/// <summary>Requires a readable recipient identity before sending an encrypted message.</summary>
	/// <param name="EncryptsMessage">If the user chose to encrypt the message.</param>
	/// <param name="RecipientIsId">If the payment goes to an ID, whose key encrypts the message.</param>
	/// <param name="RecipientIdReadable">If the app has the recipient's ID, read now or shown by the recipient.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(true, true, false, PaymentIdStep.AskForRecipientId)]
	[DataRow(false, true, false, PaymentIdStep.Pay)]
	[DataRow(false, true, true, PaymentIdStep.Pay)]
	[DataRow(false, false, false, PaymentIdStep.Pay)]
	[DataRow(true, true, true, PaymentIdStep.Pay)]
	[DataRow(false, false, true, PaymentIdStep.Pay)]
	[DataRow(true, false, false, PaymentIdStep.CantEncrypt)]
	[DataRow(true, false, true, PaymentIdStep.CantEncrypt)]
	public void Test_05_PaymentStepFor(bool EncryptsMessage, bool RecipientIsId, bool RecipientIdReadable, PaymentIdStep Expected)
	{
		Assert.AreEqual(Expected, IdRequestRules.PaymentStepFor(EncryptsMessage, RecipientIsId, RecipientIdReadable));
	}

	/// <summary>Consent sends only an identity request and preserves the payment message.</summary>
	/// <param name="Consent">Whether the user confirmed the request.</param>
	[TestMethod]
	[DataRow(true)]
	[DataRow(false)]
	public void Test_07_AfterPaymentIdAsk(bool Consent)
	{
		PaymentIdOutcome Outcome = IdRequestRules.AfterPaymentIdAsk(Consent);

		Assert.AreEqual(Consent, Outcome.SendsIdRequest);
		Assert.IsFalse(Outcome.SendsPayment);
		Assert.IsTrue(Outcome.KeepsMessage);
	}

	private const string petitionId = "6f1d2c3b-aaaa-4bbb-8ccc-0123456789ab";
	private const string askedId = "2c6f4e0a-2222@legal.example.org";

	/// <summary>Takes a yes to the request the wallet sent, with the ID asked for, once that ID validates.</summary>
	[TestMethod]
	public void Test_09_AcceptsIdResponse_Matching_True()
	{
		Assert.IsTrue(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, askedId, askedId, true));
		Assert.IsTrue(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, askedId.ToUpperInvariant(), askedId, true));
	}

	/// <summary>Ignores an answer to another request, or to none the wallet sent.</summary>
	[TestMethod]
	public void Test_10_AcceptsIdResponse_WrongPetitionId_False()
	{
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, "another-request", petitionId, askedId, askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId.ToUpperInvariant(), petitionId, askedId, askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId, null, askedId, askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, null, petitionId, askedId, askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, string.Empty, string.Empty, askedId, askedId, true));
	}

	/// <summary>Ignores an answer to the right request that holds another ID than the one asked for.</summary>
	[TestMethod]
	public void Test_11_AcceptsIdResponse_WrongId_False()
	{
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, "9999@legal.example.org", askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, null, askedId, true));
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, askedId, null, true));
	}

	/// <summary>Ignores the right ID in answer to the right request when it doesn't validate.</summary>
	[TestMethod]
	public void Test_12_AcceptsIdResponse_InvalidSignature_False()
	{
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(true, petitionId, petitionId, askedId, askedId, false));
		Assert.IsFalse(IdRequestRules.AcceptsAnsweredId(true, askedId, askedId, false));
	}

	/// <summary>A no takes no ID, also when one comes with it.</summary>
	[TestMethod]
	public void Test_13_AcceptsIdResponse_No_False()
	{
		Assert.IsFalse(IdRequestRules.AcceptsIdResponse(false, petitionId, petitionId, askedId, askedId, true));
	}

	/// <summary>Knows the answer to its own request by the request's number alone.</summary>
	[TestMethod]
	public void Test_14_IsAnswerTo()
	{
		Assert.IsTrue(IdRequestRules.IsAnswerTo(petitionId, petitionId));
		Assert.IsFalse(IdRequestRules.IsAnswerTo(petitionId, "another-request"));
		Assert.IsFalse(IdRequestRules.IsAnswerTo(null, null));
	}
}
