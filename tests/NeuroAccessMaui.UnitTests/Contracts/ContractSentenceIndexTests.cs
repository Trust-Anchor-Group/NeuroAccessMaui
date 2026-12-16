using System.Text;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how the sentences of a contract's text are found for each value, and filled in with the values entered so
/// far, for the "In the contract" blocks under the values of a new contract.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractSentenceIndexTests
{
	private const string heading = "In the contract";

	/// <summary>A sale, as the contract library writes its text: two sections, a paragraph outside them, and a list.</summary>
	private const string saleText =
		"<humanReadableText xml:lang=\"en\">" +
		"<section><header><text>The sale</text></header><body>" +
		"<paragraph><text>The Seller sells </text><parameter name=\"What\"/><text> to the Buyer, in the condition it is in on the day of pick-up. The sale covers </text><parameter name=\"Quantity\"/><text> item.</text></paragraph>" +
		"</body></section>" +
		"<section><header><text>Price and </text><parameter name=\"Currency\"/></header><body>" +
		"<paragraph><text>The Buyer pays </text><parameter name=\"Price\"/><text> </text><parameter name=\"Currency\"/><text> for each piece. The Buyer pays the whole price of </text><parameter name=\"Total\"/><text> </text><parameter name=\"Currency\"/><text> before pick-up.</text></paragraph>" +
		"</body></section>" +
		"<paragraph><text>The Buyer picks it up on </text><parameter name=\"Date\"/><text> at </text><parameter name=\"Time\"/><text>.</text></paragraph>" +
		"<bulletItems><item><text>Pick-up place: </text><parameter name=\"Place\"/></item></bulletItems>" +
		"</humanReadableText>";

	/// <summary>Gives an index without sentences for a missing, empty or broken text.</summary>
	[TestMethod]
	public void Test_01_Parse_MissingOrBroken_Empty()
	{
		Assert.IsFalse(ContractSentenceIndex.Parse(null).HasSentences);
		Assert.IsFalse(ContractSentenceIndex.Parse("  ").HasSentences);
		Assert.IsFalse(ContractSentenceIndex.Parse("<humanReadableText><paragraph>").HasSentences);
		Assert.AreEqual(0, ContractSentenceIndex.Parse("<humanReadableText/>").GetSentences("Price").Count);
	}

	/// <summary>Finds both sentences that use a value, in reading order.</summary>
	[TestMethod]
	public void Test_02_GetSentences_InTwoSentences_Both()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		IReadOnlyList<ContractSentence> Sentences = Index.GetSentences("Currency");

		Assert.AreEqual(2, Sentences.Count);
		Assert.AreEqual("The Buyer pays {Price} {Currency} for each piece.", Write(Sentences[0]));
		Assert.AreEqual("The Buyer pays the whole price of {Total} {Currency} before pick-up.", Write(Sentences[1]));
	}

	/// <summary>Finds no sentence for a value the text doesn't use, or uses only in a list or a heading.</summary>
	[TestMethod]
	public void Test_03_GetSentences_NotInAnyParagraph_None()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);

		Assert.AreEqual(0, Index.GetSentences("Unknown").Count);
		Assert.AreEqual(0, Index.GetSentences("Place").Count);
		CollectionAssert.Contains(Index.ReferencedNames.ToArray(), "Place");
	}

	/// <summary>Reads the paragraphs inside sections, and splits a paragraph into its sentences.</summary>
	[TestMethod]
	public void Test_04_GetSentences_InsideSection_Found()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);

		Assert.AreEqual("The Seller sells {What} to the Buyer, in the condition it is in on the day of pick-up.",
			Write(Index.GetSentences("What").Single()));
		Assert.AreEqual("The sale covers {Quantity} item.", Write(Index.GetSentences("Quantity").Single()));
		Assert.AreEqual(5, Index.SentenceCount);
	}

	/// <summary>Marks the values filled in and shows the label of each missing one as a blank.</summary>
	[TestMethod]
	public void Test_05_Fill_ValuesAndBlanks_Marked()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		Dictionary<string, string> Values = new() { ["What"] = "Bicycle, blue", ["Quantity"] = string.Empty };

		ContractPassage What = Fill(Index.GetSentences("What"), Values);
		ContractPassage Quantity = Fill(Index.GetSentences("Quantity"), Values);

		Assert.AreEqual(heading, What.Heading);
		Assert.AreEqual("The Seller sells [Bicycle, blue] to the Buyer, in the condition it is in on the day of pick-up.", Show(What.Lines[0]));
		Assert.AreEqual("The sale covers <How many> item.", Show(Quantity.Lines[0]));
		Assert.AreEqual(ContractPassagePieceKind.Blank, Quantity.Lines[0][1].Kind);
	}

	/// <summary>Fills in every value a sentence uses, also those of other fields, and keeps the space between two values.</summary>
	[TestMethod]
	public void Test_06_Fill_SeveralParametersInOneSentence_Each()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		Dictionary<string, string> Values = new() { ["Date"] = "1 Mar 2027", ["Price"] = "250", ["Currency"] = "SEK" };

		ContractPassage Date = Fill(Index.GetSentences("Date"), Values);
		ContractPassage Price = Fill(Index.GetSentences("Price"), Values);

		Assert.AreEqual("The Buyer picks it up on [1 Mar 2027] at <Time>.", Show(Date.Lines[0]));
		Assert.AreEqual("The Buyer pays [250] [SEK] for each piece.", Show(Price.Lines[0]));
		Assert.AreEqual(" ", Price.Lines[0][2].Text);
		CollectionAssert.AreEqual(new[] { "Date", "Time" }, Index.GetSentences("Time").Single().ParameterNames.ToArray());
	}

	/// <summary>Shows a calculated value once it is worked out, and its label as a blank until then.</summary>
	[TestMethod]
	public void Test_07_Fill_CalculatedValue_ValueOrBlank()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		IReadOnlyList<ContractSentence> Sentences = Index.GetSentences("Total");

		ContractPassage NotYet = Fill(Sentences, new Dictionary<string, string> { ["Currency"] = "SEK" });
		ContractPassage WorkedOut = Fill(Sentences, new Dictionary<string, string> { ["Currency"] = "SEK", ["Total"] = "500" });

		Assert.AreEqual("The Buyer pays the whole price of <Total> [SEK] before pick-up.", Show(NotYet.Lines[0]));
		Assert.AreEqual("The Buyer pays the whole price of [500] [SEK] before pick-up.", Show(WorkedOut.Lines[0]));
		Assert.AreNotEqual(NotYet, WorkedOut);
	}

	/// <summary>Counts each value the whole text uses without a value once, also those in lists and headings.</summary>
	[TestMethod]
	public void Test_08_CountBlanks_EachMissingOnce()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		Dictionary<string, string> Values = new() { ["What"] = "Bicycle", ["Quantity"] = "1", ["Currency"] = "SEK", ["Date"] = "1 Mar 2027", ["Time"] = "09:30" };

		Assert.AreEqual(3, Index.CountBlanks(Name => string.IsNullOrEmpty(Values.GetValueOrDefault(Name))));
		Assert.AreEqual(8, Index.ReferencedNames.Count);
	}

	/// <summary>Doesn't end a sentence at the point in a number, and ends one at a line break.</summary>
	[TestMethod]
	public void Test_09_Split_DecimalPointAndLineBreak()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(
			"<humanReadableText>" +
			"<paragraph><text>A fee of 1.5 % of </text><parameter name=\"Price\"/><text> applies. It is paid at once.</text></paragraph>" +
			"<paragraph><text>Seller: </text><parameter name=\"Seller\"/><lineBreak/><text>Buyer: </text><parameter name=\"Buyer\"/></paragraph>" +
			"</humanReadableText>");

		Assert.AreEqual("A fee of 1.5 % of {Price} applies.", Write(Index.GetSentences("Price").Single()));
		Assert.AreEqual("Seller: {Seller}", Write(Index.GetSentences("Seller").Single()));
		Assert.AreEqual("Buyer: {Buyer}", Write(Index.GetSentences("Buyer").Single()));
	}

	/// <summary>Reads text through bold and other formatting, ignores the layout of the XML, and lists a sentence once for a
	/// value it uses twice.</summary>
	[TestMethod]
	public void Test_10_Parse_FormattingLayoutAndRepeats()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(
			"<humanReadableText>\n" +
			"  <paragraph>\n" +
			"    <bold><text>Pay </text><parameter name=\"Price\"/></bold>\n" +
			"    <text> now, and </text>\n" +
			"    <parameter name=\"Price\"/>\n" +
			"    <text> again.</text>\n" +
			"  </paragraph>\n" +
			"</humanReadableText>");

		ContractSentence Sentence = Index.GetSentences("Price").Single();

		Assert.AreEqual("Pay {Price} now, and {Price} again.", Write(Sentence));
		CollectionAssert.AreEqual(new[] { "Price" }, Sentence.ParameterNames.ToArray());
	}

	/// <summary>Reads the heading, then each sentence, and says each blank as such.</summary>
	[TestMethod]
	public void Test_11_SpokenText_HeadingSentencesAndBlanks()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		ContractPassage Passage = Fill(Index.GetSentences("Currency"), new Dictionary<string, string> { ["Price"] = "250", ["Currency"] = "SEK" });

		Assert.AreEqual("In the contract: The Buyer pays 250 SEK for each piece. The Buyer pays the whole price of (Total, blank) SEK before pick-up.",
			Passage.SpokenText);
	}

	/// <summary>Makes equal blocks of the same values, so a view isn't built again when nothing changed.</summary>
	[TestMethod]
	public void Test_12_Equals_SameShown_Equal()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		IReadOnlyList<ContractSentence> Sentences = Index.GetSentences("Price");

		ContractPassage First = Fill(Sentences, new Dictionary<string, string> { ["Price"] = "250" });
		ContractPassage Again = Fill(Sentences, new Dictionary<string, string> { ["Price"] = "250" });
		ContractPassage Changed = Fill(Sentences, new Dictionary<string, string> { ["Price"] = "260" });

		Assert.IsTrue(First.Equals(Again));
		Assert.AreEqual(First.GetHashCode(), Again.GetHashCode());
		Assert.IsFalse(First.Equals(Changed));
		Assert.IsFalse(First.Equals(null));
	}

	/// <summary>Makes a block of a role's description, one line for each line of it, and none without a description.</summary>
	[TestMethod]
	public void Test_13_FromText_LinesOrNone()
	{
		ContractPassage? Passage = ContractPassage.FromText(heading, "The Seller owns what is sold.\n\n  Hands it over at pick-up.  ");

		Assert.IsNotNull(Passage);
		Assert.AreEqual(2, Passage.Lines.Count);
		Assert.AreEqual("Hands it over at pick-up.", Show(Passage.Lines[1]));
		Assert.AreEqual("In the contract: The Seller owns what is sold. Hands it over at pick-up.", Passage.SpokenText);
		Assert.IsNull(ContractPassage.FromText(heading, null));
		Assert.IsNull(ContractPassage.FromText(heading, "  "));
	}

	/// <summary>Shows a value written on several lines on one line, as the sentence runs it in.</summary>
	[TestMethod]
	public void Test_14_Fill_ValueOnSeveralLines_OneLine()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(saleText);
		ContractPassage Passage = Fill(Index.GetSentences("What"), new Dictionary<string, string> { ["What"] = " Bicycle,\r\n  blue " });

		Assert.AreEqual("The Seller sells [Bicycle, blue] to the Buyer, in the condition it is in on the day of pick-up.", Show(Passage.Lines[0]));
	}

	/// <summary>Doesn't end a sentence after a word with a point inside, as in "e.g." or "bl.a.", even before a capital.</summary>
	[TestMethod]
	public void Test_15_Split_InnerPointAbbreviation_SentenceGoesOn()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>The Seller will not, e.g. Sundays or bl.a. Easter, deliver </text><parameter name=\"What\"/><text>.</text>");

		Assert.AreEqual("The Seller will not, e.g. Sundays or bl.a. Easter, deliver {What}.", Write(Index.GetSentences("What").Single()));
	}

	/// <summary>Doesn't end a sentence when the next word starts with a small letter, as after "approx." or "inkl. moms".</summary>
	[TestMethod]
	public void Test_16_Split_SmallLetterNext_SentenceGoesOn()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>The Seller will not deliver approx. half of </text><parameter name=\"What\"/><text> inkl. moms och frakt. Then the Buyer pays.</text>");

		Assert.AreEqual("The Seller will not deliver approx. half of {What} inkl. moms och frakt.", Write(Index.GetSentences("What").Single()));
	}

	/// <summary>Doesn't end a sentence after a short word in small letters, as in "zzgl. MwSt.", where a noun with a capital
	/// follows.</summary>
	[TestMethod]
	public void Test_17_Split_ShortSmallWord_SentenceGoesOn()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>Der Preis ist </text><parameter name=\"Price\"/><text> zzgl. MwSt. pro Stueck. Der Kaeufer zahlt.</text>");

		Assert.AreEqual("Der Preis ist {Price} zzgl. MwSt. pro Stueck.", Write(Index.GetSentences("Price").Single()));
	}

	/// <summary>Doesn't end a sentence after a number of one or two digits, which is an ordinal, as in "1. Mai".</summary>
	[TestMethod]
	public void Test_18_Split_Ordinal_SentenceGoesOn()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>Lieferung am 1. Mai an </text><parameter name=\"Buyer\"/><text>. Danach zahlt </text><parameter name=\"Buyer\"/><text>.</text>");

		IReadOnlyList<ContractSentence> Sentences = Index.GetSentences("Buyer");

		Assert.AreEqual(2, Sentences.Count);
		Assert.AreEqual("Lieferung am 1. Mai an {Buyer}.", Write(Sentences[0]));
		Assert.AreEqual("Danach zahlt {Buyer}.", Write(Sentences[1]));
	}

	/// <summary>Ends a sentence at a question mark or an exclamation mark, after a closing quote or bracket, when a capital
	/// follows.</summary>
	[TestMethod]
	public void Test_19_Split_QuestionAndExclamationBeforeClosers_Ends()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>The Seller asks: \"Is </text><parameter name=\"What\"/><text> ready?\" Then the Buyer pays (at once!) Then </text>" +
			"<parameter name=\"Seller\"/><text> delivers.</text>");

		Assert.AreEqual("The Seller asks: \"Is {What} ready?\"", Write(Index.GetSentences("What").Single()));
		Assert.AreEqual("Then {Seller} delivers.", Write(Index.GetSentences("Seller").Single()));
		Assert.AreEqual(2, Index.SentenceCount);
	}

	/// <summary>Reads the paragraphs in a section inside another section.</summary>
	[TestMethod]
	public void Test_20_GetSentences_NestedSection_Found()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(
			"<humanReadableText>" +
			"<section><header><text>Terms</text></header><body>" +
			"<section><header><text>Delivery</text></header><body>" +
			"<paragraph><text>The Seller delivers to </text><parameter name=\"Place\"/><text>.</text></paragraph>" +
			"</body></section>" +
			"</body></section>" +
			"</humanReadableText>");

		Assert.AreEqual("The Seller delivers to {Place}.", Write(Index.GetSentences("Place").Single()));
	}

	/// <summary>Finds no sentence for a value used only in a table, but counts it among the values the text uses.</summary>
	[TestMethod]
	public void Test_21_GetSentences_OnlyInTable_None()
	{
		ContractSentenceIndex Index = ContractSentenceIndex.Parse(
			"<humanReadableText>" +
			"<paragraph><text>The rates are below.</text></paragraph>" +
			"<table><row><cell alignment=\"Left\" colSpan=\"1\" header=\"false\"><text>Rate: </text><parameter name=\"Rate\"/></cell></row></table>" +
			"</humanReadableText>");

		Assert.AreEqual(0, Index.GetSentences("Rate").Count);
		Assert.IsFalse(Index.HasSentences);
		CollectionAssert.AreEqual(new[] { "Rate" }, Index.ReferencedNames.ToArray());
		Assert.AreEqual(1, Index.CountBlanks(Name => true));
	}

	/// <summary>Splits the name of a value from another contract at its first point, and shows its last part.</summary>
	[TestMethod]
	public void Test_22_ReferenceNames_SplitAndLastPart()
	{
		Assert.IsTrue(ContractSentenceIndex.TrySplitReference("Ref.Price", out string Reference, out string Inner));
		Assert.AreEqual("Ref", Reference);
		Assert.AreEqual("Price", Inner);

		Assert.IsTrue(ContractSentenceIndex.TrySplitReference("Ref.Sub.Price", out Reference, out Inner));
		Assert.AreEqual("Ref", Reference);
		Assert.AreEqual("Sub.Price", Inner);

		Assert.IsFalse(ContractSentenceIndex.TrySplitReference("Price", out _, out _));
		Assert.IsFalse(ContractSentenceIndex.TrySplitReference(".Price", out _, out _));
		Assert.IsFalse(ContractSentenceIndex.TrySplitReference("Ref.", out _, out _));

		Assert.AreEqual("Price", ContractSentenceIndex.LastNamePart("Ref.Sub.Price"));
		Assert.AreEqual("Price", ContractSentenceIndex.LastNamePart("Price"));
	}

	/// <summary>Counts only the blanks the caller counts, so values from IDs and other contracts can be left out.</summary>
	[TestMethod]
	public void Test_23_CountBlanks_OnlyThoseCounted()
	{
		ContractSentenceIndex Index = Paragraph(
			"<text>The Buyer </text><parameter name=\"BuyerName\"/><text> pays </text><parameter name=\"Price\"/><text> of </text>" +
			"<parameter name=\"Ref.Price\"/><text>.</text>");
		HashSet<string> Fillable = new(StringComparer.Ordinal) { "Price" };

		Assert.AreEqual(3, Index.ReferencedNames.Count);
		Assert.AreEqual(1, Index.CountBlanks(Fillable.Contains));
	}

	/// <summary>Makes an index of a text with one paragraph.</summary>
	private static ContractSentenceIndex Paragraph(string Content)
	{
		return ContractSentenceIndex.Parse("<humanReadableText><paragraph>" + Content + "</paragraph></humanReadableText>");
	}

	/// <summary>Fills in sentences with the given values, labels and blanks.</summary>
	private static ContractPassage Fill(IReadOnlyList<ContractSentence> Sentences, Dictionary<string, string> Values)
	{
		Dictionary<string, string> Labels = new() { ["Quantity"] = "How many" };

		return ContractPassage.Fill(heading, Sentences, Name => Values.GetValueOrDefault(Name),
			Name => Labels.GetValueOrDefault(Name) ?? Name, Label => "(" + Label + ", blank)");
	}

	/// <summary>Writes a sentence as the template has it, with each parameter's name in braces.</summary>
	private static string Write(ContractSentence Sentence)
	{
		StringBuilder Text = new();

		foreach (ContractSentencePart Part in Sentence.Parts)
			Text.Append(Part.IsParameter ? "{" + Part.ParameterName + "}" : Part.Text);

		return Text.ToString();
	}

	/// <summary>Writes a filled-in sentence with each value in square brackets and each blank in angle brackets.</summary>
	private static string Show(IReadOnlyList<ContractPassagePiece> Line)
	{
		StringBuilder Text = new();

		foreach (ContractPassagePiece Piece in Line)
		{
			Text.Append(Piece.Kind switch
			{
				ContractPassagePieceKind.Value => "[" + Piece.Text + "]",
				ContractPassagePieceKind.Blank => "<" + Piece.Text + ">",
				_ => Piece.Text
			});
		}

		return Text.ToString();
	}
}
