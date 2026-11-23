using System.Globalization;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// The rules of the list of contracts: the order of its groups, which groups fold, which count, the chip on each row,
	/// and the numbers and days it shows.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or app services, so unit tests can link it.
	/// </remarks>
	public static class ContractListRules
	{
		/// <summary>
		/// The most contracts that need the user that are counted. Counts above <see cref="MaxShownCount"/> show with a "+".
		/// </summary>
		public const int MaxCounted = 100;

		/// <summary>
		/// The largest count that is shown as it is. Larger counts show as this number and a "+", as on the tab bar.
		/// </summary>
		public const int MaxShownCount = 99;

		/// <summary>
		/// The groups of the list, in the order they are shown: what needs the user, what waits for others, what is active,
		/// and what has ended.
		/// </summary>
		public static IReadOnlyList<ContractListGroup> GroupOrder { get; } =
		[
			ContractListGroup.NeedsAction,
			ContractListGroup.InProgress,
			ContractListGroup.Signed,
			ContractListGroup.Ended
		];

		/// <summary>
		/// Checks if contracts with the same name fold into one row in a group. Only groups where nothing waits for the user
		/// fold, so no contract that needs the user is hidden.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <returns>If contracts with the same name fold.</returns>
		public static bool FoldsSimilar(ContractListGroup Group)
		{
			return Group is ContractListGroup.Signed or ContractListGroup.Ended;
		}

		/// <summary>
		/// Checks if a group is shown as one row that says how many it holds, until the user opens it. Only ended and
		/// declined contracts are.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <returns>If the group starts folded.</returns>
		public static bool IsFoldable(ContractListGroup Group)
		{
			return Group == ContractListGroup.Ended;
		}

		/// <summary>
		/// Checks if a group's heading shows how many it holds. Only the group that needs the user does, matching the count on
		/// Home's Contracts row.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <returns>If the heading shows a count.</returns>
		public static bool ShowsCount(ContractListGroup Group)
		{
			return Group == ContractListGroup.NeedsAction;
		}

		/// <summary>
		/// Gets the stable key of a group, for automation ids.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <returns>The key: needsyou, waiting, active or ended.</returns>
		public static string GroupKey(ContractListGroup Group)
		{
			return Group switch
			{
				ContractListGroup.NeedsAction => "needsyou",
				ContractListGroup.InProgress => "waiting",
				ContractListGroup.Signed => "active",
				ContractListGroup.Ended => "ended",
				_ => ((int)Group).ToString(CultureInfo.InvariantCulture)
			};
		}

		/// <summary>
		/// Gets how many things need the user: contracts to sign or answer, and requests to see one of the user's contracts.
		/// </summary>
		/// <param name="Contracts">The number of contracts that need the user.</param>
		/// <param name="Requests">The number of requests to see a contract that wait for an answer.</param>
		/// <returns>The sum.</returns>
		public static int NeedsYouCount(int Contracts, int Requests)
		{
			return Math.Max(0, Contracts) + Math.Max(0, Requests);
		}

		/// <summary>
		/// Gets a count as the text a heading or row shows it with.
		/// </summary>
		/// <param name="Count">The count.</param>
		/// <param name="HasMore">If more can be loaded, so the count is at least this many.</param>
		/// <param name="Culture">The culture to format the number in.</param>
		/// <returns>The text, such as "3", "10+" or "99+", or null when there is nothing to count.</returns>
		public static string? CountText(int Count, bool HasMore, CultureInfo Culture)
		{
			if (Count <= 0)
				return null;

			if (Count > MaxShownCount)
				return MaxShownCount.ToString(Culture) + "+";

			string Text = Count.ToString(Culture);
			return HasMore ? Text + "+" : Text;
		}

		/// <summary>
		/// Decides what the chip on a contract's row says.
		/// </summary>
		/// <param name="Group">The group the contract is listed under.</param>
		/// <param name="IsLoaded">If the contract has been read, so its state is known.</param>
		/// <param name="HasOpenInvitation">If the user is invited to sign and hasn't answered.</param>
		/// <param name="IsDeletedOnServer">If the contract was deleted on the server.</param>
		/// <param name="IsClosed">If the contract's state ended it: withdrawn, failed, rejected or deleted.</param>
		/// <returns>The kind of chip.</returns>
		public static ContractChipKind GetChipKind(ContractListGroup Group, bool IsLoaded, bool HasOpenInvitation, bool IsDeletedOnServer,
			bool IsClosed)
		{
			switch (Group)
			{
				case ContractListGroup.NeedsAction:
					return HasOpenInvitation ? ContractChipKind.Invitation : ContractChipKind.SignNow;

				case ContractListGroup.InProgress:
					return IsLoaded ? ContractChipKind.State : ContractChipKind.None;

				case ContractListGroup.Signed:
					return ContractChipKind.Signed;

				case ContractListGroup.Ended:
					if (IsDeletedOnServer)
						return ContractChipKind.Deleted;

					if (!IsLoaded)
						return ContractChipKind.None;

					// A contract that ended without being closed ran out: its signing window closed, or its validity did.
					return IsClosed ? ContractChipKind.State : ContractChipKind.Expired;

				default:
					return ContractChipKind.None;
			}
		}

		/// <summary>
		/// Gets the tint of a chip: teal for signed, blue for something to answer, orange for a contract that waits for
		/// others, and grey for one that has ended.
		/// </summary>
		/// <param name="Kind">The kind of chip.</param>
		/// <param name="Group">The group the row is listed under.</param>
		/// <returns>The tint.</returns>
		public static Tint GetChipTint(ContractChipKind Kind, ContractListGroup Group)
		{
			return Kind switch
			{
				ContractChipKind.SignNow or ContractChipKind.Signed => Tint.Teal,
				ContractChipKind.Invitation or ContractChipKind.Request => Tint.Blue,
				ContractChipKind.State => Group == ContractListGroup.InProgress ? Tint.Orange : Tint.Grey,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Gets the day a row shows for a date: the day and month in the current year, else the short date.
		/// </summary>
		/// <param name="Local">The date, in local time.</param>
		/// <param name="Today">Today, in local time.</param>
		/// <param name="Culture">The culture to format the date in.</param>
		/// <returns>The day.</returns>
		public static string FormatDay(DateTime Local, DateTime Today, CultureInfo Culture)
		{
			return Local.Year == Today.Year
				? Local.ToString("M", Culture)
				: Local.ToString("d", Culture);
		}

		/// <summary>
		/// Checks if a count is said in the singular, such as "1 contract". A count that can grow, because more can be loaded,
		/// never is.
		/// </summary>
		/// <param name="Count">The count.</param>
		/// <param name="HasMore">If more can be loaded, so the count is at least this many.</param>
		/// <returns>If the singular is used.</returns>
		public static bool UsesSingular(int Count, bool HasMore)
		{
			return Count == 1 && !HasMore;
		}

		/// <summary>
		/// Gets a stable key for contracts with the same name, folded into one row: the ID of the one created first, so the
		/// key stays the same as newer contracts join. Contracts created at the same time are told apart by their IDs.
		/// </summary>
		/// <param name="Members">The folded contracts: their IDs and when they were created.</param>
		/// <returns>The key, or an empty string if there are no IDs.</returns>
		public static string FamilyKey(IEnumerable<(string ContractId, DateTime Created)> Members)
		{
			string? Earliest = null;
			DateTime EarliestCreated = DateTime.MaxValue;

			foreach ((string ContractId, DateTime Created) in Members)
			{
				if (string.IsNullOrEmpty(ContractId))
					continue;

				if (Earliest is null || Created < EarliestCreated ||
					(Created == EarliestCreated && string.CompareOrdinal(ContractId, Earliest) < 0))
				{
					Earliest = ContractId;
					EarliestCreated = Created;
				}
			}

			return Earliest ?? string.Empty;
		}
	}
}
