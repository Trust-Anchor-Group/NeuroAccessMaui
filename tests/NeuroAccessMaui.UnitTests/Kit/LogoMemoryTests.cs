using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks how many logos are kept, and how long an address whose logo couldn't be loaded is left alone.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoMemoryTests
{
	/// <summary>Gives back a logo it remembers, and nothing for an address it doesn't know.</summary>
	[TestMethod]
	public void Test_01_Remember_TryGet()
	{
		LogoMemory Memory = new(4, 100);
		LogoImage Logo = NewLogo(10);

		Memory.Remember("https://a", Logo);

		Assert.IsTrue(Memory.TryGet("https://a", out LogoImage? Known));
		Assert.AreSame(Logo, Known);
		Assert.IsFalse(Memory.TryGet("https://b", out _));
	}

	/// <summary>Forgets the logo remembered longest when there are too many.</summary>
	[TestMethod]
	public void Test_02_CountLimit_ForgetsOldest()
	{
		LogoMemory Memory = new(2, 100);

		Memory.Remember("https://a", NewLogo(1));
		Memory.Remember("https://b", NewLogo(1));
		Memory.Remember("https://c", NewLogo(1));

		Assert.AreEqual(2, Memory.Count);
		Assert.IsFalse(Memory.TryGet("https://a", out _));
		Assert.IsTrue(Memory.TryGet("https://b", out _));
		Assert.IsTrue(Memory.TryGet("https://c", out _));
	}

	/// <summary>Forgets the logos remembered longest when their bytes pass the limit.</summary>
	[TestMethod]
	public void Test_03_ByteLimit_ForgetsOldest()
	{
		LogoMemory Memory = new(10, 10);

		Memory.Remember("https://a", NewLogo(6));
		Memory.Remember("https://b", NewLogo(6));

		Assert.AreEqual(1, Memory.Count);
		Assert.AreEqual(6, Memory.Bytes);
		Assert.IsTrue(Memory.TryGet("https://b", out _));
	}

	/// <summary>Doesn't keep a logo larger than the byte limit, and keeps the others.</summary>
	[TestMethod]
	public void Test_04_TooLarge_NotKept()
	{
		LogoMemory Memory = new(10, 10);

		Memory.Remember("https://a", NewLogo(4));
		Memory.Remember("https://big", NewLogo(11));

		Assert.IsFalse(Memory.TryGet("https://big", out _));
		Assert.IsTrue(Memory.TryGet("https://a", out _));
		Assert.AreEqual(4, Memory.Bytes);
	}

	/// <summary>Replaces the logo of an address it already remembers, counting its bytes once.</summary>
	[TestMethod]
	public void Test_05_SameAddress_Replaced()
	{
		LogoMemory Memory = new(10, 100);
		LogoImage Newer = NewLogo(3);

		Memory.Remember("https://a", NewLogo(8));
		Memory.Remember("https://a", Newer);

		Assert.AreEqual(1, Memory.Count);
		Assert.AreEqual(3, Memory.Bytes);
		Assert.IsTrue(Memory.TryGet("https://a", out LogoImage? Known));
		Assert.AreSame(Newer, Known);
	}

	/// <summary>Leaves an address whose logo couldn't be loaded alone for the failure time, and then lets it be tried again.</summary>
	[TestMethod]
	public void Test_06_Failure_RememberedForAWhile()
	{
		LogoMemory Memory = new(10, 100);
		DateTime Start = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

		Memory.RememberFailure("https://broken", Start, TimeSpan.FromMinutes(10));

		Assert.IsTrue(Memory.HasFailedRecently("https://broken", Start.AddMinutes(9)));
		Assert.IsFalse(Memory.HasFailedRecently("https://other", Start.AddMinutes(1)));
		Assert.IsFalse(Memory.HasFailedRecently("https://broken", Start.AddMinutes(10)));
		Assert.IsFalse(Memory.HasFailedRecently("https://broken", Start.AddMinutes(11)));
	}

	/// <summary>Forgets an address's failure once its logo has loaded.</summary>
	[TestMethod]
	public void Test_07_Success_ClearsFailure()
	{
		LogoMemory Memory = new(10, 100);
		DateTime Start = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

		Memory.RememberFailure("https://a", Start, TimeSpan.FromMinutes(10));
		Memory.Remember("https://a", NewLogo(2));

		Assert.IsFalse(Memory.HasFailedRecently("https://a", Start.AddMinutes(1)));
	}

	/// <summary>Leaves an address alone only briefly after a failure that may pass, such as a timeout.</summary>
	[TestMethod]
	public void Test_08_PassingFailure_ShortWait()
	{
		LogoMemory Memory = new(10, 100);
		DateTime Start = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

		Memory.RememberFailure("https://slow", Start, LogoLimits.PassingFailureWait);
		Memory.RememberFailure("https://missing", Start, LogoLimits.LastingFailureWait);

		Assert.IsTrue(Memory.HasFailedRecently("https://slow", Start.AddSeconds(20)));
		Assert.IsFalse(Memory.HasFailedRecently("https://slow", Start.AddSeconds(31)));
		Assert.IsTrue(Memory.HasFailedRecently("https://missing", Start.AddSeconds(31)));
		Assert.IsTrue(Memory.HasFailedRecently("https://missing", Start.AddMinutes(9)));
	}

	/// <summary>Makes a logo with a number of bytes.</summary>
	private static LogoImage NewLogo(int Bytes)
	{
		return new LogoImage(new byte[Bytes], 1, 1, LogoPlate.Light);
	}
}
