using System;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The ten shapes of the Neuro-Access logo, drawn on a 500 by 500 grid, and the colour each one is filled with.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The shapes and colours are those of the app icon, <c>Resources/AppIcon/appiconfg.svg</c>, and are listed in the
	/// order that file draws them. <see cref="LogoWave"/> gives the order in which they light up.
	/// </para>
	/// <para>
	/// Only path data and resource keys are kept here, never geometries: a MAUI <c>Path</c> keeps a strong handler on the
	/// geometry it draws, so every view must make its own. The class has no MAUI dependencies, so it can be tested on its
	/// own.
	/// </para>
	/// </remarks>
	public static class LogoShapes
	{
		/// <summary>
		/// The size of the grid the shapes are drawn on.
		/// </summary>
		public const double GridSize = 500;

		/// <summary>
		/// The shapes in SVG path syntax, on the 500 grid. They use only absolute moves, lines and curves, so every number in
		/// them is a coordinate.
		/// </summary>
		private static readonly string[] data =
		[
			"M250 20C250 8.9543 258.969 -0.0831556 269.979 0.799561C302.517 3.40821 334.298 12.3703 363.498 27.2483C392.697 42.1264 418.628 62.5694 439.864 87.3601C447.05 95.7488 445.01 108.317 436.074 114.809L349.105 177.996C344.636 181.242 338.415 180.218 334.785 176.055C325.352 165.24 313.916 156.305 301.074 149.762C274.986 136.469 250 113.765 250 84.486V20Z",
			"M453.078 142.021C462.831 136.836 475.021 140.511 479.41 150.647C484.518 162.442 488.709 174.612 491.945 187.051C494.726 197.741 487.384 208.143 476.506 210.061L391.729 225.009C374.642 228.022 358.722 216.283 351.117 200.688C350.166 198.739 350.884 196.359 352.799 195.34L453.078 142.021Z",
			"M163.841 463.252C159.703 473.493 148.002 478.513 138.124 473.57C108.932 458.962 82.823 438.747 61.3228 414.014C39.8227 389.281 23.4384 360.613 13.0355 329.672C9.51532 319.203 16.1146 308.314 26.8322 305.642L89.4028 290.041C117.812 282.958 145.887 301.709 165.095 323.806C174.551 334.683 185.987 343.619 198.764 350.155C203.68 352.67 206.18 358.459 204.111 363.58L163.841 463.252Z",
			"M479.86 241.973C490.899 241.588 500.244 250.236 499.746 261.27C498.274 293.88 490.427 325.954 476.577 355.655C462.727 385.356 443.201 411.984 419.167 434.072C411.034 441.547 398.402 439.947 391.602 431.243L325.418 346.531C322.018 342.179 322.825 335.926 326.858 332.153C337.338 322.348 345.868 310.607 351.959 297.545C364.333 271.009 386.152 245.246 415.413 244.224L479.86 241.973Z",
			"M266.044 479.441C266.814 490.46 258.498 500.101 247.453 499.989C234.601 499.858 221.777 498.736 209.098 496.633C198.201 494.826 191.685 483.887 194.357 473.17L221.833 362.97C222.358 360.866 224.493 359.594 226.615 360.045C243.586 363.651 258.828 376.259 260.039 393.567L266.044 479.441Z",
			"M90.2286 84.552C82.5556 76.6064 82.729 63.8754 91.2624 56.862C101.192 48.7011 111.736 41.318 122.801 34.7785C132.31 29.1585 144.332 33.3498 149.175 43.2776L196.3 139.898C198.721 144.862 196.631 150.811 191.902 153.663C187.521 156.305 183.325 159.243 179.343 162.456C175.046 165.925 168.741 165.854 164.904 161.881L90.2286 84.552Z",
			"M178.926 31.2567C175.513 20.7516 181.249 9.38512 191.994 6.82224C193.615 6.4355 195.24 6.06498 196.869 5.71074C207.662 3.36327 217.759 11.1199 219.236 22.0664L232.545 120.672C233.874 130.524 226.897 139.449 217.383 142.332C216.194 142.692 214.924 142.048 214.54 140.866L178.926 31.2567Z",
			"M33.871 171.336C23.4914 167.558 18.0664 156.039 22.6617 145.995C28.0087 134.307 34.2492 123.049 41.3276 112.321C47.4106 103.101 60.0537 101.598 68.7578 108.398L153.469 174.582C157.821 177.982 158.551 184.245 155.551 188.882C152.771 193.177 150.288 197.657 148.118 202.29C145.776 207.292 140.078 209.992 134.888 208.103L33.871 171.336Z",
			"M21.2599 274.041C10.2748 275.195 0.349388 267.221 0.0763752 256.179C-0.241305 243.33 0.432369 230.475 2.09139 217.73C3.51714 206.777 14.2217 199.883 25.026 202.18L136.117 225.793C138.239 226.244 139.585 228.334 139.208 230.469C136.196 247.556 124.128 263.229 106.873 265.043L21.2599 274.041Z",
			"M365 449.186C370.523 458.751 367.275 471.062 357.298 475.803C345.689 481.319 333.672 485.932 321.354 489.601C310.768 492.753 300.116 485.778 297.82 474.974L279.922 390.771C276.314 373.799 287.491 357.479 302.811 349.334C304.726 348.316 307.129 348.95 308.214 350.829L365 449.186Z"
		];

		/// <summary>
		/// The resource key of each shape's colour: the mark's fixed green, blue, purple and yellow from <c>Styles.xaml</c>,
		/// the same as in the app icon. No theme or operator palette defines these keys, so the mark keeps its colours.
		/// </summary>
		private static readonly string[] colorKeys =
		[
			"LogoGreen",
			"LogoGreen",
			"LogoPurple",
			"LogoBlue",
			"LogoPurple",
			"LogoYellow",
			"LogoYellow",
			"LogoYellow",
			"LogoYellow",
			"LogoBlue"
		];

		/// <summary>
		/// The number of shapes in the logo.
		/// </summary>
		public static int Count => data.Length;

		/// <summary>
		/// Gets a shape on the 500 grid.
		/// </summary>
		/// <param name="Shape">The shape, from 0 to <see cref="Count"/> less one, in the order the app icon draws them.</param>
		/// <returns>The shape in SVG path syntax.</returns>
		public static string Data(int Shape)
		{
			CheckShape(Shape);
			return data[Shape];
		}

		/// <summary>
		/// Gets a shape scaled from the 500 grid to a square of another size, so a view can draw it at that size without a
		/// transform.
		/// </summary>
		/// <param name="Shape">The shape, from 0 to <see cref="Count"/> less one, in the order the app icon draws them.</param>
		/// <param name="Size">The width and height of the square the whole logo is drawn in.</param>
		/// <returns>The shape in SVG path syntax, with every coordinate scaled.</returns>
		public static string Data(int Shape, double Size)
		{
			CheckShape(Shape);

			if (!double.IsFinite(Size) || Size <= 0)
				throw new ArgumentOutOfRangeException(nameof(Size), Size, "The size must be a positive number.");

			return Scale(data[Shape], Size / GridSize);
		}

		/// <summary>
		/// Gets the resource key of a shape's colour.
		/// </summary>
		/// <param name="Shape">The shape, from 0 to <see cref="Count"/> less one, in the order the app icon draws them.</param>
		/// <returns>The key of a colour in the app's theme.</returns>
		public static string ColorKey(int Shape)
		{
			CheckShape(Shape);
			return colorKeys[Shape];
		}

		/// <summary>
		/// Multiplies every number in path data by a factor. Commands are kept, and numbers are written with the invariant
		/// culture and separated by spaces.
		/// </summary>
		/// <param name="PathData">Path data with only absolute moves, lines and curves.</param>
		/// <param name="Factor">The factor.</param>
		/// <returns>The scaled path data.</returns>
		private static string Scale(string PathData, double Factor)
		{
			StringBuilder Result = new(PathData.Length + 32);
			bool AfterNumber = false;
			int i = 0;

			while (i < PathData.Length)
			{
				char Character = PathData[i];

				if (char.IsLetter(Character))
				{
					Result.Append(Character);
					AfterNumber = false;
					i++;
				}
				else if (char.IsDigit(Character) || Character == '-' || Character == '+' || Character == '.')
				{
					int End = NumberEnd(PathData, i);
					double Value = double.Parse(PathData.AsSpan(i, End - i), NumberStyles.Float, CultureInfo.InvariantCulture);

					if (AfterNumber)
						Result.Append(' ');

					Result.Append((Value * Factor).ToString("0.####", CultureInfo.InvariantCulture));
					AfterNumber = true;
					i = End;
				}
				else
					i++;
			}

			return Result.ToString();
		}

		/// <summary>
		/// Finds where a number in path data ends: after an optional sign, digits with at most one decimal point, and an
		/// optional exponent. A second decimal point or a sign starts the next number.
		/// </summary>
		/// <param name="PathData">The path data.</param>
		/// <param name="Start">Where the number starts.</param>
		/// <returns>The index just after the number.</returns>
		private static int NumberEnd(string PathData, int Start)
		{
			int i = Start;

			if (i < PathData.Length && (PathData[i] == '-' || PathData[i] == '+'))
				i++;

			bool HasPoint = false;

			while (i < PathData.Length && (char.IsDigit(PathData[i]) || (PathData[i] == '.' && !HasPoint)))
			{
				if (PathData[i] == '.')
					HasPoint = true;

				i++;
			}

			if (i < PathData.Length && (PathData[i] == 'e' || PathData[i] == 'E'))
			{
				int j = i + 1;

				if (j < PathData.Length && (PathData[j] == '-' || PathData[j] == '+'))
					j++;

				if (j < PathData.Length && char.IsDigit(PathData[j]))
				{
					while (j < PathData.Length && char.IsDigit(PathData[j]))
						j++;

					i = j;
				}
			}

			return i;
		}

		/// <summary>
		/// Throws when a shape number is out of range.
		/// </summary>
		/// <param name="Shape">The shape number.</param>
		private static void CheckShape(int Shape)
		{
			if (Shape < 0 || Shape >= data.Length)
				throw new ArgumentOutOfRangeException(nameof(Shape), Shape, "There is no such shape in the logo.");
		}
	}
}
