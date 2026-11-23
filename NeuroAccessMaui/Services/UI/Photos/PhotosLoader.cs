using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.UI.Pages;
using NeuroAccessMaui.UI.Pages.Identity;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using Waher.Content;
using Waher.Content.Images;
using Waher.Content.Images.Exif;
using Waher.Events;
using Waher.Networking.XMPP.Contracts;
using Waher.Runtime.Temporary;
using NeuroAccessMaui.Services.Cache.AttachmentCache;

namespace NeuroAccessMaui.Services.UI.Photos
{
	/// <summary>
	/// This is a helper class for downloading photos via http requests.
	/// It loads photos in the background, typically photo attachments connected to a
	/// digital identity. When the photos are loaded, they are added to an <see cref="ObservableCollection{T}"/> on the main thread.
	/// This class also handles errors when trying to load photos, and internally it uses a <see cref="IAttachmentCacheService"/>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Every download of a file attached to an ID or a contract goes through here, and follows the same rules:
	/// </para>
	/// <list type="bullet">
	/// <item><description>The user's own ID, or own application, is read from the profile, whatever copy was given.</description></item>
	/// <item><description>Anyone else's ID must first be found authentic by <see cref="ReceivedIdCheck.CheckAsync"/>. Its files are
	/// downloaded only when it was checked now; a photo kept from before may show when it was checked before.</description></item>
	/// <item><description>A file is downloaded only over https from its ID's or contract's own provider's server, at the exact
	/// address that server gives it (<see cref="AttachmentUrlRules"/>), never from another server, which could make the app
	/// sign in with the user's keys.</description></item>
	/// <item><description>A file of an ID, downloaded or kept, is used only when its bytes carry the ID's own signature, so a
	/// photo can never be someone else's, and nothing unchecked is kept.</description></item>
	/// </list>
	/// <para>
	/// Remaining risk: Waher signs a server's sign-in challenge without binding it to that server, so a rogue provider serving
	/// its own genuine ID can still obtain a signature. Photos of IDs and contracts from other providers are still loaded
	/// despite this, until Waher binds the signature to the server.
	/// </para>
	/// </remarks>
	public class PhotosLoader(ObservableCollection<Photo> Photos) : BaseViewModel
	{
		private readonly ObservableCollection<Photo> photos = Photos;
		private readonly List<string> attachmentIds = [];
		private DateTime loadPhotosTimestamp;

		/// <summary>
		/// Creates a new instance of the <see cref="PhotosLoader"/> class.
		/// Use this constructor for when you want to load a a <b>single photo</b>.
		/// </summary>
		public PhotosLoader() : this([])
		{
		}

		/// <summary>
		/// Loads the photos of an ID.
		/// </summary>
		/// <param name="Identity">The ID whose photos to load.</param>
		/// <param name="SignWith">How the requests are signed. For identity attachments, especially for attachments to an identity being created, <see cref="SignWith.CurrentKeys"/> should be used. For requesting attachments relating to a contract, <see cref="SignWith.LatestApprovedId"/> should be used.</param>
		/// <param name="WhenDoneAction">A callback that is called when the photo load operation is done.</param>
		/// <returns>Returns the first photo, if available, null if no photos available.</returns>
		public Task<Photo?> LoadPhotos(LegalIdentity Identity, SignWith SignWith, Action? WhenDoneAction = null)
		{
			return this.LoadPhotos(Identity, null, SignWith, WhenDoneAction);
		}

		/// <summary>
		/// Loads some of the photos of an ID.
		/// </summary>
		/// <param name="Identity">The ID whose photos to load.</param>
		/// <param name="Only">The photos to load, or null for all. Only those the ID itself holds are loaded.</param>
		/// <param name="SignWith">How the requests are signed.</param>
		/// <param name="WhenDoneAction">A callback that is called when the photo load operation is done.</param>
		/// <returns>Returns the first photo, if available, null if no photos available.</returns>
		public async Task<Photo?> LoadPhotos(LegalIdentity Identity, Attachment[]? Only, SignWith SignWith, Action? WhenDoneAction = null)
		{
			DateTime Now = DateTime.UtcNow;
			(LegalIdentity? Source, bool MayDownload) = await SourceOfAsync(Identity);

			if (Source is null)
			{
				WhenDoneAction?.Invoke();
				return null;
			}

			Attachment[] Attachments = AttachmentsOf(Source, Only);
			return await this.LoadPhotos(Attachments, Source, null, MayDownload, SignWith, Now, WhenDoneAction);
		}

		/// <summary>
		/// Loads the photos attached to a contract.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="SignWith">How the requests are signed.</param>
		/// <param name="WhenDoneAction">A callback that is called when the photo load operation is done.</param>
		/// <returns>Returns the first photo, if available, null if no photos available.</returns>
		public Task<Photo?> LoadContractPhotos(Contract Contract, SignWith SignWith, Action? WhenDoneAction = null)
		{
			return this.LoadPhotos(Contract.Attachments ?? [], null, Contract.Provider, true, SignWith, DateTime.UtcNow, WhenDoneAction);
		}

		/// <summary>
		/// Cancels any ongoing download of photos in progress. Also
		/// clears the collection of photos from its content.
		/// </summary>
		public void CancelLoadPhotos()
		{
			try
			{
				this.loadPhotosTimestamp = DateTime.UtcNow;
				this.attachmentIds.Clear();
				this.photos.Clear();
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <summary>
		/// Downloads one photo of an ID and stores in cache.
		/// </summary>
		/// <param name="Identity">The ID the photo belongs to.</param>
		/// <param name="Attachment">The attachment to download. Only one the ID itself holds is loaded.</param>
		/// <param name="SignWith">How the requests are signed. For identity attachments, especially for attachments to an identity being created, <see cref="SignWith.CurrentKeys"/> should be used. For requesting attachments relating to a contract, <see cref="SignWith.LatestApprovedId"/> should be used.</param>
		/// <returns>Binary content (or null), Content-Type, Rotation</returns>
		public async Task<(byte[]?, string, int)> LoadOnePhoto(LegalIdentity Identity, Attachment Attachment, SignWith SignWith)
		{
			try
			{
				(LegalIdentity? Source, bool MayDownload) = await SourceOfAsync(Identity);
				Attachment? Own = Source is null ? null : AttachmentsOf(Source, [Attachment]).FirstOrDefault();

				if (Source is not null && Own is not null)
					return await this.GetPhoto(Own, Source, null, MayDownload, SignWith, DateTime.UtcNow);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}

			return (null, string.Empty, 0);
		}

		/// <summary>
		/// Gets the copy of an ID whose files may be loaded, and if they may be downloaded: the user's own ID or application as
		/// the profile has it, or someone else's ID once it is found authentic.
		/// </summary>
		/// <param name="Identity">The ID given.</param>
		/// <returns>The copy to load files of, or null when none may be loaded, and if they may be downloaded.</returns>
		private static async Task<(LegalIdentity? Source, bool MayDownload)> SourceOfAsync(LegalIdentity Identity)
		{
			LegalIdentity? Own = ServiceRef.TagProfile.LegalIdentity;
			if (Own is not null && string.Equals(Own.Id, Identity.Id, StringComparison.OrdinalIgnoreCase))
				return (Own, true);

			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			if (Application is not null && string.Equals(Application.Id, Identity.Id, StringComparison.OrdinalIgnoreCase))
				return (Application, true);

			(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Identity);

			return IdCheckRules.ShowsDetails(Check) ? (Identity, IdCheckRules.MayDownload(Check)) : (null, false);
		}

		/// <summary>
		/// Gets the attachments of an ID to load: all of them, or those of the ones asked for that the ID itself holds.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Only">The attachments asked for, or null for all.</param>
		/// <returns>The ID's own attachment objects.</returns>
		private static Attachment[] AttachmentsOf(LegalIdentity Identity, Attachment[]? Only)
		{
			Attachment[] All = Identity.Attachments ?? [];
			if (Only is null)
				return All;

			return [.. All.Where(Item => Only.Any(Asked => string.Equals(Asked.Id, Item.Id, StringComparison.OrdinalIgnoreCase)))];
		}

		private async Task<Photo?> LoadPhotos(Attachment[] Attachments, LegalIdentity? Identity, string? ContractProvider, bool MayDownload,
			SignWith SignWith, DateTime Now, Action? WhenDoneAction)
		{
			if (Attachments is null || Attachments.Length <= 0)
			{
				WhenDoneAction?.Invoke();
				return null;
			}

			List<Attachment> AttachmentsList = Attachments.GetImageAttachments().ToList();
			List<string> NewAttachmentIds = AttachmentsList.Select(x => x.Id).ToList();

			if (this.attachmentIds.HasSameContentAs(NewAttachmentIds))
			{
				WhenDoneAction?.Invoke();

				foreach (Photo Photo in this.photos)
					return Photo;

				return null;
			}

			this.attachmentIds.Clear();
			this.attachmentIds.AddRange(NewAttachmentIds);

			Photo? First = null;

			foreach (Attachment Attachment in AttachmentsList)
			{
				if (Array.IndexOf(ImageCodec.ImageContentTypes, Attachment.ContentType) < 0)
					continue;

				if (this.loadPhotosTimestamp > Now)
				{
					WhenDoneAction?.Invoke();

					foreach (Photo Photo in this.photos)
						return Photo;

					return null;
				}

				try
				{
					(byte[]? Bin, string ContentType, int Rotation) = await this.GetPhoto(Attachment, Identity, ContractProvider, MayDownload,
						SignWith, Now);

					if (Bin is null)
						continue;

					Photo Photo = new(Bin, Rotation, Attachment);
					First ??= Photo;

					if (Bin is not null)
					{
						TaskCompletionSource<bool> PhotoAddedTaskSource = new();

						MainThread.BeginInvokeOnMainThread(() =>
						{
							this.photos.Add(Photo);
							PhotoAddedTaskSource.TrySetResult(true);
						});

						await PhotoAddedTaskSource.Task;
					}
				}
				catch (Exception ex)
				{
					ServiceRef.LogService.LogException(ex);
				}
			}

			WhenDoneAction?.Invoke();

			return First;
		}

		/// <summary>
		/// Gets one photo, kept or downloaded, by the rules in the class remarks.
		/// </summary>
		/// <param name="Attachment">The attachment.</param>
		/// <param name="Identity">The ID it belongs to, already found authentic or the user's own, or null for a contract's.</param>
		/// <param name="ContractProvider">The provider of the contract it belongs to, when it is a contract's.</param>
		/// <param name="MayDownload">If the photo may be downloaded, or only taken from those kept.</param>
		/// <param name="SignWith">How the requests are signed.</param>
		/// <param name="Now">When the loading started.</param>
		/// <returns>Binary content (or null), Content-Type, Rotation</returns>
		private async Task<(byte[]?, string, int)> GetPhoto(Attachment Attachment, LegalIdentity? Identity, string? ContractProvider,
			bool MayDownload, SignWith SignWith, DateTime Now)
		{
			if (Attachment is null)
				return (null, string.Empty, 0);

			bool AtProvider = Identity is not null
				? AttachmentUrlRules.IsAtIdProvider(Attachment.Url, Attachment.Id, Identity.Provider)
				: AttachmentUrlRules.IsAtContractProvider(Attachment.Url, Attachment.Id, ContractProvider);

			if (!AtProvider)
				return (null, string.Empty, 0);

			(byte[]? Bin, string ContentType) = await ServiceRef.AttachmentCacheService.TryGet(Attachment.Url);

			// A kept file is keyed by its address alone, so it is used only when it carries this ID's signature.
			if (Bin is not null && IsSignedBy(Identity, Attachment, Bin))
				return (Bin, ContentType, GetImageRotation(Bin));

			if (!MayDownload || !ServiceRef.NetworkService.IsOnline || !ServiceRef.XmppService.IsOnline)
				return (null, string.Empty, 0);

			KeyValuePair<string, TemporaryFile> pair = await ServiceRef.XmppService.GetAttachment(Attachment.Url, SignWith, Constants.Timeouts.DownloadFile);

			using TemporaryFile file = pair.Value;

			if (this.loadPhotosTimestamp > Now)     // If download has been cancelled any time _during_ download, stop here.
				return (null, string.Empty, 0);

			if (pair.Value.Length > int.MaxValue)   // Too large
				return (null, string.Empty, 0);

			file.Reset();

			ContentType = pair.Key;
			Bin = new byte[file.Length];

			if (file.Length != file.Read(Bin, 0, (int)file.Length))
				return (null, string.Empty, 0);

			// A file whose bytes don't carry the ID's own signature is neither shown nor kept.
			if (!IsSignedBy(Identity, Attachment, Bin))
				return (null, string.Empty, 0);

			bool IsContact = await ServiceRef.XmppService.IsContact(Attachment.LegalId);

			await ServiceRef.AttachmentCacheService.Add(Attachment.Url, Attachment.LegalId, IsContact, Bin, ContentType);

			return (Bin, ContentType, GetImageRotation(Bin));
		}

		/// <summary>
		/// Gets if the bytes of a file attached to an ID carry the ID's own signature, the one the ID's signatures cover. A
		/// contract's files can't be checked this way, as they are signed by whoever attached them.
		/// </summary>
		/// <param name="Identity">The ID, or null for a contract's file.</param>
		/// <param name="Attachment">The attachment.</param>
		/// <param name="Bin">The file's bytes.</param>
		/// <returns>If the bytes are the ID's.</returns>
		private static bool IsSignedBy(LegalIdentity? Identity, Attachment Attachment, byte[] Bin)
		{
			if (Identity is null)
				return true;

			if (Attachment.Signature is null || Attachment.Signature.Length == 0)
				return false;

			try
			{
				return ServiceRef.XmppService.ValidateSignature(Identity, Bin, Attachment.Signature) == true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Gets the rotation angle to use, to display the image correctly in Xamarin Forms.
		/// </summary>
		/// <param name="JpegImage">Binary representation of JPEG image.</param>
		/// <returns>Rotation angle (degrees).</returns>
		public static int GetImageRotation(byte[] JpegImage)
		{
			//!!! This rotation in Xamarin is limited to Android
			if (DeviceInfo.Platform == DevicePlatform.iOS)
				return 0;

			if (JpegImage is null)
				return 0;

			if (!EXIF.TryExtractFromJPeg(JpegImage, out ExifTag[] Tags))
				return 0;

			return GetImageRotation(Tags);
		}

		/// <summary>
		/// Gets the rotation angle to use, to display the image correctly in Xamarin Forms.
		/// </summary>
		/// <param name="Tags">EXIF Tags encoded in image.</param>
		/// <returns>Rotation angle (degrees).</returns>
		public static int GetImageRotation(ExifTag[] Tags)
		{
			foreach (ExifTag Tag in Tags)
			{
				if (Tag.Name == ExifTagName.Orientation)
				{
					if (Tag.Value is ushort Orientation)
					{
						return Orientation switch
						{
							1 => 0,// Top left. Default orientation.
							2 => 0,// Top right. Horizontally reversed.
							3 => 180,// Bottom right. Rotated by 180 degrees.
							4 => 180,// Bottom left. Rotated by 180 degrees and then horizontally reversed.
							5 => -90,// Left top. Rotated by 90 degrees counterclockwise and then horizontally reversed.
							6 => 90,// Right top. Rotated by 90 degrees clockwise.
							7 => 90,// Right bottom. Rotated by 90 degrees clockwise and then horizontally reversed.
							8 => -90,// Left bottom. Rotated by 90 degrees counterclockwise.
							_ => 0,
						};
					}
				}
			}

			return 0;
		}

		/// <summary>
		/// Loads a photo attachment of an ID.
		/// </summary>
		/// <param name="Identity">The ID the photo belongs to.</param>
		/// <param name="Attachment">Attachment containing photo.</param>
		/// <returns>Photo, Content-Type, Rotation</returns>
		public static async Task<(byte[]?, string, int)> LoadPhoto(LegalIdentity Identity, Attachment Attachment)
		{
			PhotosLoader Loader = new();

			(byte[]?, string, int) Image = await Loader.LoadOnePhoto(Identity, Attachment, SignWith.LatestApprovedIdOrCurrentKeys);

			return Image;
		}

		/// <summary>
		/// Tries to load a photo of an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="MaxWith">Maximum width when displaying photo.</param>
		/// <param name="MaxHeight">Maximum height when displaying photo.</param>
		/// <returns>Filename, Width, Height, if loaded, (null,0,0) if not.</returns>
		public static Task<(string?, int, int)> LoadPhotoAsTemporaryFile(LegalIdentity Identity, int MaxWith, int MaxHeight)
		{
			Attachment? Photo = null;

			foreach (Attachment Attachment in (Identity.Attachments ?? []).GetImageAttachments())
			{
				if (Attachment.ContentType == Constants.MimeTypes.Png)
				{
					Photo = Attachment;
					break;
				}
				else
					Photo ??= Attachment;
			}

			if (Photo is null)
				return Task.FromResult<(string?, int, int)>((null, 0, 0));
			else
				return LoadPhotoAsTemporaryFile(Identity, Photo, MaxWith, MaxHeight);
		}

		/// <summary>
		/// Tries to load a photo of an ID from one of its attachments.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Attachment">Attachment</param>
		/// <param name="MaxWith">Maximum width when displaying photo.</param>
		/// <param name="MaxHeight">Maximum height when displaying photo.</param>
		/// <returns>Filename, Width, Height, if loaded, (null,0,0) if not.</returns>
		public static async Task<(string?, int, int)> LoadPhotoAsTemporaryFile(LegalIdentity Identity, Attachment Attachment, int MaxWith,
			int MaxHeight)
		{
			(byte[]? Data, string _, int _) = await LoadPhoto(Identity, Attachment);

			if (Data is not null)
			{
				string FileName = await GetTemporaryFile(Data);
				int Width;
				int Height;

				using (SKBitmap Bitmap = SKBitmap.Decode(Data))
				{
					Width = Bitmap.Width;
					Height = Bitmap.Height;
				}

				double ScaleWidth = ((double)MaxWith) / Width;
				double ScaleHeight = ((double)MaxHeight) / Height;
				double Scale = Math.Min(ScaleWidth, ScaleHeight);

				if (Scale < 1)
				{
					Width = (int)(Width * Scale + 0.5);
					Height = (int)(Height * Scale + 0.5);
				}

				return (FileName, Width, Height);
			}
			else
				return (null, 0, 0);
		}

		#region From Waher.Content.Markdown.Model.Multimedia.ImageContent, with permission

		/// <summary>
		/// Stores an image in binary form as a temporary file. Files will be deleted when application closes.
		/// </summary>
		/// <param name="BinaryImage">Binary image.</param>
		/// <returns>Temporary file name.</returns>
		public static Task<string> GetTemporaryFile(byte[] BinaryImage)
		{
			return GetTemporaryFile(BinaryImage, "tmp");
		}

		/// <summary>
		/// Stores an image in binary form as a temporary file. Files will be deleted when application closes.
		/// </summary>
		/// <param name="BinaryImage">Binary image.</param>
		/// <param name="FileExtension">File extension.</param>
		/// <returns>Temporary file name.</returns>
		public static async Task<string> GetTemporaryFile(byte[] BinaryImage, string FileExtension)
		{
			byte[] Digest = SHA256.HashData(BinaryImage);
			string FileName = Path.Combine(Path.GetTempPath(), "tmp" + Base64Url.Encode(Digest) + "." + FileExtension);

			if (!File.Exists(FileName))
			{
				await Waher.Runtime.IO.Files.WriteAllBytesAsync(FileName, BinaryImage);

				lock (synchObject)
				{
					if (temporaryFiles is null)
					{
						temporaryFiles = [];
						Log.Terminating += CurrentDomain_ProcessExit;
					}

					temporaryFiles[FileName] = true;
				}
			}

			return FileName;
		}

		private static Dictionary<string, bool>? temporaryFiles = null;
		private static readonly object synchObject = new();

		private static Task CurrentDomain_ProcessExit(object? sender, EventArgs e)
		{
			lock (synchObject)
			{
				if (temporaryFiles is not null)
				{
					foreach (string FileName in temporaryFiles.Keys)
					{
						try
						{
							File.Delete(FileName);
						}
						catch (Exception)
						{
							// Ignore
						}
					}

					temporaryFiles.Clear();
				}
			}

			return Task.CompletedTask;
		}

		#endregion
	}
}
