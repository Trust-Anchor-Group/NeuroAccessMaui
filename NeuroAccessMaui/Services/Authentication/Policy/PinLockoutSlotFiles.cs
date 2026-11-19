using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps the copy of the record of wrong PINs that is on the disk itself, in two small files that are written in turn. A
	/// write that a crash or a power loss cuts short can only damage the file being written; the other one still holds the
	/// record stored before.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Each file has a fixed size and is written over in place, so a write never needs new room on the disk and never leaves an
	/// empty file behind. The text ends with a line break; the rest of the file is zeros.
	/// </para>
	/// <para>
	/// A file is opened with <see cref="FileOptions.WriteThrough"/>, which .NET turns into O_SYNC on Android and iOS, and
	/// flushed with <see cref="FileStream.Flush(bool)"/>, which calls fsync there. On iOS, .NET 10 calls only fsync, which can
	/// leave the data in the drive's cache, so the phone's own flush follows (see the flush delegates of the constructor). When
	/// a file is made, its folder is flushed too, since an fsync of a new file does not by itself put its name in the folder
	/// on the disk, and .NET cannot open a folder as a file.
	/// </para>
	/// </remarks>
	public sealed class PinLockoutSlotFiles : IPinLockoutDurableStore
	{
		/// <summary>
		/// The size of each file, in bytes. A sealed record takes well under half of it.
		/// </summary>
		private const int slotSize = 1024;

		/// <summary>
		/// Ends the text in a file.
		/// </summary>
		private const byte endOfText = (byte)'\n';

		private readonly string folder;
		private readonly string[] paths;
		private readonly Action<SafeFileHandle>? flushToDevice;
		private readonly Action<string>? flushFolder;

		/// <summary>
		/// Creates the store.
		/// </summary>
		/// <param name="Folder">The folder that holds the files.</param>
		/// <param name="Name">The start of the files' names.</param>
		/// <param name="FlushToDevice">Flushes an open file further than fsync, where the phone needs that, or null.</param>
		/// <param name="FlushFolder">Flushes a folder after a file was made in it, so the new file's name is on the disk, or
		/// null.</param>
		public PinLockoutSlotFiles(string Folder, string Name, Action<SafeFileHandle>? FlushToDevice = null,
			Action<string>? FlushFolder = null)
		{
			this.folder = Folder;
			this.paths = [Path.Combine(Folder, Name + ".a"), Path.Combine(Folder, Name + ".b")];
			this.flushToDevice = FlushToDevice;
			this.flushFolder = FlushFolder;
		}

		/// <inheritdoc/>
		public int SlotCount => this.paths.Length;

		/// <inheritdoc/>
		public Task<string?[]> LoadAsync()
		{
			return Task.Run(() => this.Load());
		}

		/// <inheritdoc/>
		public Task SaveAsync(int Slot, string Text)
		{
			return Task.Run(() => this.Save(Slot, Text));
		}

		/// <summary>
		/// Reads every file.
		/// </summary>
		/// <returns>The text in each file, or null for a file that is missing or holds nothing.</returns>
		private string?[] Load()
		{
			string?[] Texts = new string?[this.paths.Length];

			for (int i = 0; i < this.paths.Length; i++)
				Texts[i] = ReadSlot(this.paths[i]);

			return Texts;
		}

		/// <summary>
		/// Writes a file in place, and flushes it, and its folder when the file is new, to the disk.
		/// </summary>
		/// <param name="Slot">The slot.</param>
		/// <param name="Text">The text.</param>
		private void Save(int Slot, string Text)
		{
			if (Slot < 0 || Slot >= this.paths.Length)
				throw new ArgumentOutOfRangeException(nameof(Slot));

			if (Text.Contains((char)endOfText, StringComparison.Ordinal))
				throw new ArgumentException("The text cannot hold a line break.", nameof(Text));

			byte[] Content = Encoding.UTF8.GetBytes(Text);
			if (Content.Length >= slotSize)
				throw new ArgumentException("The text is too long for a slot.", nameof(Text));

			byte[] Block = new byte[slotSize];
			Content.CopyTo(Block, 0);
			Block[Content.Length] = endOfText;

			this.EnsureFolder();

			string FilePath = this.paths[Slot];
			bool IsNew = !File.Exists(FilePath);

			FileStreamOptions Options = new()
			{
				Mode = FileMode.OpenOrCreate,
				Access = FileAccess.Write,
				Share = FileShare.None,
				Options = FileOptions.WriteThrough,
				BufferSize = 0
			};

			using (FileStream Stream = new(FilePath, Options))
			{
				Stream.Write(Block, 0, Block.Length);
				Stream.Flush(true);
				this.flushToDevice?.Invoke(Stream.SafeFileHandle);
			}

			if (IsNew)
				this.flushFolder?.Invoke(this.folder);
		}

		/// <summary>
		/// Makes the folder if it is missing, and flushes the folder that holds it.
		/// </summary>
		private void EnsureFolder()
		{
			if (Directory.Exists(this.folder))
				return;

			Directory.CreateDirectory(this.folder);

			string? Parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(this.folder));
			if (!string.IsNullOrEmpty(Parent))
				this.flushFolder?.Invoke(Parent);
		}

		/// <summary>
		/// Reads one file.
		/// </summary>
		/// <param name="FilePath">The file.</param>
		/// <returns>The text up to the line break, or all of it, without trailing zeros, when there is no line break, as after a
		/// write that was cut short. Null when the file is missing, can't be read, or holds nothing.</returns>
		/// <remarks>
		/// A file that can't be read counts as empty, like a damaged one: the copy that is left must still be at least as new as
		/// the note, so this gives back no tries as long as the note of the last save is stored. A later save writes the file
		/// again when it can; a file that can be neither read nor written keeps every save failing, so the app stays locked.
		/// </remarks>
		private static string? ReadSlot(string FilePath)
		{
			byte[] Content;

			try
			{
				Content = File.ReadAllBytes(FilePath);
			}
			catch (FileNotFoundException)
			{
				return null;
			}
			catch (DirectoryNotFoundException)
			{
				return null;
			}
			catch (IOException)
			{
				return null;
			}
			catch (UnauthorizedAccessException)
			{
				return null;
			}

			int Length = Array.IndexOf(Content, endOfText);
			if (Length < 0)
			{
				Length = Content.Length;

				while (Length > 0 && Content[Length - 1] == 0)
					Length--;
			}

			return Length == 0 ? null : Encoding.UTF8.GetString(Content, 0, Length);
		}
	}
}
