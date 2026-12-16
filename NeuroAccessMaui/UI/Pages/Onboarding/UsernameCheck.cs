namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What a username the user typed looks like, before the provider is asked if it is free.
	/// </summary>
	public enum UsernameCheck
	{
		/// <summary>
		/// Nothing is typed yet.
		/// </summary>
		Empty,

		/// <summary>
		/// The username can be asked for.
		/// </summary>
		Valid,

		/// <summary>
		/// The username has a space, a sign or a control character that account names can't have.
		/// </summary>
		NotAllowed
	}
}
