namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks, in the source of the ID request page, that the user's ID is sent only by answering the request with the PIN,
/// and that adding the one who asks as a contact sends nothing.</summary>
/// <remarks>The page needs MAUI, so its view model is read as text, copied next to the tests by the test project.</remarks>
[TestClass, TestCategory("Unit")]
public sealed class PetitionIdentityAnswerTests
{
	private const string sourceFile = "Notifications/Sources/PetitionIdentityViewModel.cs.txt";

	/// <summary>Adding a contact neither answers the request nor sends a contact request, which would carry the user's ID.</summary>
	[TestMethod]
	public void Test_01_AddContact_SendsNothing()
	{
		string Body = MethodBody("private async Task AddContactAsync()");

		Assert.IsFalse(Body.Contains("RequestPresenceSubscription", StringComparison.Ordinal), "No contact request is sent.");
		Assert.IsFalse(Body.Contains("OwnIdentityXml", StringComparison.Ordinal), "The user's ID is not attached to anything.");
		Assert.IsFalse(Body.Contains("SendPetitionIdentityResponse", StringComparison.Ordinal), "The request is not answered.");
		Assert.IsFalse(Body.Contains("AuthenticateUserAsync", StringComparison.Ordinal), "Nothing to confirm, since nothing is sent.");
		Assert.IsFalse(Body.Contains("OwnIdActions", StringComparison.Ordinal), "Nothing goes through the way the app sends the user's ID.");
	}

	/// <summary>Sharing the ID goes through the one way the app shows or sends the user's ID, as an answer to a request, which
	/// asks for a fresh PIN or strong check before anything is sent. The purpose and the fresh check of that way are tested in
	/// Identity/IdShareRulesTests.</summary>
	[TestMethod]
	public void Test_02_Share_AsksFirst()
	{
		string Body = MethodBody("private async Task AcceptAsync()");

		int Ask = Body.IndexOf("OwnIdActions.ShareAsync(OwnIdShareAct.AnswerRequest", StringComparison.Ordinal);
		int Send = Body.IndexOf("SendAnswerAsync(true)", StringComparison.Ordinal);

		Assert.IsTrue(Ask >= 0, "Sharing goes through the one method, as an answer to a request.");
		Assert.IsTrue(Send > Ask, "The answer is sent only by that method, after its check.");
		Assert.AreEqual(Body.LastIndexOf("SendAnswerAsync(true)", StringComparison.Ordinal), Send, "The answer is sent in one place.");
	}

	private static string MethodBody(string Signature)
	{
		string Source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, sourceFile));
		int Start = Source.IndexOf(Signature, StringComparison.Ordinal);
		Assert.IsTrue(Start >= 0, Signature);

		int Open = Source.IndexOf('{', Start);
		int Depth = 0;

		for (int i = Open; i < Source.Length; i++)
		{
			if (Source[i] == '{')
				Depth++;
			else if (Source[i] == '}' && --Depth == 0)
				return Source[Open..(i + 1)];
		}

		Assert.Fail("The method has no end: " + Signature);
		return string.Empty;
	}
}
