using System.Collections.Generic;

namespace NeuroAccessMaui.Camera
{
	/// <summary>
	/// Chooses the dimensions of a still photo from the dimensions a camera supports.
	/// </summary>
	public static class PhotoDimensionRules
	{
		/// <summary>
		/// Gets the number of pixels of a photo resolution, or 0 when a side is not positive.
		/// </summary>
		/// <param name="Width">The width, in pixels.</param>
		/// <param name="Height">The height, in pixels.</param>
		/// <returns>The number of pixels.</returns>
		public static long PixelCount(double Width, double Height)
		{
			if (Width <= 0 || Height <= 0)
				return 0;

			return (long)Width * (long)Height;
		}

		/// <summary>
		/// Chooses the largest supported dimensions with at most <paramref name="MaxPixels"/> pixels. When none is that
		/// small, the smallest supported dimensions are chosen, so a photo can always be taken.
		/// </summary>
		/// <param name="Supported">The dimensions the camera supports, as width and height in pixels.</param>
		/// <param name="MaxPixels">The largest number of pixels wanted.</param>
		/// <returns>The index of the chosen dimensions in <paramref name="Supported"/>, or -1 when it holds no usable
		/// dimensions.</returns>
		public static int ChooseIndex(IReadOnlyList<(int Width, int Height)> Supported, long MaxPixels)
		{
			int BestFitting = -1;
			long BestFittingPixels = 0;
			int Smallest = -1;
			long SmallestPixels = long.MaxValue;

			for (int i = 0; i < Supported.Count; i++)
			{
				long Pixels = PixelCount(Supported[i].Width, Supported[i].Height);
				if (Pixels <= 0)
					continue;

				if (Pixels <= MaxPixels && Pixels > BestFittingPixels)
				{
					BestFitting = i;
					BestFittingPixels = Pixels;
				}

				if (Pixels < SmallestPixels)
				{
					Smallest = i;
					SmallestPixels = Pixels;
				}
			}

			return BestFitting >= 0 ? BestFitting : Smallest;
		}
	}
}
