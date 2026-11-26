using System.Globalization;
using System.Text.RegularExpressions;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>
/// Checks the logo on the starting screen and the wave of colour that runs round it: the shapes and their colours, the
/// clockwise order the shapes light up in, their timing, and the still logo under reduced motion.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoWaveTests
{
	private const double tolerance = 1e-6;

	private static readonly Regex pathElement = new(@"<path d=""(?<Data>[^""]+)"" fill=""(?<Fill>#[0-9A-Fa-f]{6})""\s*/>", RegexOptions.Compiled);
	private static readonly Regex pathToken = new(@"[A-Za-z]|[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?", RegexOptions.Compiled);

	/// <summary>Lights every shape of the logo once, starting with the green shape whose edge is at the top, at 12 o'clock.</summary>
	[TestMethod]
	public void Test_01_ClockwiseOrder_EveryShapeOnceFromTheTop()
	{
		HashSet<int> Seen = new();

		Assert.AreEqual(LogoShapes.Count, LogoWave.Count);

		for (int Position = 0; Position < LogoWave.Count; Position++)
			Assert.IsTrue(Seen.Add(LogoWave.ShapeAt(Position)), "Shape " + LogoWave.ShapeAt(Position) + " is in the wave twice.");

		Assert.AreEqual(0, LogoWave.ShapeAt(0));
		Assert.AreEqual("LogoGreen", LogoShapes.ColorKey(LogoWave.ShapeAt(0)));
		StringAssert.StartsWith(LogoShapes.Data(LogoWave.ShapeAt(0)), "M250 ");
	}

	/// <summary>Goes round clockwise: seen from the logo's centre, each shape lies further round than the one before it.</summary>
	[TestMethod]
	public void Test_02_ClockwiseOrder_TurnsClockwise()
	{
		double Previous = -1;

		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			double Angle = ClockAngle(LogoShapes.Data(LogoWave.ShapeAt(Position)));

			Assert.IsTrue(Angle > Previous, "The shape at place " + Position + " is not further round than the one before it.");
			Previous = Angle;
		}

		Assert.IsTrue(Previous < 360);
	}

	/// <summary>Starts each shape 0.12 seconds after the one before it, so a shape lights while the next still waits.</summary>
	[TestMethod]
	public void Test_03_Stagger_EachShapeStartsLater()
	{
		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			double Delay = LogoWave.DelayMilliseconds(Position);

			Assert.AreEqual(Position * 120.0, Delay, tolerance);
			Assert.AreEqual(0.0, LogoWave.LevelAt(Position, Delay, false), tolerance);
			Assert.IsTrue(LogoWave.LevelAt(Position, Delay + 60, false) > 0, "Shape at place " + Position + " has not started.");

			if (Position + 1 < LogoWave.Count)
				Assert.AreEqual(0.0, LogoWave.LevelAt(Position + 1, Delay + 60, false), tolerance);
		}
	}

	/// <summary>Starts with every shape dim and a little smaller, as the design's first frame has them.</summary>
	[TestMethod]
	public void Test_04_Start_AllShapesDim()
	{
		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			(double Opacity, double Scale) State = LogoWave.StateAt(Position, 0, false);

			Assert.AreEqual(0.35, State.Opacity, tolerance);
			Assert.AreEqual(0.92, State.Scale, tolerance);
		}
	}

	/// <summary>Takes the first shape up to full colour at the middle of its 1.2 second cycle and back down by its end.</summary>
	[TestMethod]
	public void Test_05_FirstShape_ValuesThroughOneCycle()
	{
		AssertState(0, 150, 0.433955, 0.930333);
		AssertState(0, 300, 0.675, 0.96);
		AssertState(0, 600, 1, 1);
		AssertState(0, 900, 0.675, 0.96);
		AssertState(0, 1050, 0.433955, 0.930333);
		AssertState(0, 1200, 0.35, 0.92);
	}

	/// <summary>Runs a later shape's cycle after its delay, and keeps it dim before its first turn.</summary>
	[TestMethod]
	public void Test_06_LaterShape_FollowsItsDelay()
	{
		AssertState(4, 480 + 300, 0.675, 0.96);
		AssertState(4, 480 + 600, 1, 1);
		AssertState(9, 1000, 0.35, 0.92);
		AssertState(9, 1080 + 600, 1, 1);
	}

	/// <summary>Repeats the cycle for as long as the wave runs.</summary>
	[TestMethod]
	public void Test_07_Cycle_Repeats()
	{
		AssertState(0, 600 + 1200 * 50, 1, 1);
		AssertState(0, 300 + 1200 * 3, 0.675, 0.96);
		AssertState(2, 240 + 1200 * 7, 0.35, 0.92);
	}

	/// <summary>Eases in and out like CSS ease-in-out, so a shape changes slowly at the dim and the full end.</summary>
	[TestMethod]
	public void Test_08_Easing_SlowAtBothEnds()
	{
		Assert.AreEqual(0.019722, LogoWave.LevelAt(0, 60, false), 1e-5);
		Assert.AreEqual(0.980278, LogoWave.LevelAt(0, 540, false), 1e-5);
		Assert.AreEqual(0.5, LogoWave.LevelAt(0, 300, false), tolerance);
	}

	/// <summary>Shows the still logo in full colour and at full size, whatever the time, when motion is reduced.</summary>
	[TestMethod]
	public void Test_09_ReducedMotion_StillLogo()
	{
		double[] Times = [0, 60, 150, 600, 999, 1080, 12345.6];

		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			foreach (double Time in Times)
			{
				(double Opacity, double Scale) State = LogoWave.StateAt(Position, Time, true);

				Assert.AreEqual(1.0, LogoWave.LevelAt(Position, Time, true), tolerance);
				Assert.AreEqual(1.0, State.Opacity, tolerance);
				Assert.AreEqual(1.0, State.Scale, tolerance);
			}
		}
	}

	/// <summary>Refuses places, shapes and sizes that don't exist.</summary>
	[TestMethod]
	public void Test_10_OutOfRange_Throws()
	{
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.ShapeAt(-1));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.ShapeAt(LogoWave.Count));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.LevelAt(LogoWave.Count, 0, false));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(LogoShapes.Count));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.ColorKey(-1));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(0, 0));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(0, double.NaN));
	}

	/// <summary>Draws the same shapes as the app icon, in the icon's colours, which Styles.xaml holds for every theme.</summary>
	[TestMethod]
	public void Test_11_Shapes_MatchTheAppIcon()
	{
		string Folder = AppFolder();
		MatchCollection Icon = pathElement.Matches(File.ReadAllText(Path.Combine(Folder, "Resources", "AppIcon", "appiconfg.svg")));
		string Styles = File.ReadAllText(Path.Combine(Folder, "Resources", "Styles", "Styles.xaml"));

		Assert.AreEqual(LogoShapes.Count, Icon.Count);

		for (int Shape = 0; Shape < LogoShapes.Count; Shape++)
		{
			string Fill = Icon[Shape].Groups["Fill"].Value;
			string Key = LogoShapes.ColorKey(Shape);

			Assert.AreEqual(Icon[Shape].Groups["Data"].Value, LogoShapes.Data(Shape), "Shape " + Shape + " differs from the app icon.");
			Assert.AreEqual(Fill.ToUpperInvariant(), DictionaryColor(Styles, Key).ToUpperInvariant(), "Colour of shape " + Shape);
		}
	}

	/// <summary>Scales every coordinate of a shape to the size it is drawn at, and keeps its commands.</summary>
	[TestMethod]
	public void Test_12_ScaledData_ScalesEveryCoordinate()
	{
		StringAssert.StartsWith(LogoShapes.Data(0, 120), "M60 4.8C60 2.149 62.1526 -0.02 ");

		for (int Shape = 0; Shape < LogoShapes.Count; Shape++)
		{
			string[] Source = Tokens(LogoShapes.Data(Shape));
			string[] Same = Tokens(LogoShapes.Data(Shape, LogoShapes.GridSize));
			string[] Scaled = Tokens(LogoShapes.Data(Shape, 120));

			Assert.AreEqual(Source.Length, Same.Length);
			Assert.AreEqual(Source.Length, Scaled.Length);

			for (int i = 0; i < Source.Length; i++)
			{
				if (char.IsLetter(Source[i][0]))
				{
					Assert.AreEqual(Source[i], Same[i]);
					Assert.AreEqual(Source[i], Scaled[i]);
				}
				else
				{
					double Value = Number(Source[i]);

					Assert.AreEqual(Value, Number(Same[i]), 1e-4);
					Assert.AreEqual(Value * 120 / LogoShapes.GridSize, Number(Scaled[i]), 1e-4);
					Assert.IsTrue(Number(Scaled[i]) > -0.1 && Number(Scaled[i]) < 120.1, "Shape " + Shape + " leaves its square.");
				}
			}
		}
	}

	/// <summary>
	/// Keeps the mark's colours out of the light and dark theme dictionaries, which a theme change or an operator's palette
	/// replaces, so neither recolours the logo.
	/// </summary>
	[TestMethod]
	public void Test_13_LogoColours_NoThemeDefinesThem()
	{
		string Styles = Path.Combine(AppFolder(), "Resources", "Styles");
		List<string> Found = new();

		Assert.IsTrue(File.Exists(Path.Combine(Styles, "Light.xaml")), "Light.xaml is missing.");
		Assert.IsTrue(File.Exists(Path.Combine(Styles, "Dark.xaml")), "Dark.xaml is missing.");

		foreach (string Theme in Directory.EnumerateFiles(Styles, "*.xaml"))
		{
			if (string.Equals(Path.GetFileName(Theme), "Styles.xaml", StringComparison.OrdinalIgnoreCase))
				continue;

			string Text = File.ReadAllText(Theme);

			for (int Shape = 0; Shape < LogoShapes.Count; Shape++)
			{
				string Key = LogoShapes.ColorKey(Shape);
				string Name = Path.GetFileName(Theme) + ": " + Key;

				if (Text.Contains("x:Key=\"" + Key + "\"", StringComparison.Ordinal) && !Found.Contains(Name))
					Found.Add(Name);
			}
		}

		Assert.AreEqual(0, Found.Count, "Logo colours defined in a theme dictionary: " + string.Join(", ", Found));
	}

	/// <summary>
	/// Checks a shape's opacity and scale at a time.
	/// </summary>
	private static void AssertState(int Position, double Time, double Opacity, double Scale)
	{
		(double Opacity, double Scale) State = LogoWave.StateAt(Position, Time, false);

		Assert.AreEqual(Opacity, State.Opacity, 1e-5, "Opacity at place " + Position + " at " + Time + " ms");
		Assert.AreEqual(Scale, State.Scale, 1e-5, "Scale at place " + Position + " at " + Time + " ms");
	}

	/// <summary>
	/// Finds how far round a shape lies, clockwise from 12 o'clock, seen from the centre of the logo: the direction to the
	/// centre of the box around the points of its moves, lines and curves.
	/// </summary>
	private static double ClockAngle(string Data)
	{
		List<double> Xs = new();
		List<double> Ys = new();
		char Command = 'M';
		bool IsX = true;

		foreach (string Token in Tokens(Data))
		{
			if (char.IsLetter(Token[0]))
			{
				Command = Token[0];
				IsX = true;
			}
			else if (Command is 'M' or 'L' or 'C')
			{
				if (IsX)
					Xs.Add(Number(Token));
				else
					Ys.Add(Number(Token));

				IsX = !IsX;
			}
		}

		double Middle = LogoShapes.GridSize / 2;
		double CentreX = (Xs.Min() + Xs.Max()) / 2;
		double CentreY = (Ys.Min() + Ys.Max()) / 2;
		double Angle = Math.Atan2(CentreX - Middle, Middle - CentreY) * 180 / Math.PI;

		return Angle < 0 ? Angle + 360 : Angle;
	}

	/// <summary>
	/// Splits path data into its commands and numbers.
	/// </summary>
	private static string[] Tokens(string Data)
	{
		return pathToken.Matches(Data).Select(Found => Found.Value).ToArray();
	}

	/// <summary>
	/// Reads a number from path data.
	/// </summary>
	private static double Number(string Token)
	{
		return double.Parse(Token, NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Finds the colour a resource dictionary file gives a key.
	/// </summary>
	private static string DictionaryColor(string Dictionary, string Key)
	{
		Match Found = Regex.Match(Dictionary, @"<Color\s+x:Key=""" + Regex.Escape(Key) + @"""\s*>(?<Value>#[0-9A-Fa-f]{6})</Color>");

		Assert.IsTrue(Found.Success, "No colour " + Key + " in the dictionary.");
		return Found.Groups["Value"].Value;
	}

	/// <summary>
	/// Finds the app's project folder by walking up from the test output to the solution.
	/// </summary>
	private static string AppFolder()
	{
		DirectoryInfo? Folder = new(AppContext.BaseDirectory);

		while (Folder is not null && !File.Exists(Path.Combine(Folder.FullName, "NeuroAccessMaui.sln")))
			Folder = Folder.Parent;

		if (Folder is null)
			Assert.Inconclusive("The repository is not above the test output.");

		return Path.Combine(Folder!.FullName, "NeuroAccessMaui");
	}
}
