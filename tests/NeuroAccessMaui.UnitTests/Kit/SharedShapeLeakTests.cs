using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>
/// Guards against shared shape objects that keep pages alive. A MAUI <c>Path</c> keeps a strong handler on the geometry it
/// draws, and a <c>Border</c> on its dash array, so one geometry or dash array shared by the whole app keeps every view that
/// used it, with its page and all its native views, alive. After a few dozen pages the app then runs out of Java references
/// and stops responding. Removed pages also have their handlers disconnected, so their native views are let go even when
/// something else still holds them.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class SharedShapeLeakTests
{
	private static readonly Regex sharedGeometryField = new(@"static\s+readonly\s+(Path)?Geometry\s+\w+\s*=", RegexOptions.Compiled);
	private static readonly Regex geometryProperty = new(@"BindableProperty\.Create\((?<Args>[^;]*?typeof\(Geometry\)[^;]*?)\);", RegexOptions.Compiled | RegexOptions.Singleline);
	private static readonly Regex dashArraySetter = new(@"<Setter\s+Property=""StrokeDashArray""", RegexOptions.Compiled);

	// The PIN sheet belongs to the frozen sign-in code and keeps its four icons until that code is opened again.
	private static readonly string[] knownSharedGeometries = [Path.Combine("UI", "Popups", "Password", "CheckPasswordViewModel.cs")];

	/// <summary>No class keeps a geometry in a static field; icons are made new for every view that draws them.</summary>
	[TestMethod]
	public void Test_01_NoSharedGeometryFields()
	{
		List<string> Found = new();

		foreach (string File in AppFiles("*.cs"))
		{
			string Text = System.IO.File.ReadAllText(File);
			if (sharedGeometryField.IsMatch(Text) && !knownSharedGeometries.Contains(Relative(File)))
				Found.Add(Relative(File));
		}

		Assert.AreEqual(0, Found.Count, "Shared static geometries in: " + string.Join(", ", Found));
	}

	/// <summary>A geometry property's default is created for each control, not one shared geometry for all of them.</summary>
	[TestMethod]
	public void Test_02_GeometryDefaultsAreCreatedPerControl()
	{
		List<string> Found = new();

		foreach (string File in AppFiles("*.cs"))
		{
			foreach (Match Property in geometryProperty.Matches(System.IO.File.ReadAllText(File)))
			{
				string Args = Property.Groups["Args"].Value;
				bool UsesSharedIcon = Args.Contains("KitIcons.", StringComparison.Ordinal) || Args.Contains("Geometries.", StringComparison.Ordinal);
				if (UsesSharedIcon && !Args.Contains("defaultValueCreator:", StringComparison.Ordinal))
					Found.Add(Relative(File));
			}
		}

		Assert.AreEqual(0, Found.Count, "Shared geometry defaults in: " + string.Join(", ", Found));
	}

	/// <summary>No style sets a dash array, since a style's value is one collection shared by every view using it.</summary>
	[TestMethod]
	public void Test_03_NoSharedDashArrayInStyles()
	{
		List<string> Found = new();

		foreach (string File in AppFiles("*.xaml"))
		{
			string Text = System.IO.File.ReadAllText(File);
			foreach (Match Setter in dashArraySetter.Matches(Text))
			{
				if (IsInsideStyle(Text, Setter.Index))
					Found.Add(Relative(File));
			}
		}

		Assert.AreEqual(0, Found.Count, "Shared dash arrays in styles in: " + string.Join(", ", Found));
	}

	/// <summary>Every page the navigation service removes also has its handlers disconnected.</summary>
	[TestMethod]
	public void Test_04_RemovedPagesReleaseNativeViews()
	{
		string Text = System.IO.File.ReadAllText(Path.Combine(AppFolder(), "Services", "UI", "NavigationService.cs"));
		int Disposed = Regex.Matches(Text, @"await removed\.OnDisposeAsync\(\);").Count;
		int Released = Regex.Matches(Text, @"ReleaseNativeViews\(removed\);").Count;

		Assert.IsTrue(Disposed > 0, "No page cleanup found.");
		Assert.AreEqual(Disposed, Released, "Every removed page must have its native views released.");
		StringAssert.Contains(Text, "DisconnectHandlers()");
	}

	/// <summary>
	/// Tells if a setter sits inside a style, whose value every view using the style shares. A setter in a template's own
	/// trigger gives each view its own value.
	/// </summary>
	private static bool IsInsideStyle(string Text, int Index)
	{
		int Opened = Text.LastIndexOf("<Style", Index, StringComparison.Ordinal);
		int Closed = Text.LastIndexOf("</Style>", Index, StringComparison.Ordinal);
		return Opened > Closed;
	}

	/// <summary>
	/// Lists the app's source files of one kind, leaving out build output.
	/// </summary>
	private static IEnumerable<string> AppFiles(string Pattern)
	{
		string Root = AppFolder();
		string Bin = Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar;
		string Obj = Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar;

		return Directory.EnumerateFiles(Root, Pattern, SearchOption.AllDirectories)
			.Where(File => !File.Contains(Bin, StringComparison.OrdinalIgnoreCase) && !File.Contains(Obj, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// Finds the app's project folder by walking up from the test output to the solution.
	/// </summary>
	private static string AppFolder()
	{
		DirectoryInfo? Folder = new(AppContext.BaseDirectory);

		while (Folder is not null && !System.IO.File.Exists(Path.Combine(Folder.FullName, "NeuroAccessMaui.sln")))
			Folder = Folder.Parent;

		if (Folder is null)
			Assert.Inconclusive("The repository is not above the test output.");

		return Path.Combine(Folder!.FullName, "NeuroAccessMaui");
	}

	/// <summary>
	/// Gives a file's path inside the app folder, for messages.
	/// </summary>
	private static string Relative(string File)
	{
		return Path.GetRelativePath(AppFolder(), File);
	}
}
