using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.ViewContract
{
	/// <summary>
	/// A row of a contract's Files section: a file uploaded to the contract, and which file parameter it fills, or a file
	/// parameter whose file is missing.
	/// </summary>
	/// <param name="Key">What identifies the row: the file parameter's name, or the file's attachment ID when no parameter
	/// names it.</param>
	/// <param name="Label">What the file is: the file parameter's label, or the file's name.</param>
	/// <param name="Attachment">The file, or null when it is missing.</param>
	/// <param name="Parameter">The file parameter the file fills, or null.</param>
	/// <param name="CanAdd">If the user can add the missing file: they created the contract, and nobody has signed it.</param>
	public sealed class ContractFileItem(string Key, string Label, Attachment? Attachment, AttachmentParameter? Parameter,
		bool CanAdd)
	{
		/// <summary>
		/// What identifies the row, for its automation ID.
		/// </summary>
		public string Key { get; } = Key;

		/// <summary>
		/// What the file is, such as "Referral Note".
		/// </summary>
		public string Label { get; } = Label;

		/// <summary>
		/// The file, or null when it is missing.
		/// </summary>
		public Attachment? Attachment { get; } = Attachment;

		/// <summary>
		/// The file parameter the file fills, or null.
		/// </summary>
		public AttachmentParameter? Parameter { get; } = Parameter;

		/// <summary>
		/// If the file is missing.
		/// </summary>
		public bool IsMissing => this.Attachment is null;

		/// <summary>
		/// If the file is there, and opens when tapped.
		/// </summary>
		public bool IsPresent => this.Attachment is not null;

		/// <summary>
		/// If the user can add the missing file: it is missing, and the contract holds the name it is added under.
		/// </summary>
		public bool CanAdd { get; } = CanAdd && Attachment is null && !string.IsNullOrEmpty(Parameter?.Value);

		/// <summary>
		/// The file's name, as the user named it, or the name the contract expects when the file is missing.
		/// </summary>
		public string FileName => this.Attachment is not null
			? ContractFileRules.DecodeName(this.Attachment.FileName)
			: this.Parameter?.Value ?? string.Empty;

		/// <summary>
		/// If there is a file name to show.
		/// </summary>
		public bool HasFileName => this.FileName.Length > 0 && this.FileName != this.Label;

		/// <summary>
		/// The file's short type for its tile, such as "XML".
		/// </summary>
		public string TypeText
		{
			get
			{
				string Type = ContractIdFileRules.TypeText(this.Attachment?.ContentType ?? this.Parameter?.ContentType, this.FileName);
				return Type.Length > 0 ? Type : ServiceRef.Localizer[nameof(AppResources.FileGeneric)];
			}
		}

		/// <summary>
		/// If the file opens in the app's XML viewer, rather than in another app.
		/// </summary>
		public bool OpensInApp => ContractFileRules.OpensAsXml(this.Attachment?.ContentType);

		/// <summary>
		/// If the file opens in another app.
		/// </summary>
		public bool OpensElsewhere => this.IsPresent && !this.OpensInApp;

		/// <summary>
		/// What screen readers read for the row: what the file is, its name, and that it opens or is missing.
		/// </summary>
		public string SpokenText => this.IsMissing
			? ServiceRef.Localizer[nameof(AppResources.ContractFileMissingSpoken), this.Label]
			: ServiceRef.Localizer[nameof(AppResources.ContractFileRowSpoken), this.Label, this.FileName];
	}
}
