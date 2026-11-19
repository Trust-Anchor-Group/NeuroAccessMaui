namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// The result of reading a text as a number.
	/// </summary>
	/// <param name="Status">What the text is.</param>
	/// <param name="Value">The number, when the text is one. It is zero otherwise.</param>
	/// <param name="Decimals">The number of decimals the text has, when it is a number.</param>
	public readonly record struct NumberReading(NumberReadingStatus Status, decimal Value, int Decimals)
	{
		/// <summary>
		/// If the text is a number.
		/// </summary>
		public bool IsNumber => this.Status == NumberReadingStatus.Number;
	}
}
