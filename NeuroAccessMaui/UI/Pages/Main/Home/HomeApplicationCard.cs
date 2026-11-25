using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What Home shows for a sent application for a Personal ID that is not finished: its state on a chip, one line of
	/// news, how far it has come on a step bar, and the button that opens it. The same state also names the row at the
	/// bottom of a verified ID card.
	/// </summary>
	public sealed record HomeApplicationCard
	{
		/// <summary>
		/// Where the application is.
		/// </summary>
		public KycApplicationPhase Phase { get; init; }

		/// <summary>
		/// The stable key of the phase, which keys the card's automation id.
		/// </summary>
		public string StateKey { get; init; } = string.Empty;

		/// <summary>
		/// The state, in words, on the chip, such as "In review".
		/// </summary>
		public string ChipText { get; init; } = string.Empty;

		/// <summary>
		/// The colour of the chip, which is also the colour of the current step.
		/// </summary>
		public Tint ChipTint { get; init; } = Tint.Grey;

		/// <summary>
		/// What last happened to the application, from the app's own record of it, or null.
		/// </summary>
		public string? News { get; init; }

		/// <summary>
		/// If <see cref="News"/> shows.
		/// </summary>
		public bool HasNews => !string.IsNullOrEmpty(this.News);

		/// <summary>
		/// The number of steps on the step bar.
		/// </summary>
		public int StepCount => KycApplicationProgress.StepCount;

		/// <summary>
		/// The step the application is on, counted from 1.
		/// </summary>
		public int Step { get; init; }

		/// <summary>
		/// What screen readers say for the step bar, such as "Step 3 of 4: In review".
		/// </summary>
		public string StepText { get; init; } = string.Empty;

		/// <summary>
		/// The text of the button that opens the application: "Fix it" when it needs changes, else "See application".
		/// </summary>
		public string ActionText { get; init; } = string.Empty;

		/// <summary>
		/// If the button is the main button, because the user has something to do. Otherwise it is a second button.
		/// </summary>
		public bool ActionIsMain { get; init; }

		/// <summary>
		/// Creates what the card shows for an application.
		/// </summary>
		/// <param name="Phase">Where the application is. It must be running.</param>
		/// <param name="News">The line of news, from <see cref="KycApplicationNews.Build"/>, or null.</param>
		/// <param name="AsksUser">If the user has something to do, from <see cref="KycApplicationNews.AsksUser"/>.</param>
		/// <returns>What the card shows.</returns>
		public static HomeApplicationCard From(KycApplicationPhase Phase, string? News, bool AsksUser)
		{
			string? ChipKey = KycApplicationProgress.ChipKey(Phase);

			return new HomeApplicationCard
			{
				Phase = Phase,
				StateKey = KycApplicationProgress.KeyOf(Phase),
				ChipText = ChipKey is null ? string.Empty : Localize(ChipKey, []),
				ChipTint = KycApplicationProgress.TintOf(Phase),
				News = News,
				Step = KycApplicationProgress.StepOf(Phase),
				StepText = KycApplicationProgress.SpokenStep(Phase, Localize),
				ActionText = Phase == KycApplicationPhase.NeedsChanges
					? ServiceRef.Localizer[nameof(AppResources.IdCardFixIt)]
					: ServiceRef.Localizer[nameof(AppResources.HomeApplicationSee)],
				ActionIsMain = AsksUser
			};
		}

		/// <summary>
		/// Gets a localized text by its name, with its values put in, for the KYC rules that name their texts.
		/// </summary>
		/// <param name="Key">The name of the text.</param>
		/// <param name="Arguments">The values, if any.</param>
		/// <returns>The text.</returns>
		public static string Localize(string Key, object[] Arguments)
		{
			return Arguments.Length == 0
				? ServiceRef.Localizer[Key].Value
				: ServiceRef.Localizer[Key, Arguments].Value;
		}
	}
}
