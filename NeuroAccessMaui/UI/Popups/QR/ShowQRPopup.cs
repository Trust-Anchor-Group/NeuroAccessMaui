using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Popups.QR
{
	/// <summary>
	/// Shows a QR code with actions to share the image or copy its link.
	/// </summary>
	public sealed class ShowQRPopup : BottomSheetPopup
	{
		private ShowQRPopup(ShowQRViewModel Model)
		{
			this.BindingContext = Model;
			this.Add(this.CreateHeader(Model.Title, null));

			Microsoft.Maui.Controls.Image Code = new()
			{
				Source = Model.QrCode,
				WidthRequest = Model.QrCodeWidth,
				HeightRequest = Model.QrCodeHeight,
				HorizontalOptions = LayoutOptions.Center
			};
			Code.GestureRecognizers.Add(new TapGestureRecognizer { Command = Model.CopyCommand });
			this.Add(Code);

			this.Add(CreateButton(ServiceRef.Localizer[nameof(AppResources.Share)], "FilledTextButton", Model.ShareQRCommand));
			this.Add(CreateButton(ServiceRef.Localizer[nameof(AppResources.CopyLink)], "OutlinedTextButton", Model.CopyCommand));
		}

		/// <summary>
		/// Opens the sharing sheet for a QR code.
		/// </summary>
		/// <param name="Bytes">The QR image.</param>
		/// <param name="Uri">The link encoded in the image.</param>
		/// <param name="Title">Name of the item being shared, if available.</param>
		/// <returns>A task that completes when the sheet closes.</returns>
		public static Task ShowAsync(byte[] Bytes, string? Uri, string? Title)
		{
			string Heading = string.IsNullOrWhiteSpace(Title) ? ServiceRef.Localizer[nameof(AppResources.Share)] : Title;
			return ShowSheetAsync(new ShowQRPopup(new ShowQRViewModel(Bytes, Uri, Heading)));
		}
	}
}
