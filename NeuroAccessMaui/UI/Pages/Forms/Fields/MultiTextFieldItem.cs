using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A longer text in an editor that grows (text-multi), or several chat addresses, one on each line (jid-multi). Each line
	/// is one value.
	/// </summary>
	public sealed partial class MultiTextFieldItem : FormFieldItem
	{
		private string originalText = string.Empty;

		/// <summary>
		/// The text in the editor.
		/// </summary>
		[ObservableProperty]
		private string text = string.Empty;

		/// <summary>
		/// Creates a longer text answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		/// <param name="IsChatAddresses">If each line is a chat address, with a button that adds a contact's.</param>
		public MultiTextFieldItem(Field Field, IFormFieldHost Host, bool IsChatAddresses)
			: base(Field, Host)
		{
			this.IsChatAddresses = IsChatAddresses;
			this.Initialize();
		}

		/// <summary>
		/// If each line is a chat address, with a button that adds a contact's.
		/// </summary>
		public bool IsChatAddresses { get; }

		/// <summary>
		/// If the editor suggests words, which it doesn't for addresses.
		/// </summary>
		public bool SuggestsWords => !this.IsChatAddresses;

		/// <summary>
		/// The keyboard for the editor.
		/// </summary>
		public Keyboard Keyboard => this.IsChatAddresses ? Keyboard.Email : Keyboard.Text;

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Text == this.originalText)
					return this.OriginalValues;

				List<string> Lines = [];

				foreach (string Line in this.Text.Split('\n'))
				{
					string Value = Line.TrimEnd('\r');

					if (this.IsChatAddresses)
					{
						Value = Value.Trim();
						if (Value.Length == 0)
							continue;
					}

					Lines.Add(Value);
				}

				while (Lines.Count > 0 && Lines[^1].Length == 0)
					Lines.RemoveAt(Lines.Count - 1);

				return Lines;
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.Text;

		/// <inheritdoc/>
		protected override bool IsMultiValued => true;

		/// <summary>
		/// A longer text isn't checked against the field's pattern line by line as the user types; it is checked off the main
		/// thread a moment after the user stops typing.
		/// </summary>
		protected override bool ChecksWhileTyping => false;

		/// <summary>
		/// Lets the user pick a contact, or scan their code, and adds their chat address on a new line.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task PickContactAsync()
		{
			string? Address = await this.Host.PickChatAddressAsync();
			if (string.IsNullOrEmpty(Address))
				return;

			string Current = this.Text.TrimEnd('\r', '\n');
			this.Text = Current.Length == 0 ? Address : Current + "\n" + Address;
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
