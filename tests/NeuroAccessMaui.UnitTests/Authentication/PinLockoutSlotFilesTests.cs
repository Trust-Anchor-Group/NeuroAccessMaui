using System.Text;
using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the copy of the PIN lock on the disk is kept in two fixed-size files written in place and flushed, that it reads
/// back, and that a file cut short is returned as it is.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PinLockoutSlotFilesTests
{
	/// <summary>Each slot keeps its own text, also for a new store on the same folder; an empty slot reads as nothing; the file is flushed
	/// on every write, and its folder only when the file is made.</summary>
	[TestMethod]
	public async Task Test_01_SaveAndLoad_RoundTrip()
	{
		string Folder = CreateFolder();

		try
		{
			int FileFlushes = 0;
			List<string> FolderFlushes = [];
			PinLockoutSlotFiles Files = new(Folder, "Lock", Handle => FileFlushes++, FolderFlushes.Add);

			Assert.AreEqual(2, Files.SlotCount);
			CollectionAssert.AreEqual(new string?[] { null, null }, await Files.LoadAsync());

			await Files.SaveAsync(0, "first");
			await Files.SaveAsync(1, "second");
			await Files.SaveAsync(0, "third");

			CollectionAssert.AreEqual(new string?[] { "third", "second" }, await new PinLockoutSlotFiles(Folder, "Lock").LoadAsync());
			Assert.AreEqual(3, FileFlushes, "Every write is flushed.");
			CollectionAssert.AreEqual(new[] { Folder, Folder }, FolderFlushes, "The folder is flushed once for each file made.");
		}
		finally
		{
			Directory.Delete(Folder, true);
		}
	}

	/// <summary>Every file has the same size, and a shorter text written over a longer one reads back alone.</summary>
	[TestMethod]
	public async Task Test_02_FixedSize_WrittenInPlace()
	{
		string Folder = CreateFolder();

		try
		{
			PinLockoutSlotFiles Files = new(Folder, "Lock");
			string FilePath = Path.Combine(Folder, "Lock.a");

			await Files.SaveAsync(0, new string('x', 300));
			Assert.AreEqual(1024L, new FileInfo(FilePath).Length);

			await Files.SaveAsync(0, "short");
			Assert.AreEqual(1024L, new FileInfo(FilePath).Length, "The file is written over in place.");
			Assert.AreEqual("short", (await Files.LoadAsync())[0]);
		}
		finally
		{
			Directory.Delete(Folder, true);
		}
	}

	/// <summary>A file without its end mark, as after a write cut short, is returned as it is, without trailing zeros; a file of zeros reads
	/// as nothing; text after the end mark is ignored.</summary>
	[TestMethod]
	public async Task Test_03_DamagedFile_ReturnedAsItIs()
	{
		string Folder = CreateFolder();

		try
		{
			PinLockoutSlotFiles Files = new(Folder, "Lock");
			string First = Path.Combine(Folder, "Lock.a");
			string Second = Path.Combine(Folder, "Lock.b");

			File.WriteAllBytes(First, [.. Encoding.UTF8.GetBytes("half a rec"), 0, 0, 0]);
			File.WriteAllBytes(Second, new byte[1024]);
			CollectionAssert.AreEqual(new string?[] { "half a rec", null }, await Files.LoadAsync());

			File.WriteAllBytes(First, Encoding.UTF8.GetBytes("new\nold tail"));
			Assert.AreEqual("new", (await Files.LoadAsync())[0]);
		}
		finally
		{
			Directory.Delete(Folder, true);
		}
	}

	/// <summary>A text with a line break, one too long for a slot, or a slot that does not exist, is refused, and nothing is written.</summary>
	[TestMethod]
	public async Task Test_04_BadWrite_Refused()
	{
		string Folder = CreateFolder();

		try
		{
			PinLockoutSlotFiles Files = new(Folder, "Lock");

			await Assert.ThrowsExactlyAsync<ArgumentException>(() => Files.SaveAsync(0, "two\nlines"));
			await Assert.ThrowsExactlyAsync<ArgumentException>(() => Files.SaveAsync(0, new string('x', 1024)));
			await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Files.SaveAsync(2, "x"));
			CollectionAssert.AreEqual(new string?[] { null, null }, await Files.LoadAsync(), "Nothing is written.");
		}
		finally
		{
			Directory.Delete(Folder, true);
		}
	}

	/// <summary>A missing folder is made at the first write, and the folder that holds it is flushed too.</summary>
	[TestMethod]
	public async Task Test_05_MissingFolder_MadeAndFlushed()
	{
		string Parent = CreateFolder();

		try
		{
			string Folder = Path.Combine(Parent, "Inner");
			List<string> FolderFlushes = [];
			PinLockoutSlotFiles Files = new(Folder, "Lock", null, FolderFlushes.Add);

			CollectionAssert.AreEqual(new string?[] { null, null }, await Files.LoadAsync(), "A missing folder reads as nothing.");

			await Files.SaveAsync(1, "text");

			CollectionAssert.AreEqual(new string?[] { null, "text" }, await Files.LoadAsync());
			CollectionAssert.AreEqual(new[] { Parent, Folder }, FolderFlushes);
		}
		finally
		{
			Directory.Delete(Parent, true);
		}
	}

	/// <summary>A file that can't be read counts as empty, like a damaged one, and the other slot still reads.</summary>
	[TestMethod]
	public async Task Test_06_UnreadableFile_ReadsAsEmpty()
	{
		string Folder = CreateFolder();

		try
		{
			PinLockoutSlotFiles Files = new(Folder, "Lock");
			await Files.SaveAsync(0, "first");
			await Files.SaveAsync(1, "second");

			using (FileStream Locked = new(Path.Combine(Folder, "Lock.b"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
			{
				CollectionAssert.AreEqual(new string?[] { "first", null }, await Files.LoadAsync());
			}

			CollectionAssert.AreEqual(new string?[] { "first", "second" }, await Files.LoadAsync(), "It reads again once it can.");
		}
		finally
		{
			Directory.Delete(Folder, true);
		}
	}

	/// <summary>Makes an empty folder of its own for a test.</summary>
	private static string CreateFolder()
	{
		string Folder = Path.Combine(Path.GetTempPath(), "NeuroAccessPinLockoutTests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Folder);
		return Folder;
	}
}
