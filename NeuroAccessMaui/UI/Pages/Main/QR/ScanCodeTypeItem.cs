using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// A line under "You can scan codes to" on the scanner: the symbol of a kind of code, and what scanning it does.
	/// </summary>
	public sealed class ScanCodeTypeItem : ObservableObject
	{
		private readonly string labelKey;

		/// <summary>
		/// Creates a line.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <param name="LabelKey">The localization key of what scanning it does.</param>
		private ScanCodeTypeItem(ScanCodeKind Kind, string LabelKey)
		{
			this.Kind = Kind;
			this.labelKey = LabelKey;
		}

		/// <summary>
		/// The kind of code, which picks the symbol.
		/// </summary>
		public ScanCodeKind Kind { get; }

		/// <summary>
		/// What scanning the code does, such as "Pay or get paid", in the general scanner, or what the code is, such as "A
		/// person's ID", in a scan for one kind of code.
		/// </summary>
		public string Label => ServiceRef.Localizer[this.labelKey];

		/// <summary>
		/// Creates the line for a kind of code.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <param name="IsGeneralScan">Whether the line is for the general scanner, which says what scanning the code does. A
		/// scan for one kind of code, such as a person's ID for a contract or a payment, only says what the code is, since
		/// scanning it there does something else.</param>
		/// <returns>The line, or <c>null</c> if the kind is not listed on the scanner.</returns>
		public static ScanCodeTypeItem? TryCreate(ScanCodeKind Kind, bool IsGeneralScan)
		{
			string? LabelKey = IsGeneralScan ? Kind switch
			{
				ScanCodeKind.SignIn => nameof(AppResources.ScanKindSignIn),
				ScanCodeKind.Person => nameof(AppResources.ScanKindPerson),
				ScanCodeKind.Payment => nameof(AppResources.ScanKindPayment),
				ScanCodeKind.Contract => nameof(AppResources.ScanKindContract),
				ScanCodeKind.Token => nameof(AppResources.ScanKindToken),
				ScanCodeKind.Thing => nameof(AppResources.ScanKindThing),
				ScanCodeKind.Invitation => nameof(AppResources.ScanKindInvitation),
				_ => null
			} : Kind switch
			{
				ScanCodeKind.SignIn => nameof(AppResources.ScanCodeSignIn),
				ScanCodeKind.Person => nameof(AppResources.ScanCodePerson),
				ScanCodeKind.Payment => nameof(AppResources.ScanCodePayment),
				ScanCodeKind.Contract => nameof(AppResources.ScanCodeContract),
				ScanCodeKind.Token => nameof(AppResources.ScanCodeToken),
				ScanCodeKind.Thing => nameof(AppResources.ScanCodeThing),
				ScanCodeKind.Invitation => nameof(AppResources.ScanCodeInvitation),
				_ => null
			};

			return LabelKey is null ? null : new ScanCodeTypeItem(Kind, LabelKey);
		}

		/// <summary>
		/// Shows the text again in the current language.
		/// </summary>
		internal void RefreshLabel()
		{
			this.OnPropertyChanged(nameof(this.Label));
		}
	}
}
