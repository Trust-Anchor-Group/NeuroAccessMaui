using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UnitTests.Kit
{
	/// <summary>Checks how actions share a row as labels, available space and visibility change.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ActionButtonSizingTests
	{
		/// <summary>Both actions get half the space left after the gap, including an exact fit.</summary>
		[TestMethod]
		public void Test_01_EqualColumns_UseAvailableWidth()
		{
			Assert.AreEqual(new ActionButtonSizing(320, 156, false), ActionButtonSizing.Calculate(320, 2, 100));
			Assert.AreEqual(new ActionButtonSizing(320, 156, false), ActionButtonSizing.Calculate(320, 2, 156));
		}

		/// <summary>A longer translation or larger text puts both actions on separate full-width rows.</summary>
		[TestMethod]
		public void Test_02_WiderLabel_StacksBothButtons()
		{
			Assert.AreEqual(new ActionButtonSizing(320, 320, true), ActionButtonSizing.Calculate(320, 2, 157));
			Assert.AreEqual(new ActionButtonSizing(320, 320, true), ActionButtonSizing.Calculate(320, 2, 360));
		}

		/// <summary>Hidden actions leave no empty column or gap.</summary>
		[TestMethod]
		public void Test_03_OneOrNoVisibleActions()
		{
			Assert.AreEqual(new ActionButtonSizing(320, 320, false), ActionButtonSizing.Calculate(320, 1, 80));
			Assert.AreEqual(default(ActionButtonSizing), ActionButtonSizing.Calculate(320, 0, 0));
		}

		/// <summary>A preliminary measurement returns a finite natural width, even before a parent assigns space.</summary>
		[TestMethod]
		public void Test_04_UnboundedOrEmptySpace()
		{
			Assert.AreEqual(new ActionButtonSizing(208, 100, false), ActionButtonSizing.Calculate(double.PositiveInfinity, 2, 100));
			Assert.AreEqual(new ActionButtonSizing(0, 0, true), ActionButtonSizing.Calculate(-4, 2, 100));
		}
	}
}
