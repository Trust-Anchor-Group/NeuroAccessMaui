using System.Globalization;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>
/// Checks what a number field, such as a contract's number parameter, holds: the number its text reads as, or none, so
/// what the field shows, what is read and what is confirmed are always the same.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class NumberFieldTests
{
	private static readonly CultureInfo unitedStates = CultureInfo.GetCultureInfo("en-US");
	private static readonly CultureInfo sweden = CultureInfo.GetCultureInfo("sv-SE");

	/// <summary>Refuses text that doesn't read as a number, and gives no number for it.</summary>
	[TestMethod]
	public void Test_01_RefusedText_NoNumber()
	{
		foreach (string Text in new[] { "1,25", "1.250,50", "0,250", "12 EUR" })
		{
			NumberReading Reading = NumberField.Read(Text, unitedStates);

			Assert.IsTrue(NumberField.IsRefused(Reading), Text);
			Assert.IsNull(NumberField.ValueOf(Reading), Text);
		}

		Assert.IsTrue(NumberField.IsRefused(NumberField.Read("1.5", sweden)));
	}

	/// <summary>
	/// Doesn't keep the last number that read: typing "1" and then ",25" with a point as decimal separator leaves no number,
	/// not 1.
	/// </summary>
	[TestMethod]
	public void Test_02_TypingOnFromValidNumber_NumberCleared()
	{
		Assert.AreEqual(1m, NumberField.ValueOf(NumberField.Read("1", unitedStates)));
		Assert.IsNull(NumberField.ValueOf(NumberField.Read("1,", unitedStates)));
		Assert.IsNull(NumberField.ValueOf(NumberField.Read("1,25", unitedStates)));
		Assert.AreEqual(1.25m, NumberField.ValueOf(NumberField.Read("1.25", unitedStates)));
	}

	/// <summary>Gives no number for an empty field, without refusing it.</summary>
	[TestMethod]
	public void Test_03_EmptyText_NotRefused()
	{
		foreach (string? Text in new[] { null, string.Empty, "  " })
		{
			NumberReading Reading = NumberField.Read(Text, unitedStates);

			Assert.IsFalse(NumberField.IsRefused(Reading));
			Assert.IsNull(NumberField.ValueOf(Reading));
		}
	}

	/// <summary>Reads negative numbers and numbers grouped as the culture groups them.</summary>
	[TestMethod]
	public void Test_04_SignsAndGroups()
	{
		Assert.AreEqual(-12.5m, NumberField.ValueOf(NumberField.Read("-12.5", unitedStates)));
		Assert.AreEqual(1250.5m, NumberField.ValueOf(NumberField.Read("1,250.5", unitedStates)));
		Assert.AreEqual(1250.5m, NumberField.ValueOf(NumberField.Read("1 250,5", sweden)));
		Assert.AreEqual(-12.5m, NumberField.ValueOf(NumberField.Read("-12,5", sweden)));
	}

	/// <summary>Writes a number so it reads back as the same number, in every culture and in the app's combined culture.</summary>
	[TestMethod]
	public void Test_05_WriteReadsBack()
	{
		CultureInfo SwedishWithUsNumbers = AppCultureBuilder.Build(CultureInfo.GetCultureInfo("sv"), unitedStates);

		foreach (CultureInfo Culture in new[] { unitedStates, sweden, CultureInfo.GetCultureInfo("pt-BR"), CultureInfo.GetCultureInfo("en-IN"), SwedishWithUsNumbers })
		{
			foreach (decimal Value in new[] { 0m, 12.5m, 1250.50m, 1000000m, -1250.125m })
			{
				string Text = NumberField.Write(Value, Culture);
				NumberReading Reading = NumberField.Read(Text, Culture);

				Assert.IsFalse(NumberField.IsRefused(Reading), Culture.Name + ": " + Text);
				Assert.AreEqual(Value, NumberField.ValueOf(Reading), Culture.Name + ": " + Text);
			}
		}
	}

	/// <summary>Writes no number as an empty field.</summary>
	[TestMethod]
	public void Test_06_NoNumber_EmptyText()
	{
		Assert.AreEqual(string.Empty, NumberField.Write(null, unitedStates));
	}
}
