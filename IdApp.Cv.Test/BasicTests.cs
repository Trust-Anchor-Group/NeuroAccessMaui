using IdApp.Cv.Basic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks how views and copies share pixel storage.</summary>
	[TestClass]
	public sealed class BasicTests
	{
		/// <summary>Filling a region changes only those pixels and leaves an earlier copy intact.</summary>
		[TestMethod]
		public void Test_01_FillRegion_LeavesCopyUnchanged()
		{
			Matrix<uint> Image = new(3, 2, [1, 2, 3, 4, 5, 6]);
			Matrix<uint> Copy = Image.Copy();

			Image.Region(1, 0, 1, 2).Fill(42u);

			CollectionAssert.AreEqual(new uint[] { 1, 42, 3, 4, 42, 6 }, Image.Data);
			CollectionAssert.AreEqual(new uint[] { 1, 2, 3, 4, 5, 6 }, Copy.Data);
		}
	}
}
