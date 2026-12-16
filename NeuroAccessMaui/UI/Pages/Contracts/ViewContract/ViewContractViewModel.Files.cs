using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using NeuroAccessMaui.UI.Pages.Wallet.XmlViewer;
using NeuroAccessMaui.UI.Popups.Files;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.ViewContract
{
	/// <summary>
	/// The contract's Files section: the files uploaded to the contract, which file parameter each fills, and the files
	/// still missing, which the creator can add until someone signs.
	/// </summary>
	public partial class ViewContractViewModel
	{
		/// <summary>
		/// The rows of the Files section: each file parameter's file, or that it is missing, then any other file.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasFiles))]
		private ContractFileItem[] files = [];

		/// <summary>
		/// If the Files section is shown.
		/// </summary>
		public bool HasFiles => this.Files.Length > 0;

		/// <summary>
		/// Lists the contract's files and the file parameters still missing theirs.
		/// </summary>
		private void UpdateFiles()
		{
			Contract? Current = this.Contract?.Contract;
			if (Current is null || this.Contract is null)
			{
				this.Files = [];
				return;
			}

			Attachment[] Attachments = Current.Attachments ?? [];
			string?[] Names = [.. Attachments.Select(Item => Item.FileName)];
			bool ReadOnly = this.args?.IsReadOnly ?? false;
			bool CanAdd = !ReadOnly && ContractFileRules.CanAddFiles(this.isCreator,
				Current.State is ContractState.Proposed or ContractState.Approved, Current.ClientSignatures?.Length ?? 0);

			List<ContractFileItem> Items = [];
			HashSet<int> Shown = [];

			foreach (ObservableParameter Parameter in this.Contract.Parameters)
			{
				if (Parameter.Parameter is not AttachmentParameter File)
					continue;

				int Index = ContractFileRules.FindFile(Names, File.Value);

				if (Index >= 0)
				{
					Shown.Add(Index);
					Items.Add(new ContractFileItem(File.Name, Parameter.Label, Attachments[Index], File, false));
				}
				else if (File.Required || !string.IsNullOrEmpty(File.Value))
					Items.Add(new ContractFileItem(File.Name, Parameter.Label, null, File, CanAdd));
			}

			for (int i = 0; i < Attachments.Length; i++)
			{
				if (Shown.Contains(i))
					continue;

				string Name = ContractFileRules.DecodeName(Attachments[i].FileName);
				Items.Add(new ContractFileItem(Attachments[i].Id, Name.Length > 0 ? Name : Attachments[i].Id, Attachments[i], null,
					false));
			}

			this.Files = [.. Items];
		}

		/// <summary>
		/// Opens a file of the contract: XML in the app's XML viewer, and any other file as files from IDs open, a picture in
		/// the app and the rest in another app. The file is downloaded only from the contract's provider, once the contract's
		/// provider signature is found valid.
		/// </summary>
		/// <param name="Item">The file's row.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenContractFileAsync(ContractFileItem? Item)
		{
			if (Item?.Attachment is not Attachment File || this.Contract is null)
				return;

			try
			{
				(byte[]? Bytes, string ContentType, bool ProviderChecked) = await new PhotosLoader().LoadContractFile(
					this.Contract.Contract, File);

				if (Bytes is null)
				{
					string Problem = ProviderChecked
						? ServiceRef.Localizer[nameof(AppResources.ContractFileCantOpen)]
						: ServiceRef.Localizer[nameof(AppResources.ContractFileNotChecked)];

					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertContractFileNotOpenedTitle)], Problem);
					return;
				}

				string Type = string.IsNullOrEmpty(ContentType) ? File.ContentType : ContentType;

				if (ContractFileRules.OpensAsXml(Type))
				{
					string Xml = new UTF8Encoding(false).GetString(Bytes).TrimStart('﻿');
					string Size = ContractFileRules.FormatSize(Bytes.LongLength, CultureInfo.CurrentCulture);
					string Subtitle = Item.FileName.Length > 0 ? Item.FileName + ", " + Size : Size;

					await ServiceRef.NavigationService.GoToAsync(nameof(XmlViewerPage),
						new XmlViewerNavigationArgs(Item.Label, Subtitle, Xml), BackMethod.Pop);
					return;
				}

				await new EmbeddedFile(Bytes, Type, Item.FileName).OpenAsync(Item.Label, Item.FileName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertContractFileNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Lets the creator add a missing file before anyone signs: the user chooses a file, which is checked against the file
		/// parameter and uploaded under the name the contract holds.
		/// </summary>
		/// <param name="Item">The missing file's row.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddContractFileAsync(ContractFileItem? Item)
		{
			if (Item is null || !Item.CanAdd || Item.Parameter is not AttachmentParameter File || this.Contract is null)
				return;

			Contract Current = this.Contract.Contract;
			string FileName = File.Value;

			try
			{
				ContractFileLimits Limits = ContractFilePicker.LimitsOf(File.ContentType, File.MinSize, File.MaxSize, File.MinWidth,
					File.MaxWidth, File.MinHeight, File.MaxHeight);

				PickedContractFile? Picked = await ContractFilePicker.PickAsync(Limits);
				if (Picked is null)
					return;

				if (!Picked.CanUpload || Picked.Bytes is null)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertContractFileNotUsableTitle)],
						ContractFilePicker.FitText(Picked, Limits));
					return;
				}

				Contract Updated = await ServiceRef.XmppService.UploadContractAttachment(Current.ContractId, FileName, Picked.Bytes,
					ContractFilePicker.ContentTypeOf(FileName, Picked.ContentType));

				_ = ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContractFileAdded), Item.Label]);
				this.RequestRefresh(Updated);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertContractFileNotAddedTitle)],
					ContractErrorMessages.GetMessage(Ex, Current),
					SupportDetails: AlertRules.SupportText(Ex));
			}
		}
	}
}
