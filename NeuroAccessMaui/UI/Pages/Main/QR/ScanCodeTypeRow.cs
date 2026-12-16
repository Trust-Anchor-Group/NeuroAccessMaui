namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// A row of the two-column list under "You can scan codes to" on the scanner. Each row is laid out on its own, so a line
	/// that wraps with large text makes its row taller instead of being cut off.
	/// </summary>
	public sealed class ScanCodeTypeRow
	{
		/// <summary>
		/// Creates a row.
		/// </summary>
		/// <param name="First">The line in the first column.</param>
		/// <param name="Second">The line in the second column, or <c>null</c> on a last row with one line.</param>
		public ScanCodeTypeRow(ScanCodeTypeItem First, ScanCodeTypeItem? Second)
		{
			this.First = First;
			this.Second = Second;
		}

		/// <summary>
		/// The line in the first column.
		/// </summary>
		public ScanCodeTypeItem First { get; }

		/// <summary>
		/// The line in the second column, or <c>null</c> on a last row with one line.
		/// </summary>
		public ScanCodeTypeItem? Second { get; }

		/// <summary>
		/// Whether the row has a line in the second column.
		/// </summary>
		public bool HasSecond => this.Second is not null;

		/// <summary>
		/// How many columns the first line takes: both when it is alone on its row, so its text has the whole width.
		/// </summary>
		public int FirstColumnSpan => this.HasSecond ? 1 : 2;

		/// <summary>
		/// Puts lines two by two in rows, in order.
		/// </summary>
		/// <param name="Items">The lines.</param>
		/// <returns>The rows.</returns>
		public static List<ScanCodeTypeRow> Pair(IReadOnlyList<ScanCodeTypeItem> Items)
		{
			List<ScanCodeTypeRow> Rows = [];

			for (int i = 0; i < Items.Count; i += 2)
				Rows.Add(new ScanCodeTypeRow(Items[i], i + 1 < Items.Count ? Items[i + 1] : null));

			return Rows;
		}
	}
}
