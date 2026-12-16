using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UnitTests.Navigation
{
	/// <summary>Checks how far back a page goes, given how it and the page under it were opened.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class BackRouteTests
	{
		/// <summary>A page that inherits its way back from a form opened from a scanned document goes back two pages, past the
		/// form to the scan page.</summary>
		[TestMethod]
		public void Test_01_GetBackRoute_InheritedOverPop2Form_GoesBackTwo()
		{
			NavigationArgs Camera = OpenOver(FormOpenedAfterScan(), BackMethod.Inherited);

			Assert.AreEqual("../..", Camera.GetBackRoute());
		}

		/// <summary>A page opened with a way back of one page goes back to the form, however the form was opened.</summary>
		[TestMethod]
		public void Test_02_GetBackRoute_PopOverPop2Form_GoesBackOne()
		{
			NavigationArgs Camera = OpenOver(FormOpenedAfterScan(), BackMethod.Pop);

			Assert.AreEqual("..", Camera.GetBackRoute());
		}

		/// <summary>A page that inherits its way back from a form opened from the list of applications, which inherits its own,
		/// goes back one page.</summary>
		[TestMethod]
		public void Test_03_GetBackRoute_InheritedOverInheritedForm_GoesBackOne()
		{
			NavigationArgs Applications = OpenOver(null, BackMethod.Inherited);
			NavigationArgs Form = OpenOver(Applications, BackMethod.Inherited);
			NavigationArgs Camera = OpenOver(Form, BackMethod.Inherited);

			Assert.AreEqual("..", Camera.GetBackRoute());
		}

		/// <summary>Inherited routes use the first explicit setting even across several intermediate pages.</summary>
		[TestMethod]
		[DataRow(BackMethod.Pop3, "../../..")]
		[DataRow(BackMethod.CurrentPage, "..")]
		[DataRow(BackMethod.PopToRoot, "..")]
		public void Test_04_GetBackRoute_MultipleInheritedPages_UsesExistingPopDepth(BackMethod Method, string Route)
		{
			NavigationArgs Start = OpenOver(null, Method);
			NavigationArgs Form = OpenOver(Start, BackMethod.Inherited);
			NavigationArgs Camera = OpenOver(Form, BackMethod.Inherited);

			Assert.AreEqual(Route, Camera.GetBackRoute());
		}

		/// <summary>The form as the travel document page opens it after a scan: over that page, going back past it.</summary>
		private static NavigationArgs FormOpenedAfterScan()
		{
			NavigationArgs Applications = OpenOver(null, BackMethod.Inherited);
			NavigationArgs TravelDocument = OpenOver(Applications, BackMethod.Inherited);
			return OpenOver(TravelDocument, BackMethod.Pop2);
		}

		/// <summary>The arguments of a page opened over a page with the given arguments.</summary>
		private static NavigationArgs OpenOver(NavigationArgs? Parent, BackMethod Back)
		{
			NavigationArgs Args = new();
			Args.SetBackArguments(Parent, Back);
			return Args;
		}
	}
}
