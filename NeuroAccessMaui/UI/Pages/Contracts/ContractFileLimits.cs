namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// What a contract's file parameter takes, and how large a file the user's server takes.
	/// </summary>
	/// <param name="ContentType">The content type the parameter takes, such as <c>text/xml</c> or <c>image/*</c>, or null
	/// for any.</param>
	/// <param name="MinSize">The smallest size, in bytes, or null.</param>
	/// <param name="MaxSize">The largest size, in bytes, or null.</param>
	/// <param name="MinWidth">The smallest width of a picture, in pixels, or null.</param>
	/// <param name="MaxWidth">The largest width of a picture, in pixels, or null.</param>
	/// <param name="MinHeight">The smallest height of a picture, in pixels, or null.</param>
	/// <param name="MaxHeight">The largest height of a picture, in pixels, or null.</param>
	/// <param name="ServerMaxSize">The largest file the user's server takes, in bytes, or null when it isn't known.</param>
	public readonly record struct ContractFileLimits(string? ContentType, int? MinSize, int? MaxSize, int? MinWidth,
		int? MaxWidth, int? MinHeight, int? MaxHeight, long? ServerMaxSize)
	{
		/// <summary>
		/// If the parameter limits a picture's width or height.
		/// </summary>
		public bool LimitsPictureSize => this.MinWidth.HasValue || this.MaxWidth.HasValue || this.MinHeight.HasValue ||
			this.MaxHeight.HasValue;

		/// <summary>
		/// The most bytes worth reading from a file: one more than the largest size taken, so a file that is too large is
		/// known to be without reading all of it. Null when nothing limits the size.
		/// </summary>
		public long? ReadLimit
		{
			get
			{
				long? Largest = this.MaxSize;

				if (this.ServerMaxSize is long Server && Server > 0 && (Largest is null || Server < Largest))
					Largest = Server;

				return Largest is long Value ? Value + 1 : null;
			}
		}
	}
}
