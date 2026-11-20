using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks what the access request page offers, and what an answer sends.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingAccessRulesTests
{
	/// <summary>Offers the kinds of values asked for, each on its own, with the ones people ask for most first.</summary>
	[TestMethod]
	public void Test_01_TypesToOffer_AskedInPageOrder()
	{
		IReadOnlyList<ThingReadingTypes> Offered = ThingAccessRules.TypesToOffer(ThingReadingTypes.History | ThingReadingTypes.Now | ThingReadingTypes.Peaks);

		CollectionAssert.AreEqual(new[] { ThingReadingTypes.Now, ThingReadingTypes.History, ThingReadingTypes.Peaks }, Offered.ToArray());
	}

	/// <summary>Offers every kind of value when the request names none.</summary>
	[TestMethod]
	public void Test_02_TypesToOffer_NoneMeansAll()
	{
		CollectionAssert.AreEqual(new[]
		{
			ThingReadingTypes.Now, ThingReadingTypes.Status, ThingReadingTypes.History, ThingReadingTypes.Identity,
			ThingReadingTypes.Calculated, ThingReadingTypes.Peaks
		}, ThingAccessRules.TypesToOffer(ThingReadingTypes.None).ToArray());
	}

	/// <summary>Combines the kinds chosen into the mask the server takes.</summary>
	[TestMethod]
	public void Test_03_Combine_Mask()
	{
		Assert.AreEqual(ThingReadingTypes.Now | ThingReadingTypes.Status,
			ThingAccessRules.Combine([ThingReadingTypes.Now, ThingReadingTypes.Status, ThingReadingTypes.Now]));
		Assert.AreEqual(ThingReadingTypes.None, ThingAccessRules.Combine([]));
		Assert.AreEqual(5, (int)(ThingReadingTypes.Now | ThingReadingTypes.Status), "The mask matches the sensor data field types.");
	}

	/// <summary>Offers the names asked for and those the thing has, once each, sorted.</summary>
	[TestMethod]
	public void Test_04_NamesToOffer_UnionSorted()
	{
		IReadOnlyList<string> Offered = ThingAccessRules.NamesToOffer(["Humidity", "Battery"], ["Temperature", "Humidity", " "]);

		CollectionAssert.AreEqual(new[] { "Battery", "Humidity", "Temperature" }, Offered.ToArray());
		Assert.AreEqual(0, ThingAccessRules.NamesToOffer(null, null).Count);
	}

	/// <summary>Chooses the names asked for at first, and every name when all are asked for.</summary>
	[TestMethod]
	public void Test_05_IsChosenAtFirst_AsAsked()
	{
		Assert.IsTrue(ThingAccessRules.IsChosenAtFirst("Battery", null));
		Assert.IsTrue(ThingAccessRules.IsChosenAtFirst("Battery", ["Battery"]));
		Assert.IsFalse(ThingAccessRules.IsChosenAtFirst("Temperature", ["Battery"]));
	}

	/// <summary>Sends no names, which allows all, only when the request asked for all and every name offered is chosen.</summary>
	[TestMethod]
	public void Test_06_NamesToSend_AllOnlyWhenAllAsked()
	{
		string[] Offered = ["Battery", "Humidity", "Temperature"];

		Assert.IsNull(ThingAccessRules.NamesToSend(null, Offered, ["Temperature", "Battery", "Humidity"]));
		Assert.IsNull(ThingAccessRules.NamesToSend(null, [], []), "Asked for all, and no names known.");
		CollectionAssert.AreEqual(new[] { "Battery", "Temperature" }, ThingAccessRules.NamesToSend(null, Offered, ["Temperature", "Battery"]));
		CollectionAssert.AreEqual(Array.Empty<string>(), ThingAccessRules.NamesToSend(null, Offered, []));
	}

	/// <summary>Sends the chosen names for a request that asked for some, also when every one of them is chosen, so it is never answered as one for all.</summary>
	[TestMethod]
	public void Test_06a_NamesToSend_SomeAsked_NeverAll()
	{
		string[] Asked = ["Battery", "Humidity"];

		CollectionAssert.AreEqual(new[] { "Battery", "Humidity" }, ThingAccessRules.NamesToSend(Asked, Asked, ["Humidity", "Battery"]));
		CollectionAssert.AreEqual(new[] { "Humidity" }, ThingAccessRules.NamesToSend(Asked, Asked, ["Humidity"]));
		CollectionAssert.AreEqual(new[] { "Battery", "Humidity", "Temperature" },
			ThingAccessRules.NamesToSend(Asked, ["Battery", "Humidity", "Temperature"], ["Temperature", "Humidity", "Battery"]),
			"Every name the thing has, chosen by name, is still sent by name.");
	}

	/// <summary>Lets the user allow only when something is allowed.</summary>
	[TestMethod]
	public void Test_07_CanAllow_SomethingAllowed()
	{
		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Connect, ThingReadingTypes.None, false, false, 0, 0));

		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.Now, false, false, 0, 0), "All asked, no names known.");
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.None, false, false, 0, 0), "No kind of value.");
		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.Now, false, false, 3, 1));
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.Now, false, false, 3, 0), "No value by name.");

		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, false, 0, 0));
		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, false, 2, 1));
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, false, 2, 0), "No setting.");
	}

	/// <summary>Never lets the user allow to read or control while the thing's names are asked for, since that would allow all of them.</summary>
	[TestMethod]
	public void Test_07a_CanAllow_NotWhileLoadingNames()
	{
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.Now, true, false, 0, 0));
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, true, true, 2, 2));
		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Connect, ThingReadingTypes.None, true, false, 0, 0), "A request to connect has no names.");
	}

	/// <summary>Needs a chosen name when the request asked for some, also when none could be shown, since an empty list of names allows all of them.</summary>
	[TestMethod]
	public void Test_07b_CanAllow_SomeAsked_NeedsAName()
	{
		string[] OnlyBlank = [" ", string.Empty];
		IReadOnlyList<string> Offered = ThingAccessRules.NamesToOffer(OnlyBlank, null);

		Assert.AreEqual(0, Offered.Count);
		Assert.AreEqual(0, ThingAccessRules.NamesToSend(OnlyBlank, Offered, [])!.Length, "Sending this would allow all.");
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Read, ThingReadingTypes.Now, false, true, Offered.Count, 0));
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, true, 0, 0));
		Assert.IsFalse(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, true, 2, 0));
		Assert.IsTrue(ThingAccessRules.CanAllow(ThingAccessKind.Control, ThingReadingTypes.None, false, true, 2, 1));
	}

	/// <summary>Offers the one who asks, anyone at their domain, and, to connect, anyone; without a domain, the domain is left out.</summary>
	[TestMethod]
	public void Test_08_ScopesFor_DomainWhenKnown()
	{
		CollectionAssert.AreEqual(new[] { ThingAccessScope.Caller, ThingAccessScope.Domain, ThingAccessScope.Anyone },
			ThingAccessRules.ScopesFor(ThingAccessKind.Connect, "anna@example.com/phone").ToArray());
		CollectionAssert.AreEqual(new[] { ThingAccessScope.Caller, ThingAccessScope.Anyone },
			ThingAccessRules.ScopesFor(ThingAccessKind.Connect, "service.example.com").ToArray());
		CollectionAssert.AreEqual(new[] { ThingAccessScope.Caller, ThingAccessScope.Domain },
			ThingAccessRules.ScopesFor(ThingAccessKind.Read, "anna@example.com").ToArray());
		CollectionAssert.AreEqual(new[] { ThingAccessScope.Caller },
			ThingAccessRules.ScopesFor(ThingAccessKind.Control, "service.example.com").ToArray());
	}

	/// <summary>Never offers anyone for a request to read or control, since the server then allows everyone everything, whatever the answer.</summary>
	[TestMethod]
	public void Test_08a_ScopesFor_NoAnyoneForReadOrControl()
	{
		foreach (ThingAccessKind Kind in new[] { ThingAccessKind.Read, ThingAccessKind.Control })
		{
			foreach (string Remote in new[] { "anna@example.com", "anna@example.com/phone", "service.example.com" })
				Assert.IsFalse(ThingAccessRules.ScopesFor(Kind, Remote).Contains(ThingAccessScope.Anyone), $"{Kind} {Remote}");
		}
	}

	/// <summary>Takes a server error to mean the request no longer waits only when the key is unknown or the user no longer owns the thing; a bad request, such as parameters that do not match, means the answer was wrong and the request still waits.</summary>
	[TestMethod]
	public void Test_08b_IsNoLongerWaiting_ByCondition()
	{
		Assert.IsTrue(ThingAccessRules.IsNoLongerWaiting("item-not-found"));
		Assert.IsTrue(ThingAccessRules.IsNoLongerWaiting("forbidden"));
		Assert.IsFalse(ThingAccessRules.IsNoLongerWaiting("bad-request"));
		Assert.IsFalse(ThingAccessRules.IsNoLongerWaiting("service-unavailable"));
		Assert.IsFalse(ThingAccessRules.IsNoLongerWaiting(null));
	}

	/// <summary>Lets an answer apply to anyone only for a request to connect, while the switch for read and control is off.</summary>
	[TestMethod]
	public void Test_08c_AllowsScope_AnyoneOnlyToConnect()
	{
		foreach (ThingAccessKind Kind in Enum.GetValues<ThingAccessKind>())
		{
			Assert.IsTrue(ThingAccessRules.AllowsScope(Kind, ThingAccessScope.Caller), Kind.ToString());
			Assert.IsTrue(ThingAccessRules.AllowsScope(Kind, ThingAccessScope.Domain), Kind.ToString());
		}

		Assert.IsTrue(ThingAccessRules.AllowsScope(ThingAccessKind.Connect, ThingAccessScope.Anyone));
		Assert.IsFalse(ThingAccessRules.AllowsScope(ThingAccessKind.Read, ThingAccessScope.Anyone));
		Assert.IsFalse(ThingAccessRules.AllowsScope(ThingAccessKind.Control, ThingAccessScope.Anyone));
	}

	/// <summary>Lets an answer apply to a token only for a request to read or control, as the server takes tokens only there.</summary>
	[TestMethod]
	public void Test_08f_AllowsScope_TokensToReadOrControl()
	{
		foreach (ThingAccessScope Scope in new[] { ThingAccessScope.User, ThingAccessScope.Service, ThingAccessScope.Device })
		{
			Assert.IsTrue(ThingAccessRules.IsTokenScope(Scope), Scope.ToString());
			Assert.IsTrue(ThingAccessRules.AllowsScope(ThingAccessKind.Read, Scope), Scope.ToString());
			Assert.IsTrue(ThingAccessRules.AllowsScope(ThingAccessKind.Control, Scope), Scope.ToString());
			Assert.IsFalse(ThingAccessRules.AllowsScope(ThingAccessKind.Connect, Scope), Scope.ToString());
		}

		Assert.IsFalse(ThingAccessRules.IsTokenScope(ThingAccessScope.Caller));
		Assert.IsFalse(ThingAccessRules.IsTokenScope(ThingAccessScope.Domain));
		Assert.IsFalse(ThingAccessRules.IsTokenScope(ThingAccessScope.Anyone));
	}

	/// <summary>Trusts a push only from the account's own provisioning service, a service address without @ or /.</summary>
	[TestMethod]
	public void Test_08d_IsFromOwnService_OnlyTheAccounts()
	{
		Assert.IsTrue(ThingAccessRules.IsFromOwnService("provisioning.example.org", "provisioning.example.org"));
		Assert.IsTrue(ThingAccessRules.IsFromOwnService(" Provisioning.Example.org ", "provisioning.example.org"));
		Assert.IsFalse(ThingAccessRules.IsFromOwnService("provisioning.other.org", "provisioning.example.org"));
		Assert.IsFalse(ThingAccessRules.IsFromOwnService("mallory@example.org", "example.org"), "An account is not a service.");
		Assert.IsFalse(ThingAccessRules.IsFromOwnService("provisioning.example.org/x", "provisioning.example.org"));
		Assert.IsFalse(ThingAccessRules.IsFromOwnService(null, "provisioning.example.org"), "Pushes from before the sender was kept.");
		Assert.IsFalse(ThingAccessRules.IsFromOwnService("provisioning.example.org", null), "The service is not known.");
		Assert.IsFalse(ThingAccessRules.IsFromOwnService(" ", " "));
	}

	/// <summary>Clears what the server forgets: connect goes only with the whole thing; read and control go with every node on a whole reset, only with the thing itself on a whole release, and with the node otherwise; a push copy goes with any node, but not with a whole release.</summary>
	[TestMethod]
	public void Test_08e_IsCleared_AsTheServerForgets()
	{
		foreach (ThingAccessClearing Clearing in Enum.GetValues<ThingAccessClearing>())
		{
			Assert.IsTrue(ThingAccessRules.IsCleared(Clearing, true, ThingAccessKind.Connect, false, true, false), Clearing.ToString());
			Assert.IsFalse(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Connect, false, false, false), Clearing.ToString());
			Assert.IsFalse(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Connect, false, false, true), Clearing.ToString());
			Assert.IsTrue(ThingAccessRules.IsCleared(Clearing, true, ThingAccessKind.Read, false, true, false), Clearing.ToString());
			Assert.IsTrue(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Read, true, true, false), Clearing.ToString());
			Assert.IsFalse(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Read, true, false, false), Clearing.ToString());
			Assert.IsFalse(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Control, false, false, false), Clearing.ToString());
			Assert.IsTrue(ThingAccessRules.IsCleared(Clearing, false, ThingAccessKind.Control, false, false, true), Clearing.ToString());
		}

		Assert.IsTrue(ThingAccessRules.IsCleared(ThingAccessClearing.Reset, true, ThingAccessKind.Read, true, false, false));
		Assert.IsTrue(ThingAccessRules.IsCleared(ThingAccessClearing.Reset, true, ThingAccessKind.Control, false, false, true));
		Assert.IsFalse(ThingAccessRules.IsCleared(ThingAccessClearing.Release, true, ThingAccessKind.Read, true, false, false));
		Assert.IsFalse(ThingAccessRules.IsCleared(ThingAccessClearing.Release, true, ThingAccessKind.Control, false, false, true));
	}

	/// <summary>Says when a request was made: today, yesterday, this week, or earlier.</summary>
	[TestMethod]
	public void Test_09_AskedDayOf_ByDay()
	{
		DateTime Today = new(2026, 11, 19, 15, 0, 0);

		Assert.AreEqual(ThingAskedDay.Today, ThingAccessRules.AskedDayOf(new DateTime(2026, 11, 19, 8, 0, 0), Today));
		Assert.AreEqual(ThingAskedDay.Yesterday, ThingAccessRules.AskedDayOf(new DateTime(2026, 11, 18, 23, 0, 0), Today));
		Assert.AreEqual(ThingAskedDay.ThisWeek, ThingAccessRules.AskedDayOf(new DateTime(2026, 11, 13, 9, 0, 0), Today));
		Assert.AreEqual(ThingAskedDay.Earlier, ThingAccessRules.AskedDayOf(new DateTime(2026, 11, 12, 9, 0, 0), Today));
	}

	/// <summary>Offers a choice for each token a request to read or control carries, users first, then services, then devices, each token once; a request to connect offers none.</summary>
	[TestMethod]
	public void Test_10_TokenScopesFor_InOrderOnce()
	{
		ThingAccessRequest Read = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k1")
		{
			DeviceTokens = ["d1"],
			ServiceTokens = ["s1", "s2"],
			UserTokens = ["u1", " u1 ", " "]
		};
		ThingAccessRequest Connect = new(ThingAccessKind.Connect, "hub@example.org", "anna@example.com", "k2") { UserTokens = ["u1"] };

		CollectionAssert.AreEqual(new[]
		{
			new KeyValuePair<ThingAccessScope, string>(ThingAccessScope.User, "u1"),
			new KeyValuePair<ThingAccessScope, string>(ThingAccessScope.Service, "s1"),
			new KeyValuePair<ThingAccessScope, string>(ThingAccessScope.Service, "s2"),
			new KeyValuePair<ThingAccessScope, string>(ThingAccessScope.Device, "d1")
		}, ThingAccessRules.TokenScopesFor(Read).ToArray());
		Assert.AreEqual(0, ThingAccessRules.TokenScopesFor(Connect).Count);
		CollectionAssert.AreEqual(new[] { "s1", "s2" }, ThingAccessRules.TokensOf(Read, ThingAccessScope.Service));
		Assert.AreEqual(0, ThingAccessRules.TokensOf(Read, ThingAccessScope.Domain).Length);
	}

	/// <summary>Knows an answer covers a request: the same one who asked, their domain, anyone, or a token the request carries.</summary>
	[TestMethod]
	public void Test_11_Covers_ByScopeAndToken()
	{
		ThingAccessRequest Bob = new(ThingAccessKind.Read, "hub@example.org", "bob@example.com/phone", "k1") { UserTokens = ["u1"] };

		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.Caller, null, "bob@example.com", Bob));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.Caller, null, "anna@example.com", Bob));
		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.Domain, null, "anna@example.com", Bob));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.Domain, null, "anna@example.org", Bob));
		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.Anyone, null, "anna@example.org", Bob));
		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.User, "u1", "anna@example.org", Bob));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.User, "u2", "anna@example.org", Bob));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.Service, "u1", "anna@example.org", Bob), "The token is a user token.");
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.User, null, "anna@example.org", Bob));
	}

	/// <summary>Lets the message copy decide if a request waits once it has come; before, the push copy does.</summary>
	[TestMethod]
	public void Test_12_IsWaiting_MessageCopyDecides()
	{
		Assert.IsTrue(ThingAccessRules.IsWaiting(true, true, false));
		Assert.IsFalse(ThingAccessRules.IsWaiting(true, false, true), "Answered, though a push copy still waits.");
		Assert.IsTrue(ThingAccessRules.IsWaiting(false, false, true));
		Assert.IsFalse(ThingAccessRules.IsWaiting(false, false, false), "No record waits.");
	}

	/// <summary>Counts a push copy as lost only a while after the app saw it and a while after it connected, and never while it is not connected.</summary>
	[TestMethod]
	public void Test_13_LostAt_AfterSeenAndConnected()
	{
		DateTime Seen = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
		TimeSpan Wait = TimeSpan.FromMinutes(2);

		Assert.IsNull(ThingAccessRules.LostAt(Seen, null, Wait));
		Assert.AreEqual(Seen + Wait, ThingAccessRules.LostAt(Seen, Seen.AddMinutes(-30), Wait), "Connected before the push came.");
		Assert.AreEqual(Seen.AddMinutes(5) + Wait, ThingAccessRules.LostAt(Seen, Seen.AddMinutes(5), Wait), "Connected after.");
	}

	/// <summary>Keeps a push copy whose message copy has come for a while, so a tap on its system notification still finds it.</summary>
	[TestMethod]
	public void Test_14_MayDeletePushCopy_AfterGrace()
	{
		DateTime Stored = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
		TimeSpan Grace = TimeSpan.FromMinutes(10);

		Assert.IsFalse(ThingAccessRules.MayDeletePushCopy(Stored, Stored.AddSeconds(1), Grace), "Just stored again by a tap.");
		Assert.IsFalse(ThingAccessRules.MayDeletePushCopy(Stored, Stored.AddMinutes(9), Grace));
		Assert.IsTrue(ThingAccessRules.MayDeletePushCopy(Stored, Stored.AddMinutes(10), Grace));
	}

	/// <summary>Never lets the user allow for a token or, for reading and controlling, for anyone, while their switches are off; saying no to a token stays possible.</summary>
	[TestMethod]
	public void Test_15_CanAllowFor_NotTokensNorAnyone()
	{
		foreach (ThingAccessKind Kind in new[] { ThingAccessKind.Read, ThingAccessKind.Control })
		{
			foreach (ThingAccessScope Scope in new[] { ThingAccessScope.User, ThingAccessScope.Service, ThingAccessScope.Device })
			{
				Assert.IsFalse(ThingAccessRules.CanAllowFor(Kind, Scope), $"{Kind} {Scope}");
				Assert.IsTrue(ThingAccessRules.AllowsScope(Kind, Scope), $"{Kind} {Scope}: a no stays possible.");
			}

			Assert.IsFalse(ThingAccessRules.CanAllowFor(Kind, ThingAccessScope.Anyone), Kind.ToString());
			Assert.IsTrue(ThingAccessRules.CanAllowFor(Kind, ThingAccessScope.Caller), Kind.ToString());
			Assert.IsTrue(ThingAccessRules.CanAllowFor(Kind, ThingAccessScope.Domain), Kind.ToString());
		}

		Assert.IsTrue(ThingAccessRules.CanAllowFor(ThingAccessKind.Connect, ThingAccessScope.Anyone));
		Assert.IsFalse(ThingAccessRules.CanAllowFor(ThingAccessKind.Connect, ThingAccessScope.User));
	}

	/// <summary>Lists tokens exactly as they came, never trimmed, leaves out those with white space in them, and lists at most a few of each kind, counting the rest.</summary>
	[TestMethod]
	public void Test_16_TokenScopesFor_CappedAndUntrimmed()
	{
		ThingAccessRequest Read = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k1")
		{
			UserTokens = ["a:1", "a:2", "a:3", "a:4", "a:5", "a:1", "bad token", "tab\u0009token", " lead"],
			DeviceTokens = ["d:1"]
		};

		IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Listed = ThingAccessRules.TokenScopesFor(Read, 3, out int Unlisted);

		CollectionAssert.AreEqual(new[] { "a:1", "a:2", "a:3", "d:1" }, Listed.Select(Choice => Choice.Value).ToArray());
		Assert.AreEqual(2, Unlisted, "a:4 and a:5; the repeat and the tokens with white space are not counted.");
		Assert.IsTrue(ThingAccessRules.IsUsableToken("provisioning.example.org:QUJD"));
		Assert.IsFalse(ThingAccessRules.IsUsableToken(" QUJD"));
		Assert.IsFalse(ThingAccessRules.IsUsableToken("QU JD"));
		Assert.IsFalse(ThingAccessRules.IsUsableToken(string.Empty));
		Assert.IsFalse(ThingAccessRules.IsUsableToken(null));
	}

	/// <summary>Shows, for reading and controlling, the oldest answer that covers the request, since the server applies the first rule that matches.</summary>
	[TestMethod]
	public void Test_17_IndexOfApplying_ReadOldestFirst()
	{
		ThingAccessScope[] Scopes = [ThingAccessScope.Caller, ThingAccessScope.Domain, ThingAccessScope.Caller];
		bool[] Covers = [true, true, false];

		Assert.AreEqual(1, ThingAccessRules.IndexOfApplying(ThingAccessKind.Read, Scopes, Covers), "The domain answer came first.");
		Assert.AreEqual(1, ThingAccessRules.IndexOfApplying(ThingAccessKind.Control, Scopes, Covers));
		Assert.AreEqual(-1, ThingAccessRules.IndexOfApplying(ThingAccessKind.Read, Scopes, [false, false, false]));
	}

	/// <summary>Shows, for connecting, the newest answer for the one who asks, else for their domain, else for anyone, as the server looks them up.</summary>
	[TestMethod]
	public void Test_18_IndexOfApplying_ConnectCallerThenDomain()
	{
		ThingAccessScope[] Scopes = [ThingAccessScope.Anyone, ThingAccessScope.Domain, ThingAccessScope.Caller, ThingAccessScope.Caller];

		Assert.AreEqual(2, ThingAccessRules.IndexOfApplying(ThingAccessKind.Connect, Scopes, [true, true, true, true]),
			"The newest answer for the one who asks wins over newer ones for the domain or anyone.");
		Assert.AreEqual(1, ThingAccessRules.IndexOfApplying(ThingAccessKind.Connect, Scopes, [true, true, false, false]));
		Assert.AreEqual(0, ThingAccessRules.IndexOfApplying(ThingAccessKind.Connect, Scopes, [true, false, false, false]));
	}

	/// <summary>After an answer the server did not confirm, lets only the same answer be sent again; a missing answer or recipient-unavailable is not confirmed.</summary>
	[TestMethod]
	public void Test_19_Unconfirmed_OnlyTheSameAnswer()
	{
		Assert.IsTrue(ThingAccessRules.CanSendAfterUnconfirmed(null, true));
		Assert.IsTrue(ThingAccessRules.CanSendAfterUnconfirmed(null, false));
		Assert.IsTrue(ThingAccessRules.CanSendAfterUnconfirmed(true, true));
		Assert.IsFalse(ThingAccessRules.CanSendAfterUnconfirmed(true, false));
		Assert.IsFalse(ThingAccessRules.CanSendAfterUnconfirmed(false, true));

		Assert.IsTrue(ThingAccessRules.IsUnconfirmed(null));
		Assert.IsTrue(ThingAccessRules.IsUnconfirmed("recipient-unavailable"));
		Assert.IsFalse(ThingAccessRules.IsUnconfirmed("bad-request"));
	}

	/// <summary>Lets an answer for a token cover only a request that shows the token, also from the same one who asked, so an old no to a token does not hide a later yes to that person.</summary>
	[TestMethod]
	public void Test_20_Covers_TokenAnswerNeedsTheToken()
	{
		ThingAccessRequest WithToken = new(ThingAccessKind.Read, "hub@example.org", "x@example.com", "k1") { UserTokens = ["prov.example.org:T"] };
		ThingAccessRequest WithoutToken = new(ThingAccessKind.Read, "hub@example.org", "x@example.com", "k1");

		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.User, "prov.example.org:T", "x@example.com", WithToken));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.User, "prov.example.org:T", "x@example.com", WithoutToken));
		Assert.IsFalse(ThingAccessRules.Covers(ThingAccessScope.Device, "prov.example.org:T", "x@example.com", WithToken),
			"The token was shown as a user token.");
		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.Caller, null, "x@example.com/phone", WithoutToken));
		Assert.IsTrue(ThingAccessRules.Covers(ThingAccessScope.Domain, null, "x@example.com", WithoutToken));
	}

	/// <summary>Shows the later yes, as the server applies it: X asked with token T and the owner said no to T; X asked again without T and the owner allowed X.</summary>
	[TestMethod]
	public void Test_21_ReadOnlyView_NoToTokenThenYesToCaller()
	{
		ThingAccessRequest Later = new(ThingAccessKind.Read, "hub@example.org", "x@example.com", "k1");

		// The answers, newest first: the yes to X, then the no to token T.
		ThingAccessScope[] Scopes = [ThingAccessScope.Caller, ThingAccessScope.User];
		bool[] Covers =
		[
			ThingAccessRules.Covers(ThingAccessScope.Caller, null, "x@example.com", Later),
			ThingAccessRules.Covers(ThingAccessScope.User, "prov.example.org:T", "x@example.com", Later)
		];

		Assert.AreEqual(0, ThingAccessRules.IndexOfApplying(ThingAccessKind.Read, Scopes, Covers), "The yes to X applies.");
	}

	/// <summary>Keeps every token in reach: those not listed at first are kept in order, not dropped.</summary>
	[TestMethod]
	public void Test_22_SplitTokenScopes_KeepsTheRest()
	{
		ThingAccessRequest Read = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k1")
		{
			UserTokens = ["a:1", "a:2", "a:3", "a:4", "a:5"],
			ServiceTokens = ["s:1"]
		};

		IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Listed = ThingAccessRules.SplitTokenScopes(Read, 3,
			out IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Rest);

		CollectionAssert.AreEqual(new[] { "a:1", "a:2", "a:3", "s:1" }, Listed.Select(Choice => Choice.Value).ToArray());
		CollectionAssert.AreEqual(new[] { "a:4", "a:5" }, Rest.Select(Choice => Choice.Value).ToArray());
		Assert.IsTrue(Rest.All(Choice => Choice.Key == ThingAccessScope.User));
	}
}
