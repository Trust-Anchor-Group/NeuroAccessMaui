using System.Globalization;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UnitTests.Popups
{
	/// <summary>Checks searches in the country calling code sheet.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class PhoneCountrySearchTests
	{
		/// <summary>Searches by any part of the name, ignoring case and accents.</summary>
		[TestMethod]
		public void Test_01_Name_SearchesWithinAccentedNames()
		{
			Assert.IsTrue(PhoneCountrySearch.Matches("Curaçao", "CW", "CUW", "599", "RACAO", CultureInfo.InvariantCulture));
			Assert.IsFalse(PhoneCountrySearch.Matches("Sweden", "SE", "SWE", "46", "Norway", CultureInfo.InvariantCulture));
		}

		/// <summary>Finds countries by either ISO code even when it is absent from the name.</summary>
		[TestMethod]
		public void Test_02_IsoCodes_MatchWholeCodeIgnoringCase()
		{
			Assert.IsTrue(PhoneCountrySearch.Matches("Germany", "DE", "DEU", "49", "de", CultureInfo.InvariantCulture));
			Assert.IsTrue(PhoneCountrySearch.Matches("United States of America", "US", "USA", "1", "usa", CultureInfo.InvariantCulture));
			Assert.IsFalse(PhoneCountrySearch.Matches("Germany", "DE", "DEU", "49", "eu", CultureInfo.InvariantCulture));
		}

		/// <summary>A plus sign searches from the start of the code, while plain digits can match within it.</summary>
		[TestMethod]
		public void Test_03_CallingCode_RecognizesInternationalPrefix()
		{
			Assert.IsTrue(PhoneCountrySearch.Matches("Sweden", "SE", "SWE", "46", "+46", CultureInfo.InvariantCulture));
			Assert.IsTrue(PhoneCountrySearch.Matches("Sweden", "SE", "SWE", "46", "+ 4", CultureInfo.InvariantCulture));
			Assert.IsTrue(PhoneCountrySearch.Matches("Finland", "FI", "FIN", "358", "58", CultureInfo.InvariantCulture));
			Assert.IsFalse(PhoneCountrySearch.Matches("Finland", "FI", "FIN", "358", "+58", CultureInfo.InvariantCulture));
		}

		/// <summary>All countries sharing a calling code remain available.</summary>
		[TestMethod]
		public void Test_04_SharedCode_MatchesEachCountry()
		{
			Assert.IsTrue(PhoneCountrySearch.Matches("Canada", "CA", "CAN", "1", "+1", CultureInfo.InvariantCulture));
			Assert.IsTrue(PhoneCountrySearch.Matches("American Samoa", "AS", "ASM", "1", "+1", CultureInfo.InvariantCulture));
		}
	}
}
