using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet that asks before the app asks someone, or several people, to show their ID. It says that the request carries
	/// the user's whole ID, and lists what they get, as the sheets that share the user's ID do. A payment's own sheet also
	/// says that the payment waits until the recipient has answered. Continue is the one main action, and the caller then
	/// asks the user to confirm who they are. Nothing is sent from here.
	/// </summary>
	public sealed class IdRequestSheet : OwnIdSheet
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message.</param>
		/// <param name="Wording">Which words the sheet uses.</param>
		/// <param name="Name">The cleaned name of the one asked, if any.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="Identity">The user's ID, which the request carries.</param>
		/// <param name="AddsContact">If the request also asks to add the one asked as a contact.</param>
		private IdRequestSheet(bool ForPayment, IdRequestWording Wording, string? Name, int Count, LegalIdentity? Identity, bool AddsContact)
		{
			this.Add(this.CreateHeader(AddsContact ? AddContactTitleOf(Name) : TitleOf(ForPayment, Wording, Name, Count), null));

			string Body = ForPayment
				? ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentBody)].Value
				: AddsContact
				? ServiceRef.Localizer[nameof(AppResources.IdRequestAddContactBody)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdRequestBody)].Value;

			Label BodyLabel = CreateText(Body, "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			IReadOnlyList<IdDetail> Details = IdDetail.SharedBy(Identity);
			Border? Shared = null;

			if (Details.Count > 0)
			{
				this.Add(CreateWhatTheyGetHeading());

				Shared = CreateWhatTheyGet(Details);
				this.Add(Shared);
			}

			// Going on is the one main action, and fills the width.
			TextButton Continue = CreateButton(ServiceRef.Localizer[nameof(AppResources.Continue)], "FilledTextButton",
				new AsyncRelayCommand(this.ContinueAsync));
			this.Add(Continue);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			this.Add(Cancel);

			if (ForPayment)
			{
				this.AutomationId = AutomationIds.PopupIdentityPaymentrequest;
				Continue.AutomationId = AutomationIds.ButtonIdentityPaymentrequestContinue;
				Cancel.AutomationId = AutomationIds.ButtonIdentityPaymentrequestCancel;

				if (Shared is not null)
					Shared.AutomationId = AutomationIds.ControlIdentityPaymentrequestShared;
			}
			else
			{
				this.AutomationId = AutomationIds.PopupIdentityRequest;
				Continue.AutomationId = AutomationIds.ButtonIdentityRequestContinue;
				Cancel.AutomationId = AutomationIds.ButtonIdentityRequestCancel;

				if (Shared is not null)
					Shared.AutomationId = AutomationIds.ControlIdentityRequestShared;
			}
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message.</param>
		/// <param name="Wording">Which words the sheet uses, from <see cref="IdRequestRules.WordingFor"/>.</param>
		/// <param name="Name">The cleaned name of the one asked, if any.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="Identity">The user's ID, whose details the sheet lists.</param>
		/// <param name="AddsContact">If the request also asks to add the one asked as a contact, which the sheet then says.</param>
		/// <returns>If the user chose to go on. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(bool ForPayment, IdRequestWording Wording, string? Name, int Count, LegalIdentity? Identity,
			bool AddsContact = false)
		{
			IdRequestSheet Sheet = new(ForPayment, Wording, Name, Count, Identity, AddsContact);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Gets the sheet's title, which names who is asked when the app knows.
		/// </summary>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message.</param>
		/// <param name="Wording">Which words the sheet uses.</param>
		/// <param name="Name">The cleaned name of the one asked, if any.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <returns>The title.</returns>
		private static string TitleOf(bool ForPayment, IdRequestWording Wording, string? Name, int Count)
		{
			return Wording switch
			{
				IdRequestWording.Named => ServiceRef.Localizer[nameof(AppResources.IdRequestTitle), Name ?? string.Empty].Value,
				IdRequestWording.Payment => Name is null
					? ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentTitleUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentTitle), Name].Value,
				IdRequestWording.Many => ServiceRef.Localizer[nameof(AppResources.IdRequestTitleMany), Count].Value,
				_ => ForPayment
					? ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentTitleUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdRequestTitleUnnamed)].Value
			};
		}

		/// <summary>
		/// Gets the title of the sheet for a request that also asks to add the one asked as a contact, which names them when
		/// the app knows.
		/// </summary>
		/// <param name="Name">The cleaned name of the one asked, if any.</param>
		/// <returns>The title.</returns>
		private static string AddContactTitleOf(string? Name)
		{
			return Name is null
				? ServiceRef.Localizer[nameof(AppResources.IdRequestAddContactTitleUnnamed)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdRequestAddContactTitle), Name].Value;
		}

		/// <summary>
		/// Notes that the user wants to go on, and closes the sheet. The caller asks for the PIN once the sheet has closed, so
		/// the PIN sheet never opens under this one.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ContinueAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
