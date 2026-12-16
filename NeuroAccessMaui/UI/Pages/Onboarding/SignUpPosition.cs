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
	}
}
