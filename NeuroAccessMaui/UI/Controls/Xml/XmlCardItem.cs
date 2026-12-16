using CommunityToolkit.Mvvm.ComponentModel;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A row of a card in the details of XML: a value, a part, or a search match. The rows of one card are drawn as one
	/// card, each as its part of it.
	/// </summary>
	/// <param name="Owner">The state of the XML view the row is in, which does what the row's taps ask for.</param>
	public abstract partial class XmlCardItem(XmlViewState Owner) : ObservableObject
	{
		/// <summary>
		/// The state of the XML view the row is in, which does what the row's taps ask for.
		/// </summary>
		public XmlViewState Owner { get; } = Owner;

		/// <summary>
		/// The row's place in its card.
		/// </summary>
		public ListCardPosition CardPosition { get; set; } = ListCardPosition.Only;

		/// <summary>
		/// If the row is the first of its card, which keeps a gap above it.
		/// </summary>
		public bool IsCardStart => this.CardPosition is ListCardPosition.Only or ListCardPosition.First;

		/// <summary>
		/// If the row is marked, as the row a search match opened.
		/// </summary>
		[ObservableProperty]
		private bool isMarked;

		/// <summary>
		/// Gets the place of a row in a card of a number of rows.
		/// </summary>
		/// <param name="Index">The row's position, from 0.</param>
		/// <param name="Count">How many rows the card has.</param>
		/// <returns>The place.</returns>
		public static ListCardPosition PositionOf(int Index, int Count)
		{
			if (Count <= 1)
				return ListCardPosition.Only;

			if (Index == 0)
				return ListCardPosition.First;

			return Index == Count - 1 ? ListCardPosition.Last : ListCardPosition.Middle;
		}
	}
}
