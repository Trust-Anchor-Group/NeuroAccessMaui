#if ANDROID || IOS || MACCATALYST
using System.Runtime.InteropServices;
#endif
using Microsoft.Win32.SafeHandles;

namespace NeuroAccessMaui.Services.Authentication
{
	/// <summary>
	/// Flushes a written file, and the folder a file was made in, to the phone's storage, beyond what
	/// <see cref="System.IO.FileStream.Flush(bool)"/> does, so the copy of the PIN lock on the disk survives a power loss.
	/// </summary>
	/// <remarks>
	/// <para>
	/// On Android, <see cref="System.IO.FileStream.Flush(bool)"/> calls fsync on the file, which Linux carries through to the
	/// storage. Linux only puts the name of a new file on the disk when its folder is flushed too, and .NET cannot open a
	/// folder as a file, so the folder is opened and flushed with fsync here.
	/// </para>
	/// <para>
	/// On iOS, .NET 10 also calls only fsync, which hands the data to the storage but may leave it in the storage's cache;
	/// .NET asks for F_FULLFSYNC, which empties that cache, on macOS only. Here the file and the folder get F_FULLFSYNC, and
	/// fsync where F_FULLFSYNC is refused.
	/// </para>
	/// <para>
	/// Elsewhere, as on Windows, where the flush of the file reaches the storage already, nothing more is done. Nothing here
	/// throws: the file has been flushed with fsync already, so a failure is logged and the write stands.
	/// </para>
	/// </remarks>
	internal static class DeviceFileSync
	{
#if IOS || MACCATALYST
		/// <summary>
		/// The system library that holds the C library on iOS.
		/// </summary>
		private const string systemLibrary = "/usr/lib/libSystem.dylib";

		/// <summary>
		/// The fcntl command F_FULLFSYNC, from &lt;sys/fcntl.h&gt;.
		/// </summary>
		private const int fullFileSync = 51;
#elif ANDROID
		/// <summary>
		/// The C library on Android.
		/// </summary>
		private const string systemLibrary = "libc";
#endif

#if ANDROID || IOS || MACCATALYST
		/// <summary>
		/// The open flag O_RDONLY, the same on Linux and Apple systems.
		/// </summary>
		private const int readOnly = 0;
#endif

		/// <summary>
		/// Flushes an open file to the storage, beyond fsync, where the phone needs that.
		/// </summary>
		/// <param name="Handle">The handle of the open file.</param>
		public static void FlushToDevice(SafeFileHandle Handle)
		{
#if IOS || MACCATALYST
			bool IsReferenced = false;

			try
			{
				Handle.DangerousAddRef(ref IsReferenced);
				int Descriptor = (int)Handle.DangerousGetHandle();

				if (ControlFile(Descriptor, fullFileSync) < 0)
					ReportFailure("F_FULLFSYNC of a file", Marshal.GetLastPInvokeError());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				if (IsReferenced)
					Handle.DangerousRelease();
			}
#else
			_ = Handle;
#endif
		}

		/// <summary>
		/// Flushes a folder to the storage, so the names of files made in it are on the disk.
		/// </summary>
		/// <param name="Folder">The folder.</param>
		public static void FlushFolder(string Folder)
		{
#if ANDROID || IOS || MACCATALYST
			int Descriptor = -1;

			try
			{
				Descriptor = OpenFile(PathBytes(Folder), readOnly);
				if (Descriptor < 0)
				{
					ReportFailure("Opening a folder", Marshal.GetLastPInvokeError());
					return;
				}

#if IOS || MACCATALYST
				if (ControlFile(Descriptor, fullFileSync) >= 0)
					return;
#endif

				if (SyncFile(Descriptor) < 0)
					ReportFailure("fsync of a folder", Marshal.GetLastPInvokeError());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				if (Descriptor >= 0)
					_ = CloseFile(Descriptor);
			}
#else
			_ = Folder;
#endif
		}

#if ANDROID || IOS || MACCATALYST
		/// <summary>
		/// Logs a flush that the system refused.
		/// </summary>
		/// <param name="Step">What was refused.</param>
		/// <param name="Error">The system's error number.</param>
		private static void ReportFailure(string Step, int Error)
		{
			ServiceRef.LogService.LogWarning("A flush of the PIN lock's copy on the disk was refused, so it may not survive a power loss.",
				new KeyValuePair<string, object?>("Step", Step),
				new KeyValuePair<string, object?>("Error", Error));
		}

		/// <summary>
		/// Encodes a path as the system's file functions take it: UTF-8, ending in a zero byte.
		/// </summary>
		/// <param name="Path">The path.</param>
		/// <returns>The encoded path.</returns>
		private static byte[] PathBytes(string Path)
		{
			byte[] Utf8 = System.Text.Encoding.UTF8.GetBytes(Path);
			byte[] Result = new byte[Utf8.Length + 1];
			Utf8.CopyTo(Result, 0);
			return Result;
		}

		/// <summary>
		/// Opens a file or folder: open(2).
		/// </summary>
		/// <param name="Path">The path, as <see cref="PathBytes"/> encodes it.</param>
		/// <param name="Flags">The open flags.</param>
		/// <returns>The file descriptor, or -1 on failure.</returns>
		[DllImport(systemLibrary, EntryPoint = "open", SetLastError = true)]
		private static extern int OpenFile(byte[] Path, int Flags);

		/// <summary>
		/// Flushes an open file or folder to the storage: fsync(2).
		/// </summary>
		/// <param name="Descriptor">The file descriptor.</param>
		/// <returns>Zero, or -1 on failure.</returns>
		[DllImport(systemLibrary, EntryPoint = "fsync", SetLastError = true)]
		private static extern int SyncFile(int Descriptor);

		/// <summary>
		/// Closes a file descriptor: close(2).
		/// </summary>
		/// <param name="Descriptor">The file descriptor.</param>
		/// <returns>Zero, or -1 on failure.</returns>
		[DllImport(systemLibrary, EntryPoint = "close", SetLastError = true)]
		private static extern int CloseFile(int Descriptor);
#endif

#if IOS || MACCATALYST
		/// <summary>
		/// Runs a command on an open file without an argument: fcntl(2).
		/// </summary>
		/// <param name="Descriptor">The file descriptor.</param>
		/// <param name="Command">The command.</param>
		/// <returns>The command's result, or -1 on failure.</returns>
		[DllImport(systemLibrary, EntryPoint = "fcntl", SetLastError = true)]
		private static extern int ControlFile(int Descriptor, int Command);
#endif
	}
}
