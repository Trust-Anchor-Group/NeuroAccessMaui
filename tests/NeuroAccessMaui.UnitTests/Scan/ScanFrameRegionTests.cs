using NeuroAccessMaui.UI.Pages.Main.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks where the scan frame lies in the camera's frames, how glare is told, and when the exposure changes.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanFrameRegionTests
{
	/// <summary>Maps a centred scan frame on an upright frame that fills the view exactly, with the margin added.</summary>
	[TestMethod]
	public void Test_01_CropOf_UprightFullView_CentredWithMargin()
	{
		ScanCrop? Crop = ScanFrameRegion.CropOf(1000, 1000, 0, 500, 500, 0.25, 0.25, 0.5, 0.5);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(new ScanCrop(175, 175, 650, 650), Crop.Value);
	}

	/// <summary>Takes away the part of the frame the view cuts off at the sides when the frame is wider than the view.</summary>
	[TestMethod]
	public void Test_02_CropOf_CutAtSides_ShiftsIntoFrame()
	{
		// A 1600 by 900 frame in a 900 by 900 view: scale 1, and 350 cut on each side. The middle half of the view, with its
		// margin, runs from 157.5 to 742.5 in the view, so from 507.5 to 1092.5 across the frame.
		ScanCrop? Crop = ScanFrameRegion.CropOf(1600, 900, 0, 900, 900, 0.25, 0.25, 0.5, 0.5);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(new ScanCrop(507, 157, 586, 586), Crop.Value);
	}

	/// <summary>Maps the top of a portrait preview to the first columns of a landscape frame turned 90 degrees.</summary>
	[TestMethod]
	public void Test_03_CropOf_Rotated90_TopOfViewIsLeftOfFrame()
	{
		// A 1280 by 720 frame shown upright as 720 by 1280, in a 720 by 1280 view. The top tenth of the view, without margin
		// beyond the edges, is the first 128 or so columns of the frame, across all its rows.
		ScanCrop? Crop = ScanFrameRegion.CropOf(1280, 720, 90, 720, 1280, 0, 0, 1, 0.1);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(0, Crop.Value.Left);
		Assert.AreEqual(0, Crop.Value.Top);
		Assert.AreEqual(720, Crop.Value.Height);
		Assert.IsTrue(Crop.Value.Width is >= 140 and <= 150, "Width " + Crop.Value.Width);
	}

	/// <summary>Maps the left of a portrait preview to the last rows of a landscape frame turned 90 degrees.</summary>
	[TestMethod]
	public void Test_04_CropOf_Rotated90_LeftOfViewIsBottomOfFrame()
	{
		ScanCrop? Crop = ScanFrameRegion.CropOf(1280, 720, 90, 720, 1280, 0, 0.2, 0.2, 0.2);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(720, Crop.Value.Top + Crop.Value.Height);
		Assert.IsTrue(Crop.Value.Top > 500, "Top " + Crop.Value.Top);
	}

	/// <summary>Maps the left of a portrait preview to the first rows of a frame turned 270 degrees.</summary>
	[TestMethod]
	public void Test_05_CropOf_Rotated270_LeftOfViewIsTopOfFrame()
	{
		ScanCrop? Crop = ScanFrameRegion.CropOf(1280, 720, 270, 720, 1280, 0, 0.2, 0.2, 0.2);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(0, Crop.Value.Top);
		Assert.IsTrue(Crop.Value.Height < 220, "Height " + Crop.Value.Height);
	}

	/// <summary>Keeps the part inside the frame when the margin would reach past its edges.</summary>
	[TestMethod]
	public void Test_06_CropOf_MarginPastEdges_Clamped()
	{
		ScanCrop? Crop = ScanFrameRegion.CropOf(640, 480, 0, 640, 480, 0, 0, 1, 1);

		Assert.IsNotNull(Crop);
		Assert.AreEqual(new ScanCrop(0, 0, 640, 480), Crop.Value);
	}

	/// <summary>Gives nothing when the sizes are missing, the turn is odd, or the part is too small to hold a code.</summary>
	[TestMethod]
	public void Test_07_CropOf_Unusable_Null()
	{
		Assert.IsNull(ScanFrameRegion.CropOf(0, 480, 0, 640, 480, 0.25, 0.25, 0.5, 0.5));
		Assert.IsNull(ScanFrameRegion.CropOf(640, 480, 0, 0, 480, 0.25, 0.25, 0.5, 0.5));
		Assert.IsNull(ScanFrameRegion.CropOf(640, 480, 45, 640, 480, 0.25, 0.25, 0.5, 0.5));
		Assert.IsNull(ScanFrameRegion.CropOf(640, 480, 0, 640, 480, 0.5, 0.5, 0.01, 0.01));
	}

	/// <summary>Counts the share of pure white pixels in the part looked at, and nothing outside it.</summary>
	[TestMethod]
	public void Test_08_BlownOutShare_CountsWhiteInCrop()
	{
		byte[] Frame = new byte[100 * 100];
		for (int y = 0; y < 100; y++)
		{
			for (int x = 0; x < 100; x++)
				Frame[(y * 100) + x] = x < 50 ? (byte)255 : (byte)120;
		}

		Assert.AreEqual(0.5, ScanFrameRegion.BlownOutShare(Frame, 100, new ScanCrop(0, 0, 100, 100), 1), 0.0001);
		Assert.AreEqual(1.0, ScanFrameRegion.BlownOutShare(Frame, 100, new ScanCrop(0, 0, 50, 100), 2), 0.0001);
		Assert.AreEqual(0.0, ScanFrameRegion.BlownOutShare(Frame, 100, new ScanCrop(50, 0, 50, 100), 4), 0.0001);
		Assert.AreEqual(0.0, ScanFrameRegion.BlownOutShare(Frame, 100, new ScanCrop(0, 0, 100, 100), 0), 0.0001);
	}

	/// <summary>Turns the exposure down a step at a time while there is glare, no lower than two steps.</summary>
	[TestMethod]
	public void Test_09_ExposureStepFor_Glare_StepsDownToLowest()
	{
		Assert.AreEqual(-1, ScanFrameRegion.ExposureStepFor(0.6, 0));
		Assert.AreEqual(-2, ScanFrameRegion.ExposureStepFor(0.6, -1));
		Assert.AreEqual(-2, ScanFrameRegion.ExposureStepFor(0.6, -2));
	}

	/// <summary>Turns the exposure back towards normal once the glare is gone, and keeps it between the two levels.</summary>
	[TestMethod]
	public void Test_10_ExposureStepFor_ClearOrBetween_UpOrKept()
	{
		Assert.AreEqual(-1, ScanFrameRegion.ExposureStepFor(0.01, -2));
		Assert.AreEqual(0, ScanFrameRegion.ExposureStepFor(0.01, -1));
		Assert.AreEqual(0, ScanFrameRegion.ExposureStepFor(0.0, 0));
		Assert.AreEqual(-1, ScanFrameRegion.ExposureStepFor(0.15, -1));
		Assert.AreEqual(0, ScanFrameRegion.ExposureStepFor(0.15, 0));
	}

	/// <summary>Reads the whole frame once every five frames in a row without a code, and not before.</summary>
	[TestMethod]
	public void Test_11_ReadsWholeFrame_EveryFifth()
	{
		Assert.IsFalse(ScanFrameRegion.ReadsWholeFrame(0));
		Assert.IsFalse(ScanFrameRegion.ReadsWholeFrame(4));
		Assert.IsTrue(ScanFrameRegion.ReadsWholeFrame(5));
		Assert.IsFalse(ScanFrameRegion.ReadsWholeFrame(6));
		Assert.IsTrue(ScanFrameRegion.ReadsWholeFrame(10));
	}

	/// <summary>Samples glare in the viewfinder even when the decoder retries on the whole frame.</summary>
	[TestMethod]
	public void Test_12_SelectCrops_WholeFrameRetryKeepsGlareCrop()
	{
		ScanCrop Area = new ScanCrop(100, 100, 200, 200);

		(ScanCrop? DecodeCrop, ScanCrop? GlareCrop) = ScanFrameRegion.SelectCrops(Area, 5, true);

		Assert.IsNull(DecodeCrop);
		Assert.AreEqual<ScanCrop?>(Area, GlareCrop);
	}
}
