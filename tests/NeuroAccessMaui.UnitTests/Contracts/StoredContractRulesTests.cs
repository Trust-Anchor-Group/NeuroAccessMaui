using NeuroAccessMaui.Services.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts
{
	/// <summary>Checks signature ownership before removing an older saved contract.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class StoredContractRulesTests
	{
		/// <summary>A signature made before ID renewal still belongs to the same account.</summary>
		[TestMethod]
		public void Test_01_RenewedIdentity_MatchesAccount()
		{
			Assert.IsTrue(StoredContractRules.SignedByUser(
				[("other", "other@example.org"), ("old", "ME@example.org")], "new", "me@example.org"));
		}

		/// <summary>The legal ID is enough to confirm a signature while the account is offline.</summary>
		[TestMethod]
		public void Test_02_Offline_MatchesLegalId()
		{
			Assert.IsTrue(StoredContractRules.SignedByUser([("ME", "me@example.org")], "me", null));
		}

		/// <summary>An unreadable copy cannot be discarded.</summary>
		[TestMethod]
		public void Test_03_UnreadableCopy_Unknown()
		{
			Assert.IsNull(StoredContractRules.SignedByUser(null, "me", "me@example.org"));
		}

		/// <summary>Missing account information cannot rule out a signature made with an older ID.</summary>
		[TestMethod]
		public void Test_04_MissingAccount_Unknown()
		{
			Assert.IsNull(StoredContractRules.SignedByUser([("old", "me@example.org")], "new", string.Empty));
			Assert.IsNull(StoredContractRules.SignedByUser([("old", "")], "new", "me@example.org"));
		}

		/// <summary>Copies with no signatures or only other people's signatures can be removed.</summary>
		[TestMethod]
		public void Test_05_UnsignedOrOtherSigners_NoMatch()
		{
			Assert.IsFalse(StoredContractRules.SignedByUser([], "me", "me@example.org"));
			Assert.IsFalse(StoredContractRules.SignedByUser([("other", "other@example.org")], "me", "me@example.org"));
		}
	}
}
