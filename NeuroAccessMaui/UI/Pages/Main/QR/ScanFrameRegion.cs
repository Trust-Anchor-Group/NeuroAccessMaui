using System;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// Works out where the scan frame on the screen lies in the camera's frames, whether that part is glaring, and how far to
	/// turn the camera's exposure down for it. It holds no state and has no platform parts, so it can be tested on its own.
	/// </summary>
	/// <remarks>
	/// The preview fills its view and is cut at the sides or at the top and bottom, as the camera's own preview does. Frames
	/// come in the camera's own orientation, which is turned by a multiple of 90 degrees from how the preview shows them.
	/// </remarks>
	public static class ScanFrameRegion
	{
		/// <summary>
		/// How much is added around the scan frame on each side, as a share of its size, so a code that sticks out a little
		/// is still read.
		/// </summary>
		public const double Margin = 0.15;

		/// <summary>
		/// A pixel at least this bright counts as blown out: pure white, with nothing to read in it.
		/// </summary>
		public const byte BlownOutLevel = 250;

		/// <summary>
		/// The share of blown-out pixels from which the exposure is turned down a step.
		/// </summary>
		public const double GlareShare = 0.25;

		/// <summary>
		/// The share of blown-out pixels below which the exposure is turned back up a step.
		/// </summary>
		public const double ClearShare = 0.05;

		/// <summary>
		/// The darkest the exposure is set for glare, in steps of exposure.
		/// </summary>
		public const int LowestExposureStep = -2;

		/// <summary>
		/// After this many frames in a row with no code in the scan frame, the whole frame is read once, so a code outside the
		/// scan frame is found too.
		/// </summary>
		public const int FullFrameEvery = 5;

		/// <summary>
		/// Gets the part of a camera frame that the scan frame on the screen shows, with a margin around it.
		/// </summary>
		/// <param name="FrameWidth">The frame's width, in its own pixels.</param>
		/// <param name="FrameHeight">The frame's height, in its own pixels.</param>
		/// <param name="Rotation">How far the frame is turned clockwise to show it upright: 0, 90, 180 or 270 degrees.</param>
		/// <param name="ViewWidth">The width of the view that shows the preview.</param>
		/// <param name="ViewHeight">The height of the view that shows the preview.</param>
		/// <param name="AreaX">The scan frame's left edge, as a share of the view's width.</param>
		/// <param name="AreaY">The scan frame's top edge, as a share of the view's height.</param>
		/// <param name="AreaWidth">The scan frame's width, as a share of the view's width.</param>
		/// <param name="AreaHeight">The scan frame's height, as a share of the view's height.</param>
		/// <returns>The part of the frame, or <c>null</c> if it can't be worked out, and the whole frame is read.</returns>
		public static ScanCrop? CropOf(int FrameWidth, int FrameHeight, int Rotation, double ViewWidth, double ViewHeight,
			double AreaX, double AreaY, double AreaWidth, double AreaHeight)
		{
			if (FrameWidth <= 0 || FrameHeight <= 0 || ViewWidth <= 0 || ViewHeight <= 0 || AreaWidth <= 0 || AreaHeight <= 0)
				return null;

			int Turn = ((Rotation % 360) + 360) % 360;
			if (Turn % 90 != 0)
				return null;

			// The frame as the preview shows it, upright.
			bool Sideways = Turn is 90 or 270;
			double ShownWidth = Sideways ? FrameHeight : FrameWidth;
			double ShownHeight = Sideways ? FrameWidth : FrameHeight;

			// The preview fills the view, so the frame is scaled up until both sides cover it, and what sticks out is cut.
			double Scale = Math.Max(ViewWidth / ShownWidth, ViewHeight / ShownHeight);
			double CutX = ((ShownWidth * Scale) - ViewWidth) / 2;
			double CutY = ((ShownHeight * Scale) - ViewHeight) / 2;

			double MarginX = AreaWidth * Margin;
			double MarginY = AreaHeight * Margin;
			double Left = (((AreaX - MarginX) * ViewWidth) + CutX) / Scale;
			double Top = (((AreaY - MarginY) * ViewHeight) + CutY) / Scale;
			double Right = (((AreaX + AreaWidth + MarginX) * ViewWidth) + CutX) / Scale;
			double Bottom = (((AreaY + AreaHeight + MarginY) * ViewHeight) + CutY) / Scale;

			Left = Math.Clamp(Left, 0, ShownWidth);
			Right = Math.Clamp(Right, 0, ShownWidth);
			Top = Math.Clamp(Top, 0, ShownHeight);
			Bottom = Math.Clamp(Bottom, 0, ShownHeight);

			// Back to the frame's own orientation: a frame turned 90 degrees clockwise to be shown has its first row on the
			// left of what is shown, and its first column at the bottom.
			(double X0, double Y0, double X1, double Y1) = Turn switch
			{
				90 => (Top, ShownWidth - Right, Bottom, ShownWidth - Left),
				180 => (ShownWidth - Right, ShownHeight - Bottom, ShownWidth - Left, ShownHeight - Top),
				270 => (ShownHeight - Bottom, Left, ShownHeight - Top, Right),
				_ => (Left, Top, Right, Bottom)
			};

			int CropLeft = (int)Math.Floor(X0);
			int CropTop = (int)Math.Floor(Y0);
			int CropWidth = (int)Math.Ceiling(X1) - CropLeft;
			int CropHeight = (int)Math.Ceiling(Y1) - CropTop;

			CropWidth = Math.Min(CropWidth, FrameWidth - CropLeft);
			CropHeight = Math.Min(CropHeight, FrameHeight - CropTop);

			// A part too small to hold a code is not worth reading on its own.
			if (CropWidth < 32 || CropHeight < 32)
				return null;

			return new ScanCrop(CropLeft, CropTop, CropWidth, CropHeight);
		}

		/// <summary>
		/// Gets the share of blown-out pixels in a part of a frame, looking at every <paramref name="Step"/>th pixel across and
		/// down, which is enough to tell glare and keeps it quick.
		/// </summary>
		/// <param name="Luminance">The frame's brightness, one byte a pixel, row by row.</param>
		/// <param name="FrameWidth">The frame's width.</param>
		/// <param name="Crop">The part to look at.</param>
		/// <param name="Step">How many pixels apart the pixels looked at are.</param>
		/// <returns>The share, from 0 to 1, or 0 if there is nothing to look at.</returns>
		public static double BlownOutShare(ReadOnlySpan<byte> Luminance, int FrameWidth, ScanCrop Crop, int Step)
		{
			if (FrameWidth <= 0 || Step <= 0)
				return 0;

			int Looked = 0;
			int BlownOut = 0;

			for (int y = Crop.Top; y < Crop.Top + Crop.Height; y += Step)
			{
				int RowStart = y * FrameWidth;

				for (int x = Crop.Left; x < Crop.Left + Crop.Width; x += Step)
				{
					int i = RowStart + x;
					if (i < 0 || i >= Luminance.Length)
						continue;

					Looked++;
					if (Luminance[i] >= BlownOutLevel)
						BlownOut++;
				}
			}

			return Looked == 0 ? 0 : (double)BlownOut / Looked;
		}

		/// <summary>
		/// Gets the exposure step to use, given how much of the scan frame is blown out: a step darker while a lot of it is,
		/// down to <see cref="LowestExposureStep"/>, a step back towards normal once little is, and no change in between, so
		/// it doesn't go back and forth.
		/// </summary>
		/// <param name="BlownOutShare">The share of blown-out pixels in the scan frame.</param>
		/// <param name="CurrentStep">The step in use, 0 for normal.</param>
		/// <returns>The step to use.</returns>
		public static int ExposureStepFor(double BlownOutShare, int CurrentStep)
		{
			if (BlownOutShare >= GlareShare)
				return Math.Max(LowestExposureStep, CurrentStep - 1);

			if (BlownOutShare <= ClearShare)
				return Math.Min(0, CurrentStep + 1);

			return CurrentStep;
		}

		/// <summary>
		/// Tells if the whole frame is read this time, rather than only the scan frame: once after every
		/// <see cref="FullFrameEvery"/> frames in a row without a code.
		/// </summary>
		/// <param name="FramesWithoutCode">How many frames in a row had no code in the scan frame.</param>
		/// <returns>If the whole frame is read.</returns>
		public static bool ReadsWholeFrame(int FramesWithoutCode)
		{
			return FramesWithoutCode > 0 && FramesWithoutCode % FullFrameEvery == 0;
		}

		/// <summary>Selects the regions to decode and to measure for glare independently.</summary>
		/// <param name="Area">The viewfinder crop, if available.</param>
		/// <param name="FramesWithoutCode">How many frames in a row had no code.</param>
		/// <param name="ChecksGlare">Whether this frame is due for a glare check.</param>
		/// <returns>The decode crop, with <c>null</c> for the whole frame, and the optional glare crop.</returns>
		internal static (ScanCrop? DecodeCrop, ScanCrop? GlareCrop) SelectCrops(ScanCrop? Area, int FramesWithoutCode, bool ChecksGlare)
		{
			return (ReadsWholeFrame(FramesWithoutCode) ? null : Area, ChecksGlare ? Area : null);
		}
	}
}
