using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Works out the bar of steps in the onboarding header. The steps the user sees as one are counted once: the phone number
	/// and its code, the email address and its code, the username, and the PIN with the fingerprint. The welcome page, the
	/// page that sets up the ID and the last page are not part of the bar.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. A part is counted when one of its steps is shown, or was shown
	/// before, so the bar shrinks when a step turns out not to be needed, such as the email after a test phone number, but
	/// never forgets a step the user has seen.
	/// </remarks>
	public static class SignUpProgress
	{
		/// <summary>
		/// Gets where a step is in the bar.
		/// </summary>
		/// <param name="Current">The step shown.</param>
		/// <param name="Sequence">The steps of the scenario, in order.</param>
		/// <param name="IsCounted">Tells if a step is counted: it is shown, or was shown before.</param>
		/// <returns>The position, or <see cref="SignUpPosition.None"/> when the step is not part of the bar.</returns>
		public static SignUpPosition Of(OnboardingStep Current, IReadOnlyList<OnboardingStep> Sequence, Func<OnboardingStep, bool> IsCounted)
		{
			int CurrentPart = PartOf(Current);
			if (CurrentPart == 0)
				return SignUpPosition.None;

			List<int> Parts = [];
			foreach (OnboardingStep Step in Sequence)
			{
				int Part = PartOf(Step);
				if (Part == 0 || Parts.Contains(Part))
					continue;

				if (Part == CurrentPart || IsCounted(Step))
					Parts.Add(Part);
			}

			int Index = Parts.IndexOf(CurrentPart);
			if (Index < 0)
				return SignUpPosition.None;

			return new SignUpPosition(Index + 1, Parts.Count);
		}

		/// <summary>
		/// Gets the part of the bar a step belongs to.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>A number for the part, or 0 when the step is not part of the bar.</returns>
		public static int PartOf(OnboardingStep Step)
		{
			return Step switch
			{
				OnboardingStep.ValidatePhone => 1,
				OnboardingStep.ValidateEmail => 2,
				OnboardingStep.NameEntry => 3,
				OnboardingStep.DefinePassword => 4,
				OnboardingStep.Biometrics => 4,
				_ => 0
			};
		}
	}
}
