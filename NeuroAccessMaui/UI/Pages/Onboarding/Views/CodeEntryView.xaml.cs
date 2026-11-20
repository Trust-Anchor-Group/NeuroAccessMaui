using System;
using System.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace NeuroAccessMaui.UI.Pages.Onboarding.Views
{
	/// <summary>
	/// The entry of a code sent by text message or email: where the code went, six boxes for its digits, what became of the
	/// check, and a new code once the wait is over. Its binding context is the step's <see cref="CodeStepViewModel"/>.
	/// </summary>
	/// <remarks>
	/// The step that shows the entry gives its parts automation ids on the properties that end in <c>AutomationId</c>, which
	/// pass them on with <see cref="KitAutomation.Forward"/>. The code-behind only draws the boxes and moves the focus to the
	/// hidden entry that takes what is typed.
	/// </remarks>
	public partial class CodeEntryView : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="TitleAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleAutomationIdProperty = CreateIdProperty(nameof(TitleAutomationId), View => View.TitleLabel);

		/// <summary>
		/// Identifies the <see cref="ChangeAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ChangeAutomationIdProperty = CreateIdProperty(nameof(ChangeAutomationId), View => View.ChangeButton);

		/// <summary>
		/// Identifies the <see cref="DigitsAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DigitsAutomationIdProperty = CreateIdProperty(nameof(DigitsAutomationId), View => View.DigitsGrid);

		/// <summary>
		/// Identifies the <see cref="InputAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty InputAutomationIdProperty = CreateIdProperty(nameof(InputAutomationId), View => View.CodeInput);

		/// <summary>
		/// Identifies the <see cref="CheckingAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CheckingAutomationIdProperty = CreateIdProperty(nameof(CheckingAutomationId), View => View.CheckingRow);

		/// <summary>
		/// Identifies the <see cref="WrongAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty WrongAutomationIdProperty = CreateIdProperty(nameof(WrongAutomationId), View => View.WrongBanner);

		/// <summary>
		/// Identifies the <see cref="ExpiredAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ExpiredAutomationIdProperty = CreateIdProperty(nameof(ExpiredAutomationId), View => View.ExpiredBanner);

		/// <summary>
		/// Identifies the <see cref="FailedAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty FailedAutomationIdProperty = CreateIdProperty(nameof(FailedAutomationId), View => View.FailedBanner);

		/// <summary>
		/// Identifies the <see cref="VerifyAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty VerifyAutomationIdProperty = CreateIdProperty(nameof(VerifyAutomationId), View => View.VerifyButton);

		/// <summary>
		/// Identifies the <see cref="WaitAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty WaitAutomationIdProperty = CreateIdProperty(nameof(WaitAutomationId), View => View.WaitRow);

		/// <summary>
		/// Identifies the <see cref="ResendAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ResendAutomationIdProperty = CreateIdProperty(nameof(ResendAutomationId), View => View.ResendButton);

		private readonly Border[] cells;
		private readonly Label[] digits;
		private CodeStepViewModel? viewModel;

		/// <summary>
		/// Creates the entry of a code.
		/// </summary>
		public CodeEntryView()
		{
			this.InitializeComponent();

			this.cells = [this.Cell1, this.Cell2, this.Cell3, this.Cell4, this.Cell5, this.Cell6];
			this.digits = [this.Digit1, this.Digit2, this.Digit3, this.Digit4, this.Digit5, this.Digit6];

			this.BindingContextChanged += this.CodeEntryView_BindingContextChanged;
			this.Refresh();
		}

		/// <summary>
		/// The automation id of the title, from <c>AutomationIds</c>.
		/// </summary>
		public string? TitleAutomationId
		{
			get => (string?)this.GetValue(TitleAutomationIdProperty);
			set => this.SetValue(TitleAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the link that goes back to change the phone number or email address.
		/// </summary>
		public string? ChangeAutomationId
		{
			get => (string?)this.GetValue(ChangeAutomationIdProperty);
			set => this.SetValue(ChangeAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the six boxes, which a tap focuses for typing.
		/// </summary>
		public string? DigitsAutomationId
		{
			get => (string?)this.GetValue(DigitsAutomationIdProperty);
			set => this.SetValue(DigitsAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the hidden entry that takes what is typed.
		/// </summary>
		public string? InputAutomationId
		{
			get => (string?)this.GetValue(InputAutomationIdProperty);
			set => this.SetValue(InputAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the line shown while the code is checked.
		/// </summary>
		public string? CheckingAutomationId
		{
			get => (string?)this.GetValue(CheckingAutomationIdProperty);
			set => this.SetValue(CheckingAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the message shown when the code was wrong.
		/// </summary>
		public string? WrongAutomationId
		{
			get => (string?)this.GetValue(WrongAutomationIdProperty);
			set => this.SetValue(WrongAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the message shown when no code was waiting.
		/// </summary>
		public string? ExpiredAutomationId
		{
			get => (string?)this.GetValue(ExpiredAutomationIdProperty);
			set => this.SetValue(ExpiredAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the message shown when the code couldn't be checked.
		/// </summary>
		public string? FailedAutomationId
		{
			get => (string?)this.GetValue(FailedAutomationIdProperty);
			set => this.SetValue(FailedAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the button that checks the code.
		/// </summary>
		public string? VerifyAutomationId
		{
			get => (string?)this.GetValue(VerifyAutomationIdProperty);
			set => this.SetValue(VerifyAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the line that says how long the user waits for a new code.
		/// </summary>
		public string? WaitAutomationId
		{
			get => (string?)this.GetValue(WaitAutomationIdProperty);
			set => this.SetValue(WaitAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the button that asks for a new code.
		/// </summary>
		public string? ResendAutomationId
		{
			get => (string?)this.GetValue(ResendAutomationIdProperty);
			set => this.SetValue(ResendAutomationIdProperty, value);
		}

		/// <summary>
		/// Creates a property that passes an automation id on to one part of the entry.
		/// </summary>
		/// <param name="Name">The name of the property.</param>
		/// <param name="Part">Gets the part that takes the id.</param>
		/// <returns>The property.</returns>
		private static BindableProperty CreateIdProperty(string Name, Func<CodeEntryView, Element> Part)
		{
			return BindableProperty.Create(
				Name,
				typeof(string),
				typeof(CodeEntryView),
				null,
				propertyChanged: (Bindable, OldValue, NewValue) => KitAutomation.Forward(Part((CodeEntryView)Bindable), NewValue as string));
		}

		private void CodeEntryView_BindingContextChanged(object? Sender, EventArgs E)
		{
			if (this.viewModel is not null)
				this.viewModel.PropertyChanged -= this.ViewModel_PropertyChanged;

			this.viewModel = this.BindingContext as CodeStepViewModel;

			if (this.viewModel is not null)
				this.viewModel.PropertyChanged += this.ViewModel_PropertyChanged;

			this.Refresh();
		}

		private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			if (E.PropertyName is nameof(CodeStepViewModel.NeedsNewCode) or nameof(CodeStepViewModel.CodeName) or nameof(CodeStepViewModel.CodeHint))
			{
				// Also after a language change, so the boxes' spoken name and hint follow it.
				this.Refresh();
			}
			else if (E.PropertyName == nameof(CodeStepViewModel.IsCodeSent) && this.viewModel?.IsCodeSent == true)
			{
				// A code has just been sent: the keyboard opens for it once the entry shows.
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
			string Code = CodeEntryRules.Clean(this.CodeInput.Text);
			bool NeedsNewCode = this.viewModel?.NeedsNewCode ?? false;
			int Next = this.CodeInput.IsFocused && Code.Length < this.cells.Length ? Code.Length : -1;

			for (int i = 0; i < this.cells.Length; i++)
			{
				bool IsMarked = NeedsNewCode || i == Next;
				string StrokeKey = NeedsNewCode ? "TnPDangerContentWL" : i == Next ? "ButtonAccessPrimarybgWL" : "SurfaceDividerWL";

				this.digits[i].Text = i < Code.Length ? Code.Substring(i, 1) : string.Empty;
				this.cells[i].SetDynamicResource(Border.StrokeProperty, StrokeKey);
				this.cells[i].SetDynamicResource(Border.StrokeThicknessProperty, IsMarked ? "MediumStrokeThickness" : "ThinStrokeThickness");
			}

			string Name = this.viewModel?.CodeName ?? ServiceRef.Localizer[nameof(AppResources.SignUpCodeLabel)];
			string Hint = this.viewModel?.CodeHint ?? ServiceRef.Localizer[nameof(AppResources.SignUpCodeHint)];
			SemanticProperties.SetDescription(this.DigitsGrid, Code.Length == 0 ? Name : Name + ", " + string.Join(" ", Code.ToCharArray()));
			SemanticProperties.SetHint(this.DigitsGrid, Hint);
		}
	}
}
