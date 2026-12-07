using System.Globalization;
using System.Text;
using System.Windows.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Wallet.TokenEvents.Events;
using NeuroAccessMaui.UI.Pages.Wallet.XmlViewer;
using NeuroFeatures.Events;
using Waher.Content;

namespace NeuroAccessMaui.UI.Pages.Wallet.TokenEvents
{
	/// <summary>
	/// Types of events
	/// </summary>
	public enum EventType
	{
		/// <summary>
		/// Creation of token
		/// </summary>
		Created,

		/// <summary>
		/// Destruction of token
		/// </summary>
		Destroyed,

		/// <summary>
		/// Token transferred to new owner
		/// </summary>
		Transferred,

		/// <summary>
		/// Token donated to new owner
		/// </summary>
		Donated,

		/// <summary>
		/// Text note made by owner at the time.
		/// </summary>
		NoteText,

		/// <summary>
		/// XML note made by owner at the time.
		/// </summary>
		NoteXml,

		/// <summary>
		/// Text note made by an external source at the time.
		/// </summary>
		ExternalNoteText,

		/// <summary>
		/// XML note made by an external source at the time.
		/// </summary>
		ExternalNoteXml,

		/// <summary>
		/// Statemachine killed.
		/// </summary>
		Killed,

		/// <summary>
		/// The token moved to a step, seen live in the app.
		/// </summary>
		Step,
	}

	/// <summary>
	/// Represents a token event.
	/// </summary>
	public abstract class EventItem
	{
		private readonly TokenEvent @event;

		/// <summary>
		/// Represents a token event.
		/// </summary>
		/// <param name="Event">Token event</param>
		public EventItem(TokenEvent Event)
		{
			this.@event = Event;

			this.ViewIdCommand = new Command(async P => await ViewId((string)P));
			this.ViewContractCommand = new Command(async P => await ViewContract((string)P));
			this.ViewSourceCommand = new Command(async P => await this.ViewSource((string)P));
			this.CopyToClipboardCommand = new Command(async P => await CopyToClipboard((string)P));
			this.ViewXmlCommand = new Command(async P => await this.ViewXml((string)P));
		}

		/// <summary>
		/// Token ID
		/// </summary>
		public string TokenId => this.@event.TokenId;

		/// <summary>
		/// Personal
		/// </summary>
		public bool Personal => this.@event.Personal;

		/// <summary>
		/// Timestamp
		/// </summary>
		public DateTime Timestamp => this.@event.Timestamp;

		/// <summary>
		/// The token's name, when the page knows it, for the line under the title of an XML note.
		/// </summary>
		public string? TokenName { get; set; }

		/// <summary>
		/// The time of day the event happened, such as "9:13 PM". The day is the heading above the first event of each day.
		/// </summary>
		public string TimeText => this.Timestamp.ToString("t", LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// When event expires
		/// </summary>
		public DateTime Expires => this.@event.Expires;

		/// <summary>
		/// Required Archiving time (after event expires)
		/// </summary>
		public Duration? ArchiveRequired => this.@event.ArchiveRequired;

		/// <summary>
		/// Optional Archiving time (after required archiving time elapses).
		/// </summary>
		public Duration? ArchiveOptional => this.@event.ArchiveOptional;

		/// <summary>
		/// Type of event.
		/// </summary>
		public abstract EventType Type { get; }

		/// <summary>
		/// The day heading shown above the event when it is the first event of its day, such as "Today", or an empty string.
		/// </summary>
		public string DayText { get; set; } = string.Empty;

		/// <summary>
		/// If the day heading is shown above the event.
		/// </summary>
		public bool ShowsDay => !string.IsNullOrEmpty(this.DayText);

		/// <summary>
		/// The event as a list of one, so the template that adds the day heading can show the event with its own template.
		/// </summary>
		public IReadOnlyList<EventItem> Self => [this];

		/// <summary>
		/// Command executed when the user wants to view an ID
		/// </summary>
		public ICommand ViewIdCommand { get; }

		/// <summary>
		/// Command executed when the user wants to view a smart contract
		/// </summary>
		public ICommand ViewContractCommand { get; }

		/// <summary>
		/// Command executed when the user wants to view the source of an external note
		/// </summary>
		public ICommand ViewSourceCommand { get; }

		/// <summary>
		/// Command executed when the user wants to copy a text note to the clipboard
		/// </summary>
		public ICommand CopyToClipboardCommand { get; }

		/// <summary>
		/// Command executed when the user wants to view an XML note
		/// </summary>
		public ICommand ViewXmlCommand { get; }

		/// <summary>
		/// Creates an Event Item view model for a token event.
		/// </summary>
		/// <param name="Event">Token event.</param>
		/// <returns>View model of token event.</returns>
		public static EventItem Create(TokenEvent Event)
		{
			if (Event is Created Created)
				return new CreatedItem(Created);
			else if (Event is Destroyed Destroyed)
				return new DestroyedItem(Destroyed);
			else if (Event is NoteText NoteText)
				return new NoteTextItem(NoteText);
			else if (Event is NoteXml NoteXml)
				return new NoteXmlItem(NoteXml);
			else if (Event is ExternalNoteText ExternalNoteText)
				return new ExternalNoteTextItem(ExternalNoteText);
			else if (Event is ExternalNoteXml ExternalNoteXml)
				return new ExternalNoteXmlItem(ExternalNoteXml);
			else if (Event is Transferred Transferred)
				return new TransferredItem(Transferred);
			else if (Event is Donated Donated)
				return new DonatedItem(Donated);
			else if (Event is Killed Killed)
				return new KilledItem(Killed);
			else
			{
				return new NoteTextItem(new NoteText()
				{
					ArchiveOptional = Event.ArchiveOptional,
					ArchiveRequired = Event.ArchiveRequired,
					Expires = Event.Expires,
					Personal = Event.Personal,
					Timestamp = Event.Timestamp,
					TokenId = Event.TokenId,
					Note = ServiceRef.Localizer[nameof(AppResources.UnrecognizedEventType)] + " " + Event.GetType().FullName
				});
			}
		}

		/// <summary>
		/// Binds properties
		/// </summary>
		public virtual Task DoBind()
		{
			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows a Legal Identity to the suer.
		/// </summary>
		/// <param name="IdentityId">Identity ID</param>
		public static Task ViewId(string IdentityId)
		{
			return ServiceRef.ContractOrchestratorService.OpenLegalIdentity(IdentityId, ServiceRef.Localizer[nameof(AppResources.PurposeReviewToken)]);
		}

		/// <summary>
		/// Shows a Smart Contract to the user.
		/// </summary>
		/// <param name="ContractId">Contract ID</param>
		public static Task ViewContract(string ContractId)
		{
			return ServiceRef.ContractOrchestratorService.OpenContract(ContractId, ServiceRef.Localizer[nameof(AppResources.PurposeReviewToken)], null);
		}

		/// <summary>
		/// Copies text to the clipboard.
		/// </summary>
		/// <param name="Text">Text to copy.</param>
		public static async Task CopyToClipboard(string Text)
		{
			await Clipboard.SetTextAsync(Text);
			await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.NoteCopiedToClipboard)]);
		}

		/// <summary>
		/// Shows the XML of a note in the app, with the token's name and the note's time under the title.
		/// </summary>
		/// <param name="Xml">XML to show.</param>
		public async Task ViewXml(string Xml)
		{
			try
			{
				CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
				string When = this.Timestamp.ToString("d MMM yyyy", Culture) + ", " + this.Timestamp.ToString("t", Culture);
				string Subtitle = string.IsNullOrEmpty(this.TokenName) ? When : this.TokenName + ", " + When;

				XmlViewerNavigationArgs Args = new(ServiceRef.Localizer[nameof(AppResources.XmlNote)], Subtitle, Xml);
				await ServiceRef.NavigationService.GoToAsync(nameof(XmlViewerPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletXmlNotShownTitle)]);
			}
		}

		/// <summary>
		/// Displays the source of an external note.
		/// </summary>
		/// <param name="Source">Source of external note.</param>
		public async Task ViewSource(string Source)
		{
			try
			{
				int i = Source.IndexOf('@');
				if (i < 0)
				{
					if (Source.IndexOf(':') < 0)
						Source = "https://" + Source;
				}
				else
				{
					string Account = Source[..i];

					if (Guid.TryParse(Account, out _))
						Source = Constants.UriSchemes.IotId + ":" + Source;
					else
					{
						ContactInfo Contact = await ContactInfo.FindByBareJid(Source);
						ChatNavigationArgs Args = new(Contact?.LegalId, Contact?.BareJid ?? Source, Contact?.FriendlyName ?? Source);

						await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), Args, BackMethod.Inherited, Contact?.BareJid ?? Source);
						return;
					}
				}

				await App.OpenUrlAsync(Source);
			}
			catch (Exception Ex)
			{
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertTokenNoteSourceNotOpenedTitle)]);
			}
		}
	}
}
