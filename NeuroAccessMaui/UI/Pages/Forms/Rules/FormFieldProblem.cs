namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// What is wrong with an answer in a form, so the page can say it in the user's language.
	/// </summary>
	public enum FormFieldProblem
	{
		/// <summary>
		/// Nothing is wrong.
		/// </summary>
		None,

		/// <summary>
		/// A required answer is missing.
		/// </summary>
		Required,

		/// <summary>
		/// A required switch is off.
		/// </summary>
		RequiredSwitch,

		/// <summary>
		/// A required choice isn't made.
		/// </summary>
		RequiredChoice,

		/// <summary>
		/// A required date isn't picked.
		/// </summary>
		RequiredDate,

		/// <summary>
		/// A required time isn't picked.
		/// </summary>
		RequiredTime,

		/// <summary>
		/// Only one of the date and the time is picked.
		/// </summary>
		DateAndTime,

		/// <summary>
		/// The answer isn't a number.
		/// </summary>
		Number,

		/// <summary>
		/// The answer isn't a whole number.
		/// </summary>
		WholeNumber,

		/// <summary>
		/// The answer is outside the allowed range.
		/// </summary>
		Range,

		/// <summary>
		/// The answer isn't written the way the form asks.
		/// </summary>
		Format,

		/// <summary>
		/// The answer can't be checked on the phone, because the form's pattern doesn't compile or takes too long.
		/// </summary>
		CantCheck,

		/// <summary>
		/// The answer isn't a chat address.
		/// </summary>
		ChatAddress,

		/// <summary>
		/// The answer isn't a colour code.
		/// </summary>
		Color,

		/// <summary>
		/// The hours, minutes or seconds aren't whole numbers.
		/// </summary>
		Duration,

		/// <summary>
		/// Fewer answers are given than the form needs.
		/// </summary>
		TooFew,

		/// <summary>
		/// More answers are given than the form allows.
		/// </summary>
		TooMany,

		/// <summary>
		/// The answer isn't one of the options.
		/// </summary>
		NotAnOption,

		/// <summary>
		/// The form's own check found a problem this page doesn't know how to name.
		/// </summary>
		Other
	}
}
