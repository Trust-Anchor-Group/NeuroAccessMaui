namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// The keys of the main page's tabs, in the order the tab bar shows them, and how a requested tab is found. Use the keys
	/// with <c>MainNavigationArgs.TargetTabKey</c>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class MainTabKeys
	{
		/// <summary>
		/// The Home tab.
		/// </summary>
		public const string Home = "home";

		/// <summary>
		/// The Wallet tab.
		/// </summary>
		public const string Wallet = "wallet";

		/// <summary>
		/// The Scan tab in the middle of the bar. It opens the scanner and is never the selected tab.
		/// </summary>
		public const string Scan = "scan";

		/// <summary>
		/// The Contacts tab.
		/// </summary>
		public const string Contacts = "contacts";

		/// <summary>
		/// The key of the Contracts tab the bar had before. Contracts is no longer a tab: it opens as a page, from Home's
		/// "More in the app". A request for this key opens that page instead of selecting a tab, see
		/// <see cref="OpensContracts"/>.
		/// </summary>
		public const string Contracts = "contracts";

		/// <summary>
		/// The Chats tab.
		/// </summary>
		public const string Chats = "chats";

		/// <summary>
		/// The tabs, in the order the tab bar shows them. A tab's position here is its index.
		/// </summary>
		public static IReadOnlyList<string> Order { get; } = [Home, Wallet, Scan, Contacts, Chats];

		/// <summary>
		/// Checks if a tab runs an action when tapped, instead of showing content.
		/// </summary>
		/// <param name="Key">The tab's key.</param>
		/// <returns>If the tab is an action.</returns>
		public static bool IsAction(string? Key)
		{
			return string.Equals(Key, Scan, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Checks if a requested key asks for the contracts, which were a tab before and now open as a page of their own.
		/// </summary>
		/// <param name="Key">The requested tab's key, if any. Case is ignored.</param>
		/// <returns>If the contracts page should open.</returns>
		public static bool OpensContracts(string? Key)
		{
			return string.Equals(Key?.Trim(), Contracts, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Finds the index of the tab to show for a request. The key is tried first, then the index. A tab that is an action,
		/// an unknown key and an index outside the bar are not shown. The key of the old Contracts tab selects no tab, whatever
		/// the index, since the contracts open as a page instead.
		/// </summary>
		/// <param name="Key">The requested tab's key, if any. Case is ignored.</param>
		/// <param name="Index">The requested tab's index, if any.</param>
		/// <returns>The index of the tab to show, or null to leave the selection as it is.</returns>
		public static int? Resolve(string? Key, int? Index)
		{
			if (OpensContracts(Key))
				return null;

			if (!string.IsNullOrWhiteSpace(Key))
			{
				for (int i = 0; i < Order.Count; i++)
				{
					if (string.Equals(Order[i], Key, StringComparison.OrdinalIgnoreCase) && !IsAction(Order[i]))
						return i;
				}
			}

			if (Index is int Requested && Requested >= 0 && Requested < Order.Count && !IsAction(Order[Requested]))
				return Requested;

			return null;
		}
	}
}
