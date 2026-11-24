using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A yes-or-no answer, shown as a switch with the label beside it. A required switch must be on, as a consent is.
	/// </summary>
	public sealed partial class BooleanFieldItem : FormFieldItem
	{
		private bool originalIsOn;

		/// <summary>
		/// If the switch is on.
		/// </summary>
		[ObservableProperty]
		private bool isOn;

		/// <summary>
		/// Creates a yes-or-no answer.
		/// </summary>
		/// <param name="Field">The form field.</param>
		/// <param name="Host">The page the answer belongs to.</param>
		public BooleanFieldItem(Field Field, IFormFieldHost Host)
			: base(Field, Host)
		{
			this.Initialize();
		}

		/// <inheritdoc/>
		public override IReadOnlyList<string> CurrentValues
		{
			get
			{
				if (this.IsOn == this.originalIsOn)
					return this.OriginalValues;

				return [this.IsOn ? "true" : "false"];
			}
		}

		/// <inheritdoc/>
		public override string DisplayValue => FormTexts.Get(this.IsOn ? nameof(AppResources.Yes) : nameof(AppResources.No));

		/// <inheritdoc/>
		protected override FormFieldProblem CheckOwn(IReadOnlyList<string> Values)
		{
			return this.IsRequired && !this.IsOn ? FormFieldProblem.RequiredSwitch : FormFieldProblem.None;
		}

		/// <inheritdoc/>
		protected override void ShowValues(IReadOnlyList<string> Values)
		{
			string Value = Values.Count > 0 ? Values[0].Trim() : string.Empty;
			this.IsOn = string.Equals(Value, "true", StringComparison.OrdinalIgnoreCase) || Value == "1";
		}

		/// <inheritdoc/>
		protected override void RememberOriginalState()
		{
			this.originalIsOn = this.IsOn;
		}

		partial void OnIsOnChanged(bool Value)
		{
			this.ValueEdited();
		}
	}
}
