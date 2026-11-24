namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// A control parameter a thing refused, as its answer names it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The reason is the thing's own words, in English, so it is only logged.
	/// </remarks>
	/// <param name="Var">The parameter's name, which is the field's variable in the control form.</param>
	/// <param name="Text">The thing's reason.</param>
	public sealed class ThingParamError(string Var, string Text)
	{
		/// <summary>
		/// The parameter's name, which is the field's variable in the control form.
		/// </summary>
		public string Var { get; } = Var;

		/// <summary>
		/// The thing's reason, in its own words.
		/// </summary>
		public string Text { get; } = Text;
	}
}
