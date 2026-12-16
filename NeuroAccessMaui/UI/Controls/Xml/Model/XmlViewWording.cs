namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// The words <see cref="XmlModelBuilder"/> writes into the details of XML, in the user's language. A text with
	/// <c>{0}</c>, <c>{1}</c> or <c>{2}</c> is a format.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The app fills it from its localized texts.
	/// </remarks>
	public sealed class XmlViewWording
	{
		/// <summary>
		/// The value <c>true</c>, such as "Yes".
		/// </summary>
		public required string Yes { get; init; }

		/// <summary>
		/// The value <c>false</c>, such as "No".
		/// </summary>
		public required string No { get; init; }

		/// <summary>
		/// A long run of base64, from its decoded size, such as "Binary data, {0}".
		/// </summary>
		public required string BinaryData { get; init; }

		/// <summary>
		/// The chip of a long run of base64 that starts like a picture, from its decoded size, such as "Image, {0}".
		/// </summary>
		public required string Picture { get; init; }

		/// <summary>
		/// The chip of a long text, from its number of characters, such as "Text, {0} characters".
		/// </summary>
		public required string LongText { get; init; }

		/// <summary>
		/// The caption of an item of a list, from its label, its number and how many there are, such as "{0} {1} of {2}".
		/// </summary>
		public required string ItemOf { get; init; }

		/// <summary>
		/// The caption under the name of the person who signed in a role, from the role, such as "The {0}".
		/// </summary>
		public required string RoleCaption { get; init; }

		/// <summary>
		/// The value of a role nobody has signed in yet, from the role, such as "When {0} signs".
		/// </summary>
		public required string WhenRoleSigns { get; init; }

		/// <summary>
		/// The word before a negative duration, such as "Negative".
		/// </summary>
		public required string Negative { get; init; }

		/// <summary>
		/// One year, such as "year".
		/// </summary>
		public required string Year { get; init; }

		/// <summary>
		/// Several years, such as "years".
		/// </summary>
		public required string Years { get; init; }

		/// <summary>
		/// One month, such as "month".
		/// </summary>
		public required string Month { get; init; }

		/// <summary>
		/// Several months, such as "months".
		/// </summary>
		public required string Months { get; init; }

		/// <summary>
		/// One day, such as "day".
		/// </summary>
		public required string Day { get; init; }

		/// <summary>
		/// Several days, such as "days".
		/// </summary>
		public required string Days { get; init; }

		/// <summary>
		/// One hour, such as "hour".
		/// </summary>
		public required string Hour { get; init; }

		/// <summary>
		/// Several hours, such as "hours".
		/// </summary>
		public required string Hours { get; init; }

		/// <summary>
		/// One minute, such as "minute".
		/// </summary>
		public required string Minute { get; init; }

		/// <summary>
		/// Several minutes, such as "minutes".
		/// </summary>
		public required string Minutes { get; init; }

		/// <summary>
		/// One second, such as "second".
		/// </summary>
		public required string Second { get; init; }

		/// <summary>
		/// Several seconds, such as "seconds".
		/// </summary>
		public required string Seconds { get; init; }
	}
}
