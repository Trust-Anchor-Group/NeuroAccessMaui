using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks the pieces of the "In the contract" blocks under the values of a new contract.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractPassageTests
{
	/// <summary>Names the parameter of each value and blank in the sentences under a field, so they can be marked; the
	/// template's own text has none.</summary>
	[TestMethod]
	public void Test_01_Fill_NamesValuesAndBlanks()
	{
		ContractSentence? Sentence = ContractSentence.Create([
			ContractSentencePart.ForText("The Buyer pays "),
			ContractSentencePart.ForParameter("Price"),
			ContractSentencePart.ForText(" to "),
			ContractSentencePart.ForParameter("Seller"),
			ContractSentencePart.ForText(".")]);

		Assert.IsNotNull(Sentence);

		ContractPassage Passage = ContractPassage.Fill("In the contract", [Sentence], Name => Name == "Price" ? "1 500" : null,
			Name => Name, Label => Label);
		IReadOnlyList<ContractPassagePiece> Line = Passage.Lines[0];

		Assert.IsNull(Line[0].ParameterName);
		Assert.AreEqual(ContractPassagePieceKind.Value, Line[1].Kind);
		Assert.AreEqual("Price", Line[1].ParameterName);
		Assert.IsNull(Line[2].ParameterName);
		Assert.AreEqual(ContractPassagePieceKind.Blank, Line[3].Kind);
		Assert.AreEqual("Seller", Line[3].ParameterName);
	}

	/// <summary>Has no parameter names in a block of plain text from the template.</summary>
	[TestMethod]
	public void Test_02_FromText_NoNames()
	{
		ContractPassage? Passage = ContractPassage.FromText("In the contract", "The Seller owns what is sold.");

		Assert.IsNotNull(Passage);
		Assert.IsNull(Passage.Lines[0][0].ParameterName);
	}

	/// <summary>Only floating-point residue in calculated amounts is shortened.</summary>
	[TestMethod]
	public void Test_03_ShortAmount_UsesCurrencyAndCulture()
	{
		ContractSentence? Sentence = ContractSentence.Create([
			ContractSentencePart.ForParameter("Return"), ContractSentencePart.ForText(" "),
			ContractSentencePart.ForParameter("Currency")]);
		Assert.IsNotNull(Sentence);
		const decimal Value = 0.2999999999999999888977697537m;
		Assert.AreEqual("0.30", ContractPassage.ShortAmount(Value, "Return", "Currency", [Sentence], CultureInfo.InvariantCulture));
		Assert.AreEqual("0,30", ContractPassage.ShortAmount(Value, "Return", "Currency", [Sentence], CultureInfo.GetCultureInfo("sv-SE")));
		Assert.IsNull(ContractPassage.ShortAmount(0.3099999999999876m, "Return", "Currency", [Sentence], CultureInfo.InvariantCulture));
		Assert.IsNull(ContractPassage.ShortAmount(0.0000000000000001m, "Return", "Currency", [Sentence], CultureInfo.InvariantCulture));
	}

	/// <summary>A currency elsewhere in the sentence does not change a measurement.</summary>
	[TestMethod]
	public void Test_04_ShortAmount_LeavesMeasurementsAlone()
	{
		ContractSentence? Sentence = ContractSentence.Create([
			ContractSentencePart.ForParameter("Weight"), ContractSentencePart.ForText(" kg costs "),
			ContractSentencePart.ForParameter("Price"), ContractSentencePart.ForParameter("Currency")]);
		Assert.IsNotNull(Sentence);
		Assert.IsNull(ContractPassage.ShortAmount(0.2999999999999999888977697537m, "Weight", "Currency", [Sentence], CultureInfo.InvariantCulture));
	}
}
