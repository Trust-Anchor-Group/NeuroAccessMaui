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
}
