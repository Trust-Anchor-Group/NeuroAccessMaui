using System;

namespace NeuroAccessMaui.Camera
{
	/// <summary>
	/// Works out how far to zoom in so that a code held close stays in focus, for <see cref="CameraOptions.CloseFocus"/>.
	/// </summary>
	/// <remarks>
	/// A lens can't focus closer than its minimum focus distance. If a small code only fills the scan frame when the phone is
	/// held closer than that, the picture is zoomed in, so the code fills the frame from where the lens can still focus.
	/// The phone is held upright, so the scan frame's width is measured across the short side of the camera's picture.
	/// </remarks>
	public static class CloseFocusRules
	{
		/// <summary>
		/// The size of the smallest code the zoom is worked out for, in millimetres, such as a code on a phone's screen.
		/// </summary>
		public const double CodeSize = 50;

		/// <summary>
		/// The share of the short side of the camera's picture that the scan frame covers on the screen, roughly.
		/// </summary>
		public const double FrameShare = 0.5;

		/// <summary>
		/// The most the picture is zoomed in for close focus, on top of the zoom it starts with.
		/// </summary>
		public const double MaxExtraZoom = 2;

		/// <summary>
		/// Gets how much more to zoom in, on top of the zoom the camera starts with, so a code of <see cref="CodeSize"/>
		/// fills the scan frame no closer than the lens can focus.
		/// </summary>
		/// <param name="FieldOfView">The camera's field of view across the long side of its picture at zoom 1, in degrees.</param>
		/// <param name="ShortToLong">The short side of the camera's picture divided by its long side.</param>
		/// <param name="StartZoom">The zoom the camera starts with, 1 or more.</param>
		/// <param name="MinimumFocusDistance">The closest the lens can focus, in millimetres, or 0 or less if not known.</param>
		/// <returns>A factor from 1, no extra zoom, to <see cref="MaxExtraZoom"/>.</returns>
		public static double ExtraZoom(double FieldOfView, double ShortToLong, double StartZoom, double MinimumFocusDistance)
		{
			if (MinimumFocusDistance <= 0 || FieldOfView <= 0 || FieldOfView >= 180 || ShortToLong <= 0 || ShortToLong > 1 ||
				StartZoom < 1)
			{
				return 1;
			}

			// How far the short side of the picture reaches out to each side of the middle, per millimetre of distance.
			double HalfShortSide = Math.Tan(FieldOfView * Math.PI / 360) * ShortToLong / StartZoom;

			// The distance at which a code of the given size fills the scan frame.
			double CodeDistance = CodeSize / (2 * FrameShare * HalfShortSide);
			if (CodeDistance >= MinimumFocusDistance)
				return 1;

			return Math.Min(MaxExtraZoom, MinimumFocusDistance / CodeDistance);
		}
	}
}
