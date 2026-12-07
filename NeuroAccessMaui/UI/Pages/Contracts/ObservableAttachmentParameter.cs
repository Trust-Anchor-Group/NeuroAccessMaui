using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.ObjectModel
{
	/// <summary>
	/// A contract's file parameter: the name of a file uploaded to the contract. While the contract is created, the user
	/// chooses the file here; it is uploaded once the contract exists, before anyone signs.
	/// </summary>
	public partial class ObservableAttachmentParameter : ObservableParameter
	{
		/// <summary>
		/// The file the user chose, or null.
		/// </summary>
		private PickedContractFile? chosenFile;

		/// <summary>
		/// Wraps a file parameter.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		public ObservableAttachmentParameter(AttachmentParameter Parameter) : base(Parameter)
		{
		}

		/// <summary>
		/// The wrapped file parameter.
		/// </summary>
		public AttachmentParameter File => (AttachmentParameter)this.Parameter;

		/// <summary>
		/// If the template requires a file.
		/// </summary>
		public bool IsRequired => this.File.Required;

		/// <summary>
		/// What the parameter and the user's server take.
		/// </summary>
		public ContractFileLimits Limits => ContractFilePicker.LimitsOf(this.File.ContentType, this.File.MinSize, this.File.MaxSize,
			this.File.MinWidth, this.File.MaxWidth, this.File.MinHeight, this.File.MaxHeight);

		/// <summary>
		/// The file the user chose, or null.
		/// </summary>
		public PickedContractFile? ChosenFile
		{
			get => this.chosenFile;
			private set
			{
				if (!this.SetProperty(ref this.chosenFile, value))
					return;

				this.OnPropertyChanged(nameof(this.HasChosenFile));
				this.OnPropertyChanged(nameof(this.ChosenFileName));
				this.OnPropertyChanged(nameof(this.ChosenFileSizeText));
				this.OnPropertyChanged(nameof(this.ChosenFileTypeText));
				this.OnPropertyChanged(nameof(this.FitText));
				this.OnPropertyChanged(nameof(this.HasFitProblem));
				this.OnPropertyChanged(nameof(this.IsChosenFileReady));
				this.OnPropertyChanged(nameof(this.ChosenFileSpokenText));
				this.OnPropertyChanged(nameof(this.IsMissingRequiredFile));
				this.OnPropertyChanged(nameof(this.IsComplete));
			}
		}

		/// <summary>
		/// If the user has chosen a file.
		/// </summary>
		public bool HasChosenFile => this.chosenFile is not null;

		/// <summary>
		/// If the chosen file fits and can be uploaded.
		/// </summary>
		public bool IsChosenFileReady => this.chosenFile?.CanUpload ?? false;

		/// <summary>
		/// If the parameter needs a file and none has been chosen.
		/// </summary>
		public bool IsMissingRequiredFile => this.IsRequired && !this.HasChosenFile;

		/// <summary>
		/// If the parameter is ready for the contract to be created: a chosen file fits, or no file was chosen and none is
		/// required.
		/// </summary>
		public bool IsComplete => this.HasChosenFile ? this.IsChosenFileReady : !this.IsRequired;

		/// <summary>
		/// The chosen file's name.
		/// </summary>
		public string ChosenFileName => this.chosenFile?.FileName ?? string.Empty;

		/// <summary>
		/// The chosen file's size, such as "17 KB".
		/// </summary>
		public string ChosenFileSizeText => this.chosenFile is null
			? string.Empty
			: ContractFileRules.FormatSize(this.chosenFile.Size, CultureInfo.CurrentCulture);

		/// <summary>
		/// The chosen file's short type for its tile, such as "XML".
		/// </summary>
		public string ChosenFileTypeText
		{
			get
			{
				if (this.chosenFile is null)
					return string.Empty;

				string Type = ContractIdFileRules.TypeText(this.chosenFile.ContentType, this.chosenFile.FileName);
				return Type.Length > 0 ? Type : ServiceRef.Localizer[nameof(AppResources.FileGeneric)];
			}
		}

		/// <summary>
		/// What screen readers read for the chosen file: its name and size.
		/// </summary>
		public string ChosenFileSpokenText => this.HasChosenFile ? this.ChosenFileName + ", " + this.ChosenFileSizeText : string.Empty;

		/// <summary>
		/// Why the chosen file doesn't fit, or an empty string.
		/// </summary>
		public string FitText => this.chosenFile is null ? string.Empty : ContractFilePicker.FitText(this.chosenFile, this.Limits);

		/// <summary>
		/// If the chosen file doesn't fit.
		/// </summary>
		public bool HasFitProblem => this.FitText.Length > 0;

		/// <summary>
		/// The type and sizes the parameter takes, such as "XML, 1 KB to 128 KB", or an empty string.
		/// </summary>
		public string LimitsText => ContractFilePicker.HintOf(this.Limits);

		/// <summary>
		/// If there is a hint about the type and sizes taken.
		/// </summary>
		public bool HasLimitsText => this.LimitsText.Length > 0;

		/// <summary>
		/// Lets the user choose the file. A file that fits becomes the parameter's value, by its name; one that doesn't is
		/// shown with what is wrong, and leaves the parameter without a value.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChooseFileAsync()
		{
			try
			{
				PickedContractFile? Picked = await ContractFilePicker.PickAsync(this.Limits);
				if (Picked is null)
					return;

				this.ChosenFile = Picked;
				this.Value = Picked.CanUpload ? Picked.FileName : string.Empty;

				// The page checks the values again when one changes; a file that doesn't fit may leave the value as it was.
				this.NotifyInputProblemChanged();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertContractFileNotAddedTitle)]);
			}
		}

		/// <summary>
		/// Starts the parameter without a file, whatever name the template gives it, so the contract is only created with
		/// files the user chose.
		/// </summary>
		public void ClearTemplateFile()
		{
			this.ChosenFile = null;
			this.Value = string.Empty;
		}

		/// <summary>
		/// Uses another file that fits instead of the chosen one, after the contract was created with the chosen file's name.
		/// The value, the name the contract holds, stays as it is, and the other file is added under it.
		/// </summary>
		/// <param name="Picked">The other file.</param>
		public void UseInstead(PickedContractFile Picked)
		{
			this.ChosenFile = Picked;
		}

		/// <inheritdoc/>
		protected override bool IsRowValueMissing => string.IsNullOrEmpty(this.Value as string);

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.PropertyName == nameof(this.Value))
				this.OnPropertyChanged(nameof(this.IsMissingRequiredFile));
		}
	}
}
