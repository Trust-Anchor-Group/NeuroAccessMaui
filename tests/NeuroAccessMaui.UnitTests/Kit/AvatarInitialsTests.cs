using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks the initials avatars show for names.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AvatarInitialsTests
{
	/// <summary>Uses the first two words and keeps Unicode text elements intact.</summary>
	/// <param name="Name">The name, such as "Elin Berg".</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("Elin Berg", "EB")]
	[DataRow("lucas pereira andersson", "LP")]
	[DataRow("Maria", "M")]
	[DataRow(null, "")]
	[DataRow("   ", "")]
	[DataRow("- ( )", "")]
	[DataRow("  Anna\t(work) ", "AW")]
	[DataRow("Johan \"2nd\"", "J2")]
	[DataRow("åsa öberg", "ÅÖ")]
	[DataRow("émile Lund", "ÉL")]
	[DataRow("\U0001D49Cda Berg", "\U0001D49CB")]
	public void Test_01_From(string? Name, string Expected)
	{
		Assert.AreEqual(Expected, AvatarInitials.From(Name));
	}
}
