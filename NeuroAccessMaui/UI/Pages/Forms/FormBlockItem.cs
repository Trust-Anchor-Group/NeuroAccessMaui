using NeuroAccessMaui.UI.Pages.Forms.Fields;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// A group on a form page: an optional heading from a section of the form's layout, and a card with its answers and texts.
	/// </summary>
	public sealed class FormBlockItem
	{
		/// <summary>
		/// Creates a group.
		/// </summary>
		/// <param name="Title">The section's heading, or null for a group without one.</param>
		public FormBlockItem(string? Title)
		{
			this.Title = Title?.Trim() ?? string.Empty;
		}

		/// <summary>
		/// The heading, or an empty string.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// If the group has a heading.
		/// </summary>
		public bool HasTitle => this.Title.Length > 0;

		/// <summary>
		/// What the card shows, in the layout's order.
		/// </summary>
		public List<FormElementItem> Elements { get; } = [];

		/// <summary>
		/// If the card has anything to show.
		/// </summary>
		public bool HasElements => this.Elements.Count > 0;
	}
}
