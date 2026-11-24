using System.Diagnostics;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks the guard around a form field's regular expression: whole-value matching as the form parser does it, and "can't
/// check" for a pattern that doesn't compile or a check that runs out of time, so a pattern never hangs the page.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormPatternCheckTests
{
	/// <summary>Matches only when the first match covers the whole value.</summary>
	[TestMethod]
	public void Test_01_WholeValueMatches()
	{
		FormPatternCheck Check = new("^[0-9a-fA-F]{6}$");

		Assert.IsTrue(Check.IsUsable);
		Assert.AreEqual(FormPatternResult.Match, Check.Check("FFB347"));
		Assert.AreEqual(FormPatternResult.NoMatch, Check.Check("FFB34"));
		Assert.AreEqual(FormPatternResult.NoMatch, Check.Check("#FFB347"));

		FormPatternCheck Loose = new("[0-9]+");
		Assert.AreEqual(FormPatternResult.Match, Loose.Check("123"));
		Assert.AreEqual(FormPatternResult.NoMatch, Loose.Check("123abc"));
		Assert.AreEqual(FormPatternResult.NoMatch, Loose.Check("abc123"));
	}

	/// <summary>Counts a pattern that doesn't compile as one that can't check anything.</summary>
	[TestMethod]
	public void Test_02_BadPattern_CannotCheck()
	{
		FormPatternCheck Check = new("([a-");

		Assert.IsFalse(Check.IsUsable);
		Assert.AreEqual(FormPatternResult.CannotCheck, Check.Check("a"));
		Assert.AreEqual(FormPatternResult.CannotCheck, Check.CheckAll(["a", "b"]));
	}

	/// <summary>Stops a check that runs out of time and counts the value as one that can't be checked, well before a
	/// catastrophic pattern would finish.</summary>
	[TestMethod]
	public void Test_03_SlowPattern_TimesOut()
	{
		FormPatternCheck Check = new("^(.*a){25}$", TimeSpan.FromMilliseconds(50));
		string Value = new string('a', 60) + "b";

		Stopwatch Watch = Stopwatch.StartNew();
		FormPatternResult Result = Check.Check(Value);
		Watch.Stop();

		Assert.AreEqual(FormPatternResult.CannotCheck, Result);
		Assert.IsTrue(Watch.Elapsed < TimeSpan.FromSeconds(5), "The check took " + Watch.Elapsed.ToString());
	}

	/// <summary>Combines several values: any that can't be checked wins, then any that doesn't match.</summary>
	[TestMethod]
	public void Test_04_CheckAll()
	{
		FormPatternCheck Check = new("^[a-z]+$");

		Assert.AreEqual(FormPatternResult.Match, Check.CheckAll([]));
		Assert.AreEqual(FormPatternResult.Match, Check.CheckAll(["abc", "def"]));
		Assert.AreEqual(FormPatternResult.NoMatch, Check.CheckAll(["abc", "DEF"]));
	}

	/// <summary>Uses a time limit of 100 milliseconds by default.</summary>
	[TestMethod]
	public void Test_05_DefaultTimeout()
	{
		Assert.AreEqual(TimeSpan.FromMilliseconds(100), FormPatternCheck.DefaultTimeout);
	}
}
