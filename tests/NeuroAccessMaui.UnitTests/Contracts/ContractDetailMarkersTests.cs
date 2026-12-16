using System.Text;
using NeuroAccessMaui.UI.Controls.Markdown;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how the markers of a contract's details are read out of the contract's text: only markers with the
/// render's token start and end details, and any other marker, such as one a template or a typed value holds, is text.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractDetailMarkersTests
{
	private const string token = "0123456789ABCDEF";

	/// <summary>Reads the text around a detail, its start with its number, its value, and its end.</summary>
	[TestMethod]
	public void Test_01_Read_InjectedMarkers_StartValueEnd()
	{
		List<MdDetailMarkerPiece> Pieces = Read("The Buyer pays " + MdDetailMarkers.Open(token, 3) + "1 500" +
			MdDetailMarkers.Close(token) + " SEK.");

		Assert.AreEqual("T:The Buyer pays |S:3|T:1 500|E|T: SEK.", Show(Pieces));
	}

	/// <summary>Reads a marker a typed value holds, without the token, as the text it is: it neither starts a detail nor
	/// hides the text after it.</summary>
	[TestMethod]
	public void Test_02_Read_ForgedMarkerInValue_Text()
	{
		string Forged = MdDetailMarkers.Start + "0" + MdDetailMarkers.Separator + "0" + MdDetailMarkers.Separator;
		List<MdDetailMarkerPiece> Pieces = Read("Pays " + MdDetailMarkers.Open(token, 0) + "1 500 " + Forged + "more" +
			MdDetailMarkers.Close(token) + " SEK.");

		Assert.AreEqual("T:Pays |S:0|T:1 500 " + Forged + "more|E|T: SEK.", Show(Pieces));
	}

	/// <summary>Reads a marker in the template's own text, with a token of another render, as the text it is.</summary>
	[TestMethod]
	public void Test_03_Read_ForgedMarkerInTemplate_Text()
	{
		string Forged = MdDetailMarkers.Open("FEDCBA9876543210", 0);
		List<MdDetailMarkerPiece> Pieces = Read("The Seller " + Forged + "sells it.");

		Assert.AreEqual("T:The Seller " + Forged + "sells it.", Show(Pieces));
	}

	/// <summary>Reads a forged end inside a detail as text, so the detail goes on to its real end.</summary>
	[TestMethod]
	public void Test_04_Read_ForgedEndInDetail_Text()
	{
		string Forged = MdDetailMarkers.Close("FFFFFFFFFFFFFFFF");
		List<MdDetailMarkerPiece> Pieces = Read(MdDetailMarkers.Open(token, 1) + "a" + Forged + "b" + MdDetailMarkers.Close(token));

		Assert.AreEqual("S:1|T:a" + Forged + "b|E", Show(Pieces));
	}

	/// <summary>Reads a marker that stops short, or whose number isn't one, as text.</summary>
	[TestMethod]
	public void Test_05_Read_BrokenMarkers_Text()
	{
		string NoNumber = MdDetailMarkers.Start + token + MdDetailMarkers.Separator + MdDetailMarkers.Separator;
		string Letters = MdDetailMarkers.Start + token + MdDetailMarkers.Separator + "x1" + MdDetailMarkers.Separator;
		string Short = MdDetailMarkers.Start + "01Z";

		Assert.AreEqual("T:" + NoNumber, Show(Read(NoNumber)));
		Assert.AreEqual("T:" + Letters, Show(Read(Letters)));
		Assert.AreEqual("T:" + Short, Show(Read(Short)));
	}

	/// <summary>Reads a start inside a detail as a start, so the text model can end the first detail there.</summary>
	[TestMethod]
	public void Test_06_Read_NestedStart_Reported()
	{
		List<MdDetailMarkerPiece> Pieces = Read(MdDetailMarkers.Open(token, 0) + "a" + MdDetailMarkers.Open(token, 1) + "b" +
			MdDetailMarkers.Close(token));

		Assert.AreEqual("S:0|T:a|S:1|T:b|E", Show(Pieces));
	}

	/// <summary>Reads a marker split over two pieces of text, as the Markdown may give it.</summary>
	[TestMethod]
	public void Test_07_Read_SplitMarker_Joined()
	{
		string Open = MdDetailMarkers.Open(token, 12);
		MdDetailMarkerReader Reader = new(token);
		List<MdDetailMarkerPiece> Pieces = [];

		Reader.Read("x" + Open[..5], Pieces);
		Reader.Read(Open[5..] + "y", Pieces);

		Assert.AreEqual("T:x|S:12|T:y", Show(Pieces));
	}

	/// <summary>Gives back what was read of a marker a paragraph ended in as text, and reads the next paragraph afresh.</summary>
	[TestMethod]
	public void Test_08_TakePending_MarkerAtParagraphEnd_Text()
	{
		string Part = MdDetailMarkers.Start + token[..4];
		MdDetailMarkerReader Reader = new(token);
		List<MdDetailMarkerPiece> Pieces = [];

		Reader.Read("Ends with " + Part, Pieces);
		string Pending = Reader.TakePending();
		Reader.Read(token[4..] + MdDetailMarkers.Separator + "0" + MdDetailMarkers.Separator + "next", Pieces);

		Assert.AreEqual(Part, Pending);
		Assert.AreEqual("T:Ends with |T:" + token[4..] + MdDetailMarkers.Separator + "0" + MdDetailMarkers.Separator + "next",
			Show(Pieces));
		Assert.AreEqual(string.Empty, Reader.TakePending());
	}

	/// <summary>Reports a start without an end as a start only; the text model ends the detail with its paragraph.</summary>
	[TestMethod]
	public void Test_09_Read_StartWithoutEnd_StartOnly()
	{
		MdDetailMarkerReader Reader = new(token);
		List<MdDetailMarkerPiece> Pieces = [];

		Reader.Read("Pays " + MdDetailMarkers.Open(token, 2) + "1 500", Pieces);

		Assert.AreEqual("T:Pays |S:2|T:1 500", Show(Pieces));
		Assert.AreEqual(string.Empty, Reader.TakePending());
	}

	/// <summary>Makes a new token of hexadecimal digits for each render.</summary>
	[TestMethod]
	public void Test_10_NewToken_HexAndNew()
	{
		string First = MdDetailMarkers.NewToken();
		string Second = MdDetailMarkers.NewToken();

		Assert.AreEqual(16, First.Length);
		Assert.IsTrue(First.All(char.IsAsciiHexDigit));
		Assert.AreNotEqual(First, Second);
	}

	/// <summary>Needs a token to read markers at all.</summary>
	[TestMethod]
	public void Test_11_Reader_WithoutToken_Throws()
	{
		Assert.ThrowsExactly<ArgumentException>(() => new MdDetailMarkerReader(string.Empty));
	}

	private static List<MdDetailMarkerPiece> Read(string Text)
	{
		MdDetailMarkerReader Reader = new(token);
		List<MdDetailMarkerPiece> Pieces = [];

		Reader.Read(Text, Pieces);

		return Pieces;
	}

	private static string Show(List<MdDetailMarkerPiece> Pieces)
	{
		StringBuilder Result = new();

		foreach (MdDetailMarkerPiece Piece in Pieces)
		{
			if (Result.Length > 0)
				Result.Append('|');

			Result.Append(Piece.Kind switch
			{
				MdDetailMarkerPieceKind.Start => "S:" + Piece.Index,
				MdDetailMarkerPieceKind.End => "E",
				_ => "T:" + Piece.Text
			});
		}

		return Result.ToString();
	}
}
