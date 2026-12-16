using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A colour (xdc:color or xdc:colorAlpha), shown as a swatch and its code, and picked in a sheet with a code field. It goes
	/// back as six or eight hexadecimal digits, as the form expects.
	/// </summary>
	public sealed partial class ColorFieldItem : FormFieldItem
	{
		private string originalHex = string.Empty;

		/// <summary>
		/// The colour code, without a #.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChooserText))]
		[NotifyPropertyChangedFor(nameof(Swatch))]
		[NotifyPropertyChangedFor(nameof(HasSwatch))]
		private string hex = string.Empty;

		/// <summary>
		/// Creates a colour answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		/// <param name="HasAlpha">If the colour has opacity, sent as eight digits.</param>
		public ColorFieldItem(Field Field, IFormFieldHost Host, bool HasAlpha)
			: base(Field, Host)
		{
			this.HasAlpha = HasAlpha;
			this.Initialize();
		}

		/// <summary>
		/// If the colour has opacity, sent as eight digits.
		/// </summary>
		public bool HasAlpha { get; }

		/// <summary>
		/// The colour code as shown, with a #, or "Choose" when there is none.
		/// </summary>
		public override string ChooserText => this.Hex.Length > 0 ? "#" + this.Hex : FormTexts.Get(nameof(AppResources.FormChoose));

		/// <summary>
		/// If the code is a colour, so the swatch shows it.
		/// </summary>
		public bool HasSwatch => FormColor.TryParse(this.Hex, this.HasAlpha, out _);

		/// <summary>
		/// The colour for the swatch, or null when the code isn't a colour.
		/// </summary>
		public Color? Swatch => FormColor.TryParse(this.Hex, this.HasAlpha, out FormColor Value)
			? Color.FromRgba(Value.Red, Value.Green, Value.Blue, Value.Alpha)
			: null;

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.Hex == this.originalHex)
					return this.OriginalValues;

				return this.Hex.Length == 0 ? [] : [this.Hex];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => this.Hex.Length > 0 ? "#" + this.Hex : string.Empty;

		/// <summary>
		/// Opens the colour sheet.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenPickerAsync()
		{
			string? Picked = await FormColorSheet.PickAsync(this.Label, this.Hex, this.HasAlpha);
			if (Picked is null)
				return;

			// The sheet writes codes in upper case; the same colour keeps the code as the form wrote it, so it isn't a change.
			if (FormColor.IsSame(Picked, this.originalHex, this.HasAlpha))
				Picked = this.originalHex;
			else if (FormColor.IsSame(Picked, this.Hex, this.HasAlpha))
				Picked = this.Hex;

			if (Picked != this.Hex)
				this.Hex = Picked;
		}

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			if (this.Hex.Length == 0)
				return this.IsRequired ? FormFieldProblem.Required : FormFieldProblem.None;

			return FormColor.TryParse(this.Hex, this.HasAlpha, out _) ? FormFieldProblem.None : FormFieldProblem.Color;
		}

		/// <inheritdoc/>
		protected override string MessageFor(FormFieldProblem Problem, int Count)
		{
			if (Problem == FormFieldProblem.Color)
				return FormTexts.Get(this.HasAlpha ? nameof(AppResources.FormErrorColorAlpha) : nameof(AppResources.FormErrorColor));

			return base.MessageFor(Problem, Count);
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			string Value = Values.Count > 0 ? Values[0].Trim() : string.Empty;
			this.Hex = Value.StartsWith('#') ? Value[1..] : Value;
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalHex = this.Hex;
		}

		partial void OnHexChanged(string Value)
		{
			this.ValueEdited();
		}
	}
}
