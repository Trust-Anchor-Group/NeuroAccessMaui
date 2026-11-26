using System;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The timing of the wave of colour that runs round the logo while the app starts. Each shape fades up from a dim,
	/// slightly smaller state to full colour at full size and back, and each starts a little after the one before it,
	/// clockwise from the top.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A shape's cycle has two halves, up and down, each eased in and out like the CSS <c>ease-in-out</c> timing function.
	/// Before its first turn a shape waits in the dim state. With reduced motion every shape stays in full colour at full
	/// size, which is the still logo.
	/// </para>
	/// <para>
	/// The class has no MAUI dependencies, so it can be tested on its own. <see cref="LogoLoader"/> draws the wave.
	/// </para>
	/// </remarks>
	public static class LogoWave
	{
		/// <summary>
		/// How long one shape takes to light up and fade again, in milliseconds.
		/// </summary>
		public const double CycleMilliseconds = 1200;

		/// <summary>
		/// How much later each shape starts than the one before it, clockwise, in milliseconds.
		/// </summary>
		public const double StaggerMilliseconds = 120;

		/// <summary>
		/// The opacity of a shape at the dim end of its cycle.
		/// </summary>
		public const double DimOpacity = 0.35;

		/// <summary>
		/// The scale of a shape at the dim end of its cycle, around the centre of the logo.
		/// </summary>
		public const double DimScale = 0.92;

		/// <summary>
		/// The opacity of a shape at full colour, and of the still logo.
		/// </summary>
		public const double FullOpacity = 1;

		/// <summary>
		/// The scale of a shape at full colour, and of the still logo.
		/// </summary>
		public const double FullScale = 1;

		/// <summary>
		/// The across coordinate of the first control point of the CSS <c>ease-in-out</c> curve,
		/// cubic-bezier(0.42, 0, 0.58, 1).
		/// </summary>
		private const double easeStartX = 0.42;

		/// <summary>
		/// The across coordinate of the second control point of the CSS <c>ease-in-out</c> curve.
		/// </summary>
		private const double easeEndX = 0.58;

		/// <summary>
		/// How many halvings are used to find the point on the easing curve: enough for an error below one ten-millionth.
		/// </summary>
		private const int easeSteps = 24;

		/// <summary>
		/// The shapes of <see cref="LogoShapes"/> in the order they light up: clockwise from the green shape at the top,
		/// through the blue and purple shapes, to the yellow ones on the left.
		/// </summary>
		private static readonly int[] clockwiseOrder = [0, 1, 3, 9, 4, 2, 8, 7, 5, 6];

		/// <summary>
		/// The number of shapes in the wave.
		/// </summary>
		public static int Count => clockwiseOrder.Length;

		/// <summary>
		/// Gets the shape at a place in the wave.
		/// </summary>
		/// <param name="Position">The place, where 0 is the first shape to light up, at the top, and later places follow
		/// clockwise.</param>
		/// <returns>The shape's number in <see cref="LogoShapes"/>.</returns>
		public static int ShapeAt(int Position)
		{
			CheckPosition(Position);
			return clockwiseOrder[Position];
		}

		/// <summary>
		/// Gets how long a shape waits before its first turn.
		/// </summary>
		/// <param name="Position">The shape's place in the wave.</param>
		/// <returns>The delay, in milliseconds.</returns>
		public static double DelayMilliseconds(int Position)
		{
			CheckPosition(Position);
			return Position * StaggerMilliseconds;
		}

		/// <summary>
		/// Gets how far a shape is lit at a time since the wave started.
		/// </summary>
		/// <param name="Position">The shape's place in the wave.</param>
		/// <param name="ElapsedMilliseconds">The time since the wave started, in milliseconds.</param>
		/// <param name="ReduceMotion">If motion is reduced, which gives the still logo.</param>
		/// <returns>0 for the dim state, 1 for full colour, and values between while the shape fades.</returns>
		public static double LevelAt(int Position, double ElapsedMilliseconds, bool ReduceMotion)
		{
			double Delay = DelayMilliseconds(Position);

			if (ReduceMotion)
				return 1;

			double Local = ElapsedMilliseconds - Delay;
			if (!double.IsFinite(Local) || Local <= 0)
				return 0;

			double Phase = Local % CycleMilliseconds / CycleMilliseconds;

			// The cycle rises over its first half and falls over its second. The curve is symmetric, so the fall is the rise
			// run backwards.
			return Phase < 0.5 ? EaseInOut(Phase * 2) : EaseInOut((1 - Phase) * 2);
		}

		/// <summary>
		/// Gets a shape's opacity and its scale, around the centre of the logo, at a time since the wave started. Both come
		/// from the one level <see cref="LevelAt"/> gives, so each shape is worked out once a frame.
		/// </summary>
		/// <param name="Position">The shape's place in the wave.</param>
		/// <param name="ElapsedMilliseconds">The time since the wave started, in milliseconds.</param>
		/// <param name="ReduceMotion">If motion is reduced, which gives the still logo.</param>
		/// <returns>The opacity, from <see cref="DimOpacity"/> to <see cref="FullOpacity"/>, and the scale, from
		/// <see cref="DimScale"/> to <see cref="FullScale"/>.</returns>
		public static (double Opacity, double Scale) StateAt(int Position, double ElapsedMilliseconds, bool ReduceMotion)
		{
			double Level = LevelAt(Position, ElapsedMilliseconds, ReduceMotion);

			return (DimOpacity + (FullOpacity - DimOpacity) * Level, DimScale + (FullScale - DimScale) * Level);
		}

		/// <summary>
		/// Eases a value in and out like CSS <c>ease-in-out</c>: the curve's point at a given progress is found by halving,
		/// and its height is returned.
		/// </summary>
		/// <param name="Progress">The progress, from 0 to 1.</param>
		/// <returns>The eased value, from 0 to 1.</returns>
		private static double EaseInOut(double Progress)
		{
			if (Progress <= 0)
				return 0;

			if (Progress >= 1)
				return 1;

			double Low = 0;
			double High = 1;
			double Point = Progress;

			for (int i = 0; i < easeSteps; i++)
			{
				Point = (Low + High) / 2;

				if (Bezier(Point, easeStartX, easeEndX) < Progress)
					Low = Point;
				else
					High = Point;
			}

			return Bezier(Point, 0, 1);
		}

		/// <summary>
		/// Gets one coordinate of a cubic Bézier curve that starts at 0 and ends at 1.
		/// </summary>
		/// <param name="Point">Where on the curve, from 0 to 1.</param>
		/// <param name="First">The first control point's coordinate.</param>
		/// <param name="Second">The second control point's coordinate.</param>
		/// <returns>The coordinate.</returns>
		private static double Bezier(double Point, double First, double Second)
		{
			double Rest = 1 - Point;
			return 3 * Rest * Rest * Point * First + 3 * Rest * Point * Point * Second + Point * Point * Point;
		}

		/// <summary>
		/// Throws when a place in the wave is out of range.
		/// </summary>
		/// <param name="Position">The place.</param>
		private static void CheckPosition(int Position)
		{
			if (Position < 0 || Position >= clockwiseOrder.Length)
				throw new ArgumentOutOfRangeException(nameof(Position), Position, "There is no such place in the wave.");
		}
	}
}
