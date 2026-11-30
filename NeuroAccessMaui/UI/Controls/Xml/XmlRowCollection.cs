using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The rows of the text of XML, which a line's rows can be swapped in at once, so opening a long value of thousands of
	/// rows tells the list once rather than once per row.
	/// </summary>
	public sealed class XmlRowCollection : ObservableCollection<XmlLineItem>
	{
		/// <summary>
		/// Creates the rows.
		/// </summary>
		/// <param name="Rows">The rows, in order.</param>
		public XmlRowCollection(IEnumerable<XmlLineItem> Rows)
			: base(Rows)
		{
		}

		/// <summary>
		/// Replaces a run of rows with other rows, telling the list once that they went and once that the new ones came.
		/// </summary>
		/// <param name="Index">Where the run starts.</param>
		/// <param name="Count">How many rows the run has.</param>
		/// <param name="Rows">The rows that take its place, in order.</param>
		public void ReplaceRange(int Index, int Count, IReadOnlyList<XmlLineItem> Rows)
		{
			this.CheckReentrancy();

			// The list is the one the base class made from the rows, so whole runs can be moved at once.
			List<XmlLineItem> All = (List<XmlLineItem>)this.Items;
			List<XmlLineItem> Removed = All.GetRange(Index, Count);

			if (Removed.Count > 0)
			{
				All.RemoveRange(Index, Count);
				this.OnCountChanged();
				this.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, Removed, Index));
			}

			if (Rows.Count > 0)
			{
				List<XmlLineItem> Added = [.. Rows];
				All.InsertRange(Index, Added);
				this.OnCountChanged();
				this.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, Added, Index));
			}
		}

		/// <summary>
		/// Tells listeners that the number of rows and the rows changed.
		/// </summary>
		private void OnCountChanged()
		{
			this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.Count)));
			this.OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
		}
	}
}
