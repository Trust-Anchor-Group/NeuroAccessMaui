using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Popups.Files;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.ViewContract
{
	/// <summary>
	/// A value that signing takes from the user's ID and puts into the contract, shown before the user signs. A file, such as
	/// the user's profile photo, shows the user's own copy of it, and a tap opens it.
	/// </summary>
	public partial class ContractIdValue : ObservableObject
	{
		/// <summary>
		/// The user's ID, which holds the file, or null for a value that isn't a file.
		/// </summary>
		private readonly LegalIdentity? identity;

		/// <summary>
		/// The file of the user's ID that signing takes, or null for a value that isn't a file.
		/// </summary>
		private readonly Attachment? attachment;

		/// <summary>
		/// The line under a picture, kept for when a file turns out not to be one that can be shown.
		/// </summary>
		private readonly string imageSubText = string.Empty;

		/// <summary>
		/// The reading of the file's bytes, once it has started, or null.
		/// </summary>
		private Task? loading;

		/// <summary>
		/// The file, once it has been read, or null.
		/// </summary>
		private EmbeddedFile? file;

		/// <summary>
		/// Creates a value that isn't a file, or a note that the ID doesn't have the value.
		/// </summary>
		/// <param name="Name">The parameter's name in the template.</param>
		/// <param name="Label">What the value is.</param>
		/// <param name="Value">The value, or a note that the ID doesn't have it.</param>
		/// <param name="IsMissing">If the ID doesn't have the value, so the server may refuse the signature.</param>
		public ContractIdValue(string Name, string Label, string Value, bool IsMissing)
		{
			this.Name = Name;
			this.Label = Label;
			this.Value = Value;
			this.IsMissing = IsMissing;
		}

		/// <summary>
		/// Creates a file of the user's ID that signing takes, such as their profile photo.
		/// </summary>
		/// <param name="Name">The parameter's name in the template.</param>
		/// <param name="Label">What the file is in the contract, such as "Member's photo of face".</param>
		/// <param name="Value">What the file is, such as "Photo of face".</param>
		/// <param name="ImageSubText">The line under a picture, such as "From your ID, when you sign".</param>
		/// <param name="Identity">The user's ID.</param>
		/// <param name="Attachment">The file of the ID that signing takes.</param>
		public ContractIdValue(string Name, string Label, string Value, string ImageSubText, LegalIdentity Identity,
			Attachment Attachment)
		{
			this.Name = Name;
			this.Label = Label;
			this.Value = Value;
			this.identity = Identity;
			this.attachment = Attachment;
			this.imageSubText = ImageSubText;

			// The type is known before the file is read. A picture shows a person on its tile until it has been read.
			string Type = ContractIdFileRules.TypeText(Attachment.ContentType, Attachment.FileName);
			this.TypeText = Type.Length > 0 ? Type : ServiceRef.Localizer[nameof(AppResources.FileGeneric)];
			this.IsImageFile = ContractIdFileRules.IsImageType(Attachment.ContentType);
			this.SubText = this.IsImageFile
				? ImageSubText
				: ServiceRef.Localizer[nameof(AppResources.FileOpensInAnotherApp), this.TypeText];
		}

		/// <summary>
		/// The parameter's name in the template.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// What the value is.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// The value, a note that the ID doesn't have it, or what a file is.
		/// </summary>
		public string Value { get; }

		/// <summary>
		/// If the ID doesn't have the value, so the server may refuse the signature.
		/// </summary>
		public bool IsMissing { get; }

		/// <summary>
		/// If the value is a file of the user's ID, shown with its picture or its type.
		/// </summary>
		public bool IsFile => this.attachment is not null;

		/// <summary>
		/// If the value is shown as text, as every value but a file of the ID is.
		/// </summary>
		public bool IsValueRow => !this.IsFile;

		/// <summary>
		/// The file's short type, such as "PDF".
		/// </summary>
		public string TypeText { get; } = string.Empty;

		/// <summary>
		/// The line under what a file is: "From your ID, when you sign" under a picture, and "PDF, opens in another app" under
		/// any other file.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private string subText = string.Empty;

		/// <summary>
		/// If the file is a picture the app shows itself.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsOtherFile))]
		[NotifyPropertyChangedFor(nameof(TileText))]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private bool isImageFile;

		/// <summary>
		/// The file's picture, once it has been read, or null.
		/// </summary>
		[ObservableProperty]
		private ImageSource? thumbnail;

		/// <summary>
		/// If the value is a file that opens in another app.
		/// </summary>
		public bool IsOtherFile => this.IsFile && !this.IsImageFile;

		/// <summary>
		/// The text on the tile of a file that isn't a picture, such as "PDF". Empty for a picture.
		/// </summary>
		public string TileText => this.IsImageFile ? string.Empty : this.TypeText;

		/// <summary>
		/// What screen readers say for a row, such as "Member's photo of face, from your ID, when you sign, opens the photo".
		/// </summary>
		public string SpokenText
		{
			get
			{
				if (!this.IsFile)
					return this.Label + ", " + this.Value;

				return this.IsImageFile
					? ServiceRef.Localizer[nameof(AppResources.FileOpensPhotoSpoken), this.Label + ", " + this.SubText]
					: ServiceRef.Localizer[nameof(AppResources.FileOpensInAnotherAppSpoken), this.Label, this.TypeText];
			}
		}

		/// <summary>
		/// Reads the user's own copy of the file, from the files the app keeps of the user's ID, or else from the user's own
		/// provider, and shows its picture. A file is read once; one that couldn't be read is tried again the next time.
		/// </summary>
		/// <returns>A task that completes when the file has been read, or couldn't be.</returns>
		public Task LoadAsync()
		{
			if (this.identity is null || this.attachment is null)
				return Task.CompletedTask;

			return this.loading ??= this.ReadAsync(this.identity, this.attachment);
		}

		/// <summary>
		/// Reads the file and shows it.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <param name="Attachment">The file.</param>
		/// <returns>A task that completes when the file has been read, or couldn't be.</returns>
		private async Task ReadAsync(LegalIdentity Identity, Attachment Attachment)
		{
			try
			{
				(byte[]? Bytes, string ContentType, int _) = await PhotosLoader.LoadPhoto(Identity, Attachment);
				if (Bytes is null)
				{
					this.loading = null;
					return;
				}

				string Type = string.IsNullOrEmpty(ContentType) ? Attachment.ContentType : ContentType;
				EmbeddedFile Loaded = new(Bytes, Type, Attachment.FileName);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.file = Loaded;
					this.IsImageFile = Loaded.IsImage;
					this.Thumbnail = Loaded.Image;
					this.SubText = Loaded.IsImage ? this.imageSubText : Loaded.OpensText;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.loading = null;
			}
		}

		/// <summary>
		/// Opens the file: a picture in a sheet, and any other file in another app. A file that hasn't been read yet is read
		/// first.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenAsync()
		{
			await this.LoadAsync();

			if (this.file is EmbeddedFile Loaded)
				await Loaded.OpenAsync(this.Label, ServiceRef.Localizer[nameof(AppResources.ContractRoleReferenceFromYou)]);
		}
	}
}
