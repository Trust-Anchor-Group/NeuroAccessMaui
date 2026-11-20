using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity.ShowId
{
	/// <summary>
	/// A sheet that shares the code of the user's ID through the phone's share menu, or copies its link. It says what whoever
	/// gets the code can do with it, and lists everything the ID holds, as a request for the ID does. Sharing the code and
	/// copying the link each ask the user to confirm who they are, after they have seen this.
	/// </summary>
	/// <remarks>
	/// Both go through <see cref="OwnIdActions.ShareAsync"/>. The images of the code are written to a folder of their own in
	/// the app's cache, and earlier ones are removed each time a new one is made.
	/// </remarks>
	public sealed class ShareIdSheet : OwnIdSheet
	{
		/// <summary>
		/// The folder in the app's cache that holds the images of the code that were shared.
		/// </summary>
		private const string codeFolderName = "SharedIdCodes";

		/// <summary>
		/// How long an image of the code is kept, so the app the user shared it with has time to read it.
		/// </summary>
		private static readonly TimeSpan codeFileLifetime = TimeSpan.FromMinutes(10);

		private readonly string idLink;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		private ShareIdSheet(LegalIdentity Identity)
		{
			this.idLink = Constants.UriSchemes.CreateIdUri(Identity.Id);
			this.AutomationId = AutomationIds.PopupIdentityShare;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.IdShareTitle)], null));

			Label BodyLabel = CreateText(ServiceRef.Localizer[nameof(AppResources.IdWholeIdBody)], "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			IReadOnlyList<IdDetail> Details = IdDetail.SharedBy(Identity);
			if (Details.Count > 0)
			{
				this.Add(CreateWhatTheyGetHeading());

				Border Shared = CreateWhatTheyGet(Details);
				Shared.AutomationId = AutomationIds.ControlIdentityShareShared;
				this.Add(Shared);
			}

			// Sharing the code is the one main action, and fills the width.
			TextButton ShareButton = CreateButton(ServiceRef.Localizer[nameof(AppResources.IdShareCode)], "FilledTextButton",
				new AsyncRelayCommand(() => this.CloseAsync(this.ShareCodeAsync)));
			ShareButton.AutomationId = AutomationIds.ButtonIdentityShareSend;
			this.Add(ShareButton);

			TextButton CopyButton = CreateButton(ServiceRef.Localizer[nameof(AppResources.CopyLink)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync(this.CopyLinkAsync)));
			CopyButton.HorizontalOptions = LayoutOptions.Center;
			CopyButton.AutomationId = AutomationIds.ButtonIdentityShareCopy;
			this.Add(CopyButton);
		}

		/// <summary>
		/// Shows the sheet. Nothing is shared until the user picks an action on it and confirms who they are.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync(LegalIdentity Identity)
		{
			ArgumentNullException.ThrowIfNull(Identity);
			return ShowSheetAsync(new ShareIdSheet(Identity));
		}

		/// <summary>
		/// Shares the code of the ID, as an image, through the phone's share menu, once the user has confirmed who they are.
		/// </summary>
		/// <returns>A task that completes when the share menu has closed, or the user stopped.</returns>
		private Task ShareCodeAsync()
		{
			return OwnIdActions.ShareAsync(OwnIdShareAct.ShareCode, null, async () =>
			{
				string Link = this.idLink;
				int Size = Constants.QrCode.DefaultImageWidth * Constants.QrCode.DefaultResolutionScale;
				byte[] Png = await Task.Run(() => QrCode.GeneratePng(Link, Size, Size));
				string FilePath = await WriteCodeFileAsync(Png);

				await Share.Default.RequestAsync(new ShareFileRequest
				{
					Title = ServiceRef.Localizer[nameof(AppResources.SettingsYourId)],
					File = new ShareFile(FilePath, Constants.MimeTypes.Png)
				});

				return true;
			});
		}

		/// <summary>
		/// Copies the link to the ID, once the user has confirmed who they are, and says so.
		/// </summary>
		/// <returns>A task that completes when the link is copied, or the user stopped.</returns>
		private Task CopyLinkAsync()
		{
			return OwnIdActions.ShareAsync(OwnIdShareAct.CopyLink, null, async () =>
			{
				await Clipboard.Default.SetTextAsync(this.idLink);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.IdCopiedSuccessfully)]);
				return true;
			});
		}

		/// <summary>
		/// Writes an image of the code to the app's cache, for the share menu, and removes the earlier ones that the apps they
		/// were shared with have had time to read.
		/// </summary>
		/// <param name="Png">The image.</param>
		/// <returns>The path of the file.</returns>
		private static async Task<string> WriteCodeFileAsync(byte[] Png)
		{
			string Folder = System.IO.Path.Combine(FileSystem.CacheDirectory, codeFolderName);
			Directory.CreateDirectory(Folder);
			RemoveOldCodeFiles(Folder);

			string FilePath = System.IO.Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".png");
			await File.WriteAllBytesAsync(FilePath, Png);

			return FilePath;
		}

		/// <summary>
		/// Removes the images of the code that are older than <see cref="codeFileLifetime"/>. A file that can't be removed now
		/// is tried again next time.
		/// </summary>
		/// <param name="Folder">The folder of the images.</param>
		private static void RemoveOldCodeFiles(string Folder)
		{
			DateTime Oldest = DateTime.UtcNow - codeFileLifetime;

			foreach (string FilePath in Directory.EnumerateFiles(Folder, "*.png"))
			{
				try
				{
					if (File.GetLastWriteTimeUtc(FilePath) < Oldest)
						File.Delete(FilePath);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}
		}
	}
}
