using System;
using System.ComponentModel;
using System.Threading.Tasks;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Page that confirms the phone number and the email address an application for an ID sends, with a code each, right
	/// before the application is sent. The logic is in <see cref="KycConfirmContactViewModel"/>.
	/// </summary>
	/// <remarks>
	/// The code-behind only draws the code's boxes and moves the focus to the hidden entry that takes what is typed.
	/// </remarks>
	public partial class KycConfirmContactPage : BaseContentPage
	{
		private readonly Border[] cells;
		private readonly Label[] digits;

		/// <summary>
		/// Creates the page, with the phone number and email address from the latest navigation arguments.
		/// </summary>
		public KycConfirmContactPage()
		{
			KycConfirmContactViewModel ViewModel = new(ServiceRef.NavigationService.PopLatestArgs<KycConfirmContactNavigationArgs>());
			this.ContentPageModel = ViewModel;
			this.InitializeComponent();

			this.cells = [this.Cell1, this.Cell2, this.Cell3, this.Cell4, this.Cell5, this.Cell6];
			this.digits = [this.Digit1, this.Digit2, this.Digit3, this.Digit4, this.Digit5, this.Digit6];

			ViewModel.PropertyChanged += this.ViewModel_PropertyChanged;
			this.Refresh();
		}

		/// <summary>
		/// Gets the view model created by the constructor.
		/// </summary>
		private KycConfirmContactViewModel? PageModel => this.BindingContext as KycConfirmContactViewModel;

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			KycConfirmContactViewModel? Model = this.PageModel;
			if (Model is not null)
				Model.PropertyChanged -= this.ViewModel_PropertyChanged;

			await base.OnDisposeAsync();
		}

		private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			if (E.PropertyName is nameof(KycConfirmContactViewModel.NeedsNewCode) or
				nameof(KycConfirmContactViewModel.CodeName) or
				nameof(KycConfirmContactViewModel.CodeHint))
			{
				// Also after a language change, so the boxes' spoken name and hint follow it.
				this.Refresh();
			}
			else if (E.PropertyName == nameof(KycConfirmContactViewModel.IsCodeSent) && this.PageModel?.IsCodeSent == true)
			{
				// A code has just been sent: the keyboard opens for it.
				this.Dispatcher.Dispatch(() => this.CodeInput.Focus());
			}
		}

		private void CodeInput_TextChanged(object? Sender, TextChangedEventArgs E)
		{
			this.Refresh();

			if (CodeEntryRules.IsComplete(CodeEntryRules.Clean(E.NewTextValue)))
				this.CodeInput.Unfocus();
		}

		private void CodeInput_FocusChanged(object? Sender, FocusEventArgs E)
		{
			this.Refresh();
		}

		private void DigitsGrid_Tapped(object? Sender, TappedEventArgs E)
		{
			this.CodeInput.Focus();
		}

		/// <summary>
		/// Draws the digits in their boxes. The box for the next digit is marked while the entry has the focus, and every box is
		/// marked when the code is of no more use; the message under the boxes says why. The boxes' spoken name says what has
		/// been typed, since they are the one stop screen readers get, and their hint says that activating them opens the
		/// keyboard.
		/// </summary>
		private void Refresh()
		{
			if (this.cells is null || this.digits is null)
				return;

			KycConfirmContactViewModel? Model = this.PageModel;
			string Code = CodeEntryRules.Clean(this.CodeInput.Text);
			bool NeedsNewCode = Model?.NeedsNewCode ?? false;
			int Next = this.CodeInput.IsFocused && Code.Length < this.cells.Length ? Code.Length : -1;

			for (int i = 0; i < this.cells.Length; i++)
			{
				bool IsMarked = NeedsNewCode || i == Next;
				string StrokeKey = NeedsNewCode ? "TnPDangerContentWL" : i == Next ? "ButtonAccessPrimarybgWL" : "SurfaceDividerWL";

				this.digits[i].Text = i < Code.Length ? Code.Substring(i, 1) : string.Empty;
				this.cells[i].SetDynamicResource(Border.StrokeProperty, StrokeKey);
				this.cells[i].SetDynamicResource(Border.StrokeThicknessProperty, IsMarked ? "MediumStrokeThickness" : "ThinStrokeThickness");
			}

			string Name = Model?.CodeName ?? string.Empty;
			string Hint = Model?.CodeHint ?? string.Empty;
			SemanticProperties.SetDescription(this.DigitsGrid, Code.Length == 0 ? Name : Name + ", " + string.Join(" ", Code.ToCharArray()));
			SemanticProperties.SetHint(this.DigitsGrid, Hint);
		}
	}
}
