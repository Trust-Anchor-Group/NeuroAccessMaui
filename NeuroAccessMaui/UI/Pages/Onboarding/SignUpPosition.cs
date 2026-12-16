namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Where the user is in a flow of steps, such as "step 2 of 4", for the bar of steps in the page header.
	/// </summary>
	/// <param name="Index">The number of the step shown, from 1, or 0 when the step is not part of the bar.</param>
	/// <param name="Count">The number of steps in the bar, or 0 when there is no bar.</param>
	public readonly record struct SignUpPosition(int Index, int Count)
	{
		/// <summary>
		/// No bar of steps.
		/// </summary>
		public static SignUpPosition None => new(0, 0);

		/// <summary>
		/// If the bar of steps is shown: the step is part of it, and it has at least two steps.
		/// </summary>
		public bool IsShown => this.Count >= 2 && this.Index >= 1 && this.Index <= this.Count;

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
		private static int PartOf(OnboardingStep Step)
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
