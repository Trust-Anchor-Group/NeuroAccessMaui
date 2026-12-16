namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Remembers the logos that have been loaded, within a limit on their number and their bytes, and the addresses whose
	/// logo couldn't be loaded, for a while.
	/// </summary>
	/// <remarks>
	/// When a new logo would pass a limit, the logos remembered longest are forgotten first. A failed address is not tried
	/// again until its wait is over, so a broken logo isn't fetched each time a card shows it. The class is not thread safe;
	/// its owner locks around it. It has no MAUI dependencies, so it can be tested on its own.
	/// </remarks>
	/// <param name="MaxLogos">The most logos remembered.</param>
	/// <param name="MaxBytes">The most bytes of logos remembered. A logo larger than this is not remembered.</param>
	public sealed class LogoMemory(int MaxLogos, long MaxBytes)
	{
		private readonly int maxLogos = MaxLogos;
		private readonly long maxBytes = MaxBytes;
		private readonly Dictionary<string, LogoImage> logos = new(StringComparer.Ordinal);
		private readonly LinkedList<string> order = new();
		private readonly Dictionary<string, DateTime> failedUntil = new(StringComparer.Ordinal);
		private long bytes;

		/// <summary>
		/// The number of logos remembered.
		/// </summary>
		public int Count => this.logos.Count;

		/// <summary>
		/// The bytes of the logos remembered.
		/// </summary>
		public long Bytes => this.bytes;

		/// <summary>
		/// Gets a remembered logo.
		/// </summary>
		/// <param name="Url">The logo's address.</param>
		/// <param name="Logo">The logo, or null when it is not remembered.</param>
		/// <returns>If the logo is remembered.</returns>
		public bool TryGet(string Url, out LogoImage? Logo)
		{
			return this.logos.TryGetValue(Url, out Logo);
		}

		/// <summary>
		/// Checks if an address's logo couldn't be loaded a short while ago, so it shouldn't be tried again yet.
		/// </summary>
		/// <param name="Url">The logo's address.</param>
		/// <param name="Now">The time now, in UTC.</param>
		/// <returns>If the address failed and its wait is not over.</returns>
		public bool HasFailedRecently(string Url, DateTime Now)
		{
			if (!this.failedUntil.TryGetValue(Url, out DateTime Until))
				return false;

			if (Now < Until)
				return true;

			this.failedUntil.Remove(Url);
			return false;
		}

		/// <summary>
		/// Remembers a logo that has loaded, and forgets older logos while the limits are passed.
		/// </summary>
		/// <param name="Url">The logo's address.</param>
		/// <param name="Logo">The logo.</param>
		public void Remember(string Url, LogoImage Logo)
		{
			this.failedUntil.Remove(Url);
			this.Forget(Url);

			if (Logo.Data.Length > this.maxBytes || this.maxLogos <= 0)
				return;

			this.logos[Url] = Logo;
			this.order.AddLast(Url);
			this.bytes += Logo.Data.Length;

			while (this.order.First is LinkedListNode<string> Oldest && (this.logos.Count > this.maxLogos || this.bytes > this.maxBytes))
				this.Forget(Oldest.Value);
		}

		/// <summary>
		/// Remembers that an address's logo couldn't be loaded, so it isn't tried again for a while.
		/// </summary>
		/// <param name="Url">The logo's address.</param>
		/// <param name="Now">The time now, in UTC.</param>
		/// <param name="Wait">How long the address is not tried again: longer for a failure that will last than for one
		/// that may pass soon.</param>
		public void RememberFailure(string Url, DateTime Now, TimeSpan Wait)
		{
			this.failedUntil[Url] = Now + Wait;
		}

		/// <summary>
		/// Forgets a remembered logo, if there is one.
		/// </summary>
		/// <param name="Url">The logo's address.</param>
		private void Forget(string Url)
		{
			if (!this.logos.Remove(Url, out LogoImage? Known))
				return;

			this.bytes -= Known.Data.Length;
			this.order.Remove(Url);
		}
	}
}
