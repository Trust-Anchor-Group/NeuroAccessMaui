using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// Adds the files the user chose to a contract just created, before anyone signs it, since the Neuron takes a contract's
	/// files from its creator only until the first signature. When a file can't be added, the user can try again, choose
	/// another file, or finish later from the contract's page.
	/// </summary>
	public partial class NewContractViewModel
	{
		/// <summary>
		/// What the user chooses after a file couldn't be added, while they are asked.
		/// </summary>
		private TaskCompletionSource<ContractFileUploadChoice>? uploadChoice;

		/// <summary>
		/// Which file is being added, such as "Adding Referral Note (1 of 2)", or an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsUploading))]
		private string uploadStatusText = string.Empty;

		/// <summary>
		/// If a file is being added.
		/// </summary>
		public bool IsUploading => this.UploadStatusText.Length > 0 && !this.IsUploadFailed;

		/// <summary>
		/// If a file couldn't be added, and the user is asked what to do.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsUploading))]
		private bool isUploadFailed;

		/// <summary>
		/// Which file couldn't be added, such as "Service Request wasn't added".
		/// </summary>
		[ObservableProperty]
		private string uploadFailedTitle = string.Empty;

		/// <summary>
		/// Why the file couldn't be added, or why the other file chosen doesn't fit.
		/// </summary>
		[ObservableProperty]
		private string uploadFailedText = string.Empty;

		/// <summary>
		/// Adds the chosen files to the contract, one at a time, under the names the contract holds.
		/// </summary>
		/// <param name="Contract">The contract just created.</param>
		/// <returns>The contract as the Neuron returns it with the files, and if every file was added. When not, the user chose
		/// to finish later.</returns>
		private async Task<(Contract Contract, bool AllAdded)> AddChosenFilesAsync(Contract Contract)
		{
			IReadOnlyList<ObservableAttachmentParameter> Files = this.ChosenFiles;

			try
			{
				for (int i = 0; i < Files.Count; i++)
				{
					ObservableAttachmentParameter File = Files[i];
					string Status = ServiceRef.Localizer[nameof(AppResources.ContractFileAdding), File.Label, i + 1, Files.Count];

					(Contract, bool Added) = await this.AddFileAsync(Contract, File, Status);
					if (!Added)
						return (Contract, false);
				}

				return (Contract, true);
			}
			finally
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.IsUploadFailed = false;
					this.UploadStatusText = string.Empty;
				});
			}
		}

		/// <summary>
		/// Adds one file, asking the user what to do each time it fails.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="File">The file parameter whose chosen file is added.</param>
		/// <param name="Status">The line that says which file is being added.</param>
		/// <returns>The contract with the file, and if it was added.</returns>
		private async Task<(Contract Contract, bool Added)> AddFileAsync(Contract Contract, ObservableAttachmentParameter File,
			string Status)
		{
			// The contract already holds the name the file was chosen under, so another file chosen later goes under it too.
			string FileName = File.Value is string { Length: > 0 } Name ? Name : File.ChosenFileName;

			while (true)
			{
				if (File.ChosenFile?.Bytes is not byte[] Bytes)
					return (Contract, false);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.IsUploadFailed = false;
					this.UploadStatusText = Status;
				});

				string Problem;

				try
				{
					Contract Updated = await ServiceRef.XmppService.UploadContractAttachment(Contract.ContractId, FileName, Bytes,
						ContractFilePicker.ContentTypeOf(FileName, File.ChosenFile.ContentType));

					return (Updated, true);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Problem = ContractErrorMessages.GetMessage(Ex, Contract);
				}

				if (!await this.ChooseAfterFailedUploadAsync(File, Problem))
					return (Contract, false);
			}
		}

		/// <summary>
		/// Asks the user what to do after a file couldn't be added, until they try again with the same or another file that
		/// fits, or finish later.
		/// </summary>
		/// <param name="File">The file parameter.</param>
		/// <param name="Problem">Why the file couldn't be added.</param>
		/// <returns>If the file is to be sent again, or false to finish later.</returns>
		private async Task<bool> ChooseAfterFailedUploadAsync(ObservableAttachmentParameter File, string Problem)
		{
			while (true)
			{
				ContractFileUploadChoice Choice = await this.AskAfterFailedUploadAsync(File, Problem);

				switch (Choice)
				{
					case ContractFileUploadChoice.TryAgain:
						return true;

					case ContractFileUploadChoice.ChooseOther:
						PickedContractFile? Picked = await PickOtherFileAsync(File);
						if (Picked is null)
							continue;

						if (!Picked.CanUpload)
						{
							Problem = ContractFilePicker.FitText(Picked, File.Limits);
							continue;
						}

						File.UseInstead(Picked);
						return true;

					default:
						return false;
				}
			}
		}

		/// <summary>
		/// Lets the user choose another file for a file parameter.
		/// </summary>
		/// <param name="File">The file parameter.</param>
		/// <returns>The file, or null when the user chose none or it couldn't be read.</returns>
		private static async Task<PickedContractFile?> PickOtherFileAsync(ObservableAttachmentParameter File)
		{
			try
			{
				return await ContractFilePicker.PickAsync(File.Limits);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Shows that a file couldn't be added, with Try again, Choose another file and Finish later, and waits for the user.
		/// </summary>
		/// <param name="File">The file parameter.</param>
		/// <param name="Problem">Why the file couldn't be added.</param>
		/// <returns>What the user chose.</returns>
		private async Task<ContractFileUploadChoice> AskAfterFailedUploadAsync(ObservableAttachmentParameter File, string Problem)
		{
			TaskCompletionSource<ContractFileUploadChoice> Choice = new(TaskCreationOptions.RunContinuationsAsynchronously);
			this.uploadChoice = Choice;

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.UploadFailedTitle = ServiceRef.Localizer[nameof(AppResources.ContractFileNotAdded), File.Label];
				this.UploadFailedText = Problem;
				this.IsUploadFailed = true;
			});

			ContractFileUploadChoice Result = await Choice.Task;
			this.uploadChoice = null;

			return Result;
		}

		/// <summary>
		/// Sends the file that couldn't be added again.
		/// </summary>
		[RelayCommand]
		private void RetryUpload()
		{
			this.uploadChoice?.TrySetResult(ContractFileUploadChoice.TryAgain);
		}

		/// <summary>
		/// Lets the user choose another file for the one that couldn't be added.
		/// </summary>
		[RelayCommand]
		private void ChooseOtherUpload()
		{
			this.uploadChoice?.TrySetResult(ContractFileUploadChoice.ChooseOther);
		}

		/// <summary>
		/// Leaves the contract unsigned, to add the file later from its page.
		/// </summary>
		[RelayCommand]
		private void FinishUploadLater()
		{
			this.uploadChoice?.TrySetResult(ContractFileUploadChoice.FinishLater);
		}
	}
}
