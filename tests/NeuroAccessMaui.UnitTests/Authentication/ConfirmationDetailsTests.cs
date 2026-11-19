using System.Globalization;
using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the line saying what the user confirms is shown on one line, in the order it was written, and never so long that it is cut off unseen.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ConfirmationDetailsTests
{
	/// <summary>An ordinary line is shown as it is.</summary>
	[TestMethod]
	public void Test_01_PlainLine_Unchanged()
	{
		Assert.AreEqual("Send 1 250,50 EUR to Alice", ConfirmationDetails.Clean("Send 1 250,50 EUR to Alice"));
		Assert.AreEqual("Pay 99 SEK to " + Text(0x00C5) + "sa", ConfirmationDetails.Clean("Pay 99 SEK to " + Text(0x00C5) + "sa"));
	}

	/// <summary>Nothing, or only white space or removed characters, shows nothing.</summary>
	[TestMethod]
	public void Test_02_Empty_Null()
	{
		Assert.IsNull(ConfirmationDetails.Clean(null));
		Assert.IsNull(ConfirmationDetails.Clean(string.Empty));
		Assert.IsNull(ConfirmationDetails.Clean(" " + Text(0x09) + Text(0x0D) + Text(0x0A) + " "));
		Assert.IsNull(ConfirmationDetails.Clean(Text(0x202E) + Text(0x2066) + Text(0x2069)));
	}

	/// <summary>Line breaks, tabs, other control characters and line or paragraph separators become one space, so the line stays
	/// on one line and words do not run together.</summary>
	[TestMethod]
	public void Test_03_LineBreaksAndControls_BecomeOneSpace()
	{
		Assert.AreEqual("Send 10 EUR to Alice", ConfirmationDetails.Clean("Send 10 EUR" + Text(0x0D) + Text(0x0A) + "to Alice"));
		Assert.AreEqual("Send 10 EUR to Alice",
			ConfirmationDetails.Clean("Send" + Text(0x09) + "10" + Text(0x00) + "EUR" + Text(0x2028) + "to" + Text(0x2029) + "Alice"));
		Assert.AreEqual("Send 10 EUR to Alice", ConfirmationDetails.Clean("  Send   10 EUR to Alice " + Text(0x07)));
		Assert.AreEqual("Send 10 EUR", ConfirmationDetails.Clean("Send" + Text(0x85) + " 10" + Text(0x1B) + " EUR"));
	}

	/// <summary>Characters that override or isolate the direction of text, U+202A to U+202E and U+2066 to U+2069, are removed, so a
	/// name cannot make the amount or another name read backwards. Right-to-left letters themselves are kept.</summary>
	[TestMethod]
	public void Test_04_DirectionOverrides_Removed()
	{
		Assert.AreEqual("Send 10 EUR to Mallory", ConfirmationDetails.Clean("Send 10 EUR to " + Text(0x202E) + "Mallory" + Text(0x202C)));

		for (int Code = 0x202A; Code <= 0x202E; Code++)
			Assert.AreEqual("AB", ConfirmationDetails.Clean("A" + Text(Code) + "B"), Code.ToString("X4", CultureInfo.InvariantCulture));

		for (int Code = 0x2066; Code <= 0x2069; Code++)
			Assert.AreEqual("AB", ConfirmationDetails.Clean("A" + Text(Code) + "B"), Code.ToString("X4", CultureInfo.InvariantCulture));

		string Hebrew = Text(0x05E9) + Text(0x05DC) + Text(0x05D5) + Text(0x05DD);
		Assert.AreEqual(Hebrew + " Alice", ConfirmationDetails.Clean(Hebrew + " Alice"));
	}

	/// <summary>A line longer than the limit of 160 is cut to exactly the limit, ending with an ellipsis; one at the limit is kept
	/// whole.</summary>
	[TestMethod]
	public void Test_05_LongLine_CutWithEllipsis()
	{
		Assert.AreEqual(160, ConfirmationDetails.MaxLength);

		string AtLimit = new('a', ConfirmationDetails.MaxLength);
		Assert.AreEqual(AtLimit, ConfirmationDetails.Clean(AtLimit));

		string? Cut = ConfirmationDetails.Clean(new string('a', ConfirmationDetails.MaxLength + 40));
		Assert.IsNotNull(Cut);
		Assert.AreEqual(ConfirmationDetails.MaxLength, Cut.Length);
		Assert.AreEqual(ConfirmationDetails.Ellipsis, Cut[^1]);
	}

	/// <summary>A character made of two code units, such as an emoji, is never split at the cut.</summary>
	[TestMethod]
	public void Test_06_LongLine_NeverSplitsASurrogatePair()
	{
		string Emoji = char.ConvertFromUtf32(0x1F600);
		string? Cut = ConfirmationDetails.Clean(new string('a', ConfirmationDetails.MaxLength - 2) + Emoji + "tail");

		Assert.IsNotNull(Cut);
		Assert.IsTrue(Cut.Length <= ConfirmationDetails.MaxLength);
		Assert.AreEqual(ConfirmationDetails.Ellipsis, Cut[^1]);

		for (int i = 0; i < Cut.Length; i++)
		{
			if (char.IsHighSurrogate(Cut[i]))
				Assert.IsTrue(i + 1 < Cut.Length && char.IsLowSurrogate(Cut[i + 1]), "A high surrogate is followed by its low surrogate.");
		}
	}

	/// <summary>Makes a one-character text from its code, so the source holds no invisible characters.</summary>
	private static string Text(int Code) => ((char)Code).ToString();
}
