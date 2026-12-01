using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// Reads what Home shows about the user's latest application for a Personal ID: the row at the bottom of the ID card,
	/// and the item under Needs you when it needs changes.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The row's state comes from the application's facts on the ID card (<see cref="IdCard.Application"/>), decided by
	/// <see cref="IdApplicationRowMapper"/>. An application that was not approved shows until the user opens it once from
	/// its row; the phone remembers that per application, by <see cref="MarkOpenedAsync"/>.
	/// </para>
	/// <para>
	/// For an application that is not sent, the row names the next step: the first page of the form the user has not
	/// finished. The form is read only when the application changed, so it is not read again on every refresh.
	/// </para>
	/// </remarks>
	public sealed class HomeApplicationReader
	{
		/// <summary>
		/// The start of the key under which the phone remembers that the user opened an application that ended without an ID:
		/// it was not approved, or it ran out of time. The application's identifier follows. The key keeps its first name, so
		/// what the phone remembered stays valid.
		/// </summary>
		private const string openedKeyPrefix = "Home.NotApprovedApplicationOpened.";

		/// <summary>
		/// The next step of the application that is not sent, as last read from its form, and what it was read for.
		/// </summary>
		private volatile NextStepName? nextStep;

		/// <summary>
		/// Reads what Home shows about the application the ID card knows.
		/// </summary>
		/// <param name="Card">The ID card, as just worked out.</param>
		/// <returns>What Home shows: the row, if one shows, and the item under Needs you, if the application needs changes.</returns>
		public async Task<HomeApplicationView> ReadAsync(IdCard Card)
		{
			ArgumentNullException.ThrowIfNull(Card);

			// Before the user has finished signing up, the ID card leads there, as before.
			if (Card.NeedsOnboarding)
				return HomeApplicationView.None;

			IdApplicationFacts Facts = Card.Application;
			if (IdApplicationRowMapper.GoesAwayWhenOpened(Facts))
				Facts = Facts with { OpenedAfterEnd = await IsOpenedAsync(Card.ApplicationId) };

			// Changes asked for go under Needs you, also when the application is the ID in use, which has no row.
			NeedsYouItem? Item = IdApplicationRowMapper.NeedsChanges(Facts) ? NeedsYouItemOf(Card) : null;

			IdApplicationRowState State = IdApplicationRowMapper.Map(Facts);
			if (State == IdApplicationRowState.None)
				return new HomeApplicationView(null, Item);

			string? NextStep = State == IdApplicationRowState.NotSent ? await this.NextStepOfAsync(Card.Reference) : null;
			HomeApplicationRow Row = HomeApplicationRow.From(State, Card.State, NextStep, Card.ApplicationId);

			return new HomeApplicationView(Row, Item);
		}

		/// <summary>
		/// Remembers that the user opened an application that was not approved from its row, so the row goes away.
		/// </summary>
		/// <param name="Row">The row the user tapped.</param>
		/// <returns>A task that completes when the phone remembers it.</returns>
		public async Task MarkOpenedAsync(HomeApplicationRow Row)
		{
			ArgumentNullException.ThrowIfNull(Row);

			if (Row.State is not (IdApplicationRowState.NotApproved or IdApplicationRowState.RanOutOfTime) ||
				string.IsNullOrWhiteSpace(Row.ApplicationId))
				return;

			try
			{
				await ServiceRef.SettingsService.SaveState(OpenedKeyOf(Row.ApplicationId), true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Checks if the user has opened an application that was not approved from its row.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application, if known.</param>
		/// <returns>If the user has opened it. An application without an identifier never counts as opened.</returns>
		private static async Task<bool> IsOpenedAsync(string? ApplicationId)
		{
			if (string.IsNullOrWhiteSpace(ApplicationId))
				return false;

			try
			{
				return await ServiceRef.SettingsService.RestoreBoolState(OpenedKeyOf(ApplicationId), false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Gets the key under which the phone remembers that the user opened an application.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The key.</returns>
		private static string OpenedKeyOf(string ApplicationId)
		{
			return openedKeyPrefix + ApplicationId.Trim().ToLowerInvariant();
		}

		/// <summary>
		/// Makes the item under Needs you for an application that needs changes, with the reviewer's reason as the status page
		/// gives it.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <returns>The item.</returns>
		private static NeedsYouItem NeedsYouItemOf(IdCard Card)
		{
			ApplicationReview? Review = Card.Reference?.ApplicationReview;
			KycApplicationNewsFacts Facts = new()
			{
				Phase = KycApplicationPhase.NeedsChanges,
				Reason = ReasonOf(Review)
			};

			string? News = KycApplicationNews.Build(Facts, Localize);

			return NeedsYouItem.ForApplication(ServiceRef.Localizer[nameof(AppResources.IdCardNeedsChangesTitle)], News, Review?.ReceivedUtc);
		}

		/// <summary>
		/// Gets the reviewer's reason for asking for changes, as the status page shows it.
		/// </summary>
		/// <param name="Review">The review stored with the application, if any.</param>
		/// <returns>The reason, or null when the review gives none.</returns>
		private static string? ReasonOf(ApplicationReview? Review)
		{
			if (Review is null)
				return null;

			KycNeedsChangesList Changes = KycNeedsChanges.Build(Review, Mapping => null, Mapping => false);
			return KycApplicationNews.ReasonOf(Changes.Items.Select(Item => (string?)Item.Description).ToList(), Changes.Message);
		}

		/// <summary>
		/// Gets the next step of an application that is not sent, as it reads inside a sentence: the title of the first page
		/// of the form the user has not finished. The form is read again only when the application changed.
		/// </summary>
		/// <param name="Reference">The application on the phone, if any.</param>
		/// <returns>The next step, or null when it can't be told.</returns>
		private async Task<string?> NextStepOfAsync(KycReference? Reference)
		{
			if (Reference is null)
				return null;

			string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			string Key = string.Join("|", Reference.ObjectId ?? string.Empty,
				Reference.Version.ToString(CultureInfo.InvariantCulture),
				Reference.UpdatedUtc.Ticks.ToString(CultureInfo.InvariantCulture), Language);

			NextStepName? Kept = this.nextStep;
			if (Kept is not null && string.Equals(Kept.Key, Key, StringComparison.Ordinal))
				return Kept.Name;

			string? Name = null;

			try
			{
				KycProcess? Process = await Reference.GetProcess(Language);
				if (Process is not null)
				{
					List<IdApplicationDraftPage> Pages = Process.Pages.Select(Page => DraftPageOf(Process, Page, Language)).ToList();
					string? Title = IdApplicationRowMapper.NextPageTitle(Pages);

					if (Title is not null)
						Name = KycApplicationNews.InSentence(Title, LocalizationManager.Current.CurrentCulture);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			this.nextStep = new NextStepName(Key, Name);
			return Name;
		}

		/// <summary>
		/// Gets a page of the form as the row sees it: its title, if the form shows it, and if every detail it shows and
		/// requires has a value. Reading the values changes nothing in the form.
		/// </summary>
		/// <param name="Process">The form, with the values filled in so far.</param>
		/// <param name="Page">The page.</param>
		/// <param name="Language">The user's language.</param>
		/// <returns>The page.</returns>
		private static IdApplicationDraftPage DraftPageOf(KycProcess Process, KycPage Page, string Language)
		{
			IEnumerable<ObservableKycField> Fields = Page.AllFields
				.Where(Field => Field.IsVisible)
				.Concat(Page.AllSections
					.Where(Section => Section.IsVisible)
					.SelectMany(Section => Section.AllFields.Where(Field => Field.IsVisible)));

			bool IsFinished = Fields.All(Field => !Field.Required || !string.IsNullOrWhiteSpace(Field.StringValue));

			return new IdApplicationDraftPage(Page.Title?.Get(Language), Page.IsVisible(Process.Values), IsFinished);
		}

		/// <summary>
		/// Gets a localized text by its name, with its values put in, for the KYC rules that name their texts.
		/// </summary>
		/// <param name="Key">The name of the text.</param>
		/// <param name="Arguments">The values, if any.</param>
		/// <returns>The text.</returns>
		private static string Localize(string Key, object[] Arguments)
		{
			return Arguments.Length == 0
				? ServiceRef.Localizer[Key].Value
				: ServiceRef.Localizer[Key, Arguments].Value;
		}

		/// <summary>
		/// The next step of an application that is not sent, and what it was read for.
		/// </summary>
		/// <param name="Key">The application, its version and the language it was read for.</param>
		/// <param name="Name">The next step, or null when it can't be told.</param>
		private sealed record NextStepName(string Key, string? Name);
	}
}
