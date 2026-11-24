using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Controls.Kit;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A one-line text answer: plain text, a web address, a secret (text-private) or a chat address (jid-single).
	/// </summary>
	/// <remarks>
	/// A secret is typed masked and can be shown with a button. Like every value, it is never logged.
	/// </remarks>
	public sealed partial class TextFieldItem : FormFieldItem
	{
		private string originalText = string.Empty;

		/// <summary>
		/// The text in the input.
		/// </summary>
		[ObservableProperty]
		private string text = string.Empty;

		/// <summary>
		/// If a secret shows as typed rather than masked.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsMasked))]
		[NotifyPropertyChangedFor(nameof(RevealIcon))]
		[NotifyPropertyChangedFor(nameof(RevealText))]
		private bool isRevealed;

		/// <summary>
		/// Creates a one-line text answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		/// <param name="Style">What the text holds.</param>
		public TextFieldItem(Field Field, IFormFieldHost Host, TextFieldStyle Style)
			: base(Field, Host)
		{
			this.Style = Style;
			this.Initialize();
		}

		/// <summary>
		/// What the text holds.
		/// </summary>
		public TextFieldStyle Style { get; }

		/// <summary>
		/// If the answer is a secret.
		/// </summary>
		public bool IsSecret => this.Style == TextFieldStyle.Secret;

		/// <summary>
		/// If the answer is a chat address, with a button that picks a contact.
		/// </summary>
		public bool IsChatAddress => this.Style == TextFieldStyle.ChatAddress;

		/// <summary>
		/// If the input masks what is typed.
		/// </summary>
		public bool IsMasked => this.IsSecret && !this.IsRevealed;

		/// <summary>
		/// If the input suggests words, which it doesn't for secrets and addresses.
		/// </summary>
		public bool SuggestsWords => this.Style == TextFieldStyle.Plain;

		/// <summary>
		/// The keyboard for the input.
		/// </summary>
		public Keyboard Keyboard => this.Style switch
		{
			TextFieldStyle.Web => Keyboard.Url,
			TextFieldStyle.ChatAddress => Keyboard.Email,
			_ => Keyboard.Text
		};

		/// <summary>
		/// The icon of the button that shows or hides a secret.
		/// </summary>
		public Geometry RevealIcon => this.IsRevealed ? KitIcons.EyeOff : KitIcons.Eye;

		/// <summary>
		/// What the button that shows or hides a secret says.
		/// </summary>
		public string RevealText => FormTexts.Get(this.IsRevealed ? nameof(AppResources.FormHideSecret) : nameof(AppResources.FormShowSecret));

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Text == this.originalText)
					return this.OriginalValues;

				return string.IsNullOrEmpty(this.Text) ? [] : [this.Text];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.IsSecret && !string.IsNullOrEmpty(this.Text) ? "••••••••" : this.Text;

		/// <summary>
		/// Shows or hides a secret.
		/// </summary>
		[RelayCommand]
		private void ToggleReveal()
		{
			this.IsRevealed = !this.IsRevealed;
		}

		/// <summary>
		/// Lets the user pick a contact, or scan their code, and puts their chat address in the input.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task PickContactAsync()
		{
			string? Address = await this.Host.PickChatAddressAsync();
			if (!string.IsNullOrEmpty(Address))
				this.Text = Address;
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			this.Text = string.Join("\n", Values);
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalText = this.Text;
		}

		partial void OnTextChanged(string Value)
		{
			this.ValueEdited();
		}
	}
}
