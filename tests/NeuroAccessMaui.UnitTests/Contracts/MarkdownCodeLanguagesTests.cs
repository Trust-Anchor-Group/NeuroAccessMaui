using NeuroAccessMaui.UI.Controls.Markdown;

namespace NeuroAccessMaui.UnitTests.Contracts
{
	/// <summary>Checks which code blocks in a text hold a layout, a picture a server normally draws before it sends the text,
	/// and that the app shows as a picture that can't be shown rather than as its XML.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class MarkdownCodeLanguagesTests
	{
		/// <summary>A code block in the layout language holds a layout, in any letter case.</summary>
		[TestMethod]
		public void Test_01_IsLayout_LayoutLanguage_True()
		{
			Assert.IsTrue(MarkdownCodeLanguages.IsLayout("layout"));
			Assert.IsTrue(MarkdownCodeLanguages.IsLayout("Layout"));
			Assert.IsTrue(MarkdownCodeLanguages.IsLayout(" layout "));
		}

		/// <summary>A layout may carry a title after a colon, as an image block does.</summary>
		[TestMethod]
		public void Test_02_IsLayout_WithTitle_True()
		{
			Assert.IsTrue(MarkdownCodeLanguages.IsLayout("layout:Vote board"));
			Assert.IsTrue(MarkdownCodeLanguages.IsLayout("layout :Vote board"));
		}

		/// <summary>Other code blocks, a block without a language, and a language that only starts like layout are not layouts.</summary>
		[TestMethod]
		public void Test_03_IsLayout_OtherLanguages_False()
		{
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout(null));
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout(string.Empty));
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout("xml"));
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout("graph"));
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout("image/png:Title"));
			Assert.IsFalse(MarkdownCodeLanguages.IsLayout("layouts"));
		}
	}
}
