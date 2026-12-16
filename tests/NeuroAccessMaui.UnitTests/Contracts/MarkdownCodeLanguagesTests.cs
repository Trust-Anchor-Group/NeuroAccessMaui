using NeuroAccessMaui.UI.Controls.Markdown;

namespace NeuroAccessMaui.UnitTests.Contracts
{
	/// <summary>Checks which code blocks in a text hold a layout, a picture a server normally draws before it sends the text,
	/// and that the app shows as a picture that can't be shown rather than as its XML.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class MarkdownCodeLanguagesTests
	{
		/// <summary>Recognizes layout blocks with optional titles, ignoring whitespace and case.</summary>
		/// <param name="Language">The code block's language, if any.</param>
		/// <param name="Expected">Expected result for this case.</param>
		[TestMethod]
		[DataRow("layout", true)]
		[DataRow("Layout", true)]
		[DataRow(" layout ", true)]
		[DataRow("layout:Vote board", true)]
		[DataRow("layout :Vote board", true)]
		[DataRow(null, false)]
		[DataRow("", false)]
		[DataRow("image/png:Title", false)]
		[DataRow("layouts", false)]
		public void Test_01_IsLayout(string? Language, bool Expected)
		{
			Assert.AreEqual(Expected, MarkdownCodeLanguages.IsLayout(Language));
		}

	}
}
