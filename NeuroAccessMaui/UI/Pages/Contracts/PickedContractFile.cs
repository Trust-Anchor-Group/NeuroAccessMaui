namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A file the user chose on the phone for a contract's file parameter, with what the app read about it.
	/// </summary>
	/// <param name="FileName">The file's own name, such as <c>ReferralNote.xml</c>.</param>
	/// <param name="ContentType">The file's content type, from its extension as the Neuron reads it, such as
	/// <c>text/xml</c>.</param>
	/// <param name="Bytes">The file's content, or null when it was too large to read all of it.</param>
	/// <param name="Size">The file's size in bytes, or the bytes read when it was too large and its size isn't known.</param>
	/// <param name="Width">A picture's width in pixels, or null.</param>
	/// <param name="Height">A picture's height in pixels, or null.</param>
	/// <param name="Fit">If the file fits the parameter, or the first thing that doesn't.</param>
	public sealed record PickedContractFile(string FileName, string ContentType, byte[]? Bytes, long Size, int? Width,
		int? Height, ContractFileFit Fit)
	{
		/// <summary>
		/// If the file fits the parameter and all of it was read, so it can be uploaded.
		/// </summary>
		public bool CanUpload => this.Fit == ContractFileFit.Fits && this.Bytes is not null;
	}
}
