using NeuroAccessMaui.Services.Kyc.ViewModels;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A detail on a form page that was read from the document's chip, shown as a name and a value that can't be changed.
	/// </summary>
	public sealed class KycVerifiedDetailItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycVerifiedDetailItem"/> class.
		/// </summary>
		/// <param name="Field">The read-only field the detail comes from.</param>
		/// <param name="Label">The name of the detail.</param>
		/// <param name="Value">The value, as the user reads it.</param>
		/// <param name="ShowsDivider">If a line separates the detail from the one above it.</param>
		public KycVerifiedDetailItem(ObservableKycField Field, string Label, string Value, bool ShowsDivider)
		{
			this.Field = Field;
			this.Label = Label;
			this.Value = Value;
			this.ShowsDivider = ShowsDivider;
		}

		/// <summary>
		/// Gets the read-only field the detail comes from, which keys the detail's automation id.
		/// </summary>
		public ObservableKycField Field { get; }

		/// <summary>
		/// Gets the name of the detail.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// Gets the value, as the user reads it.
		/// </summary>
		public string Value { get; }

		/// <summary>
		/// Gets a value indicating whether a line separates the detail from the one above it.
		/// </summary>
		public bool ShowsDivider { get; }
	}
}
