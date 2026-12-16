namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A paragraph of text a form's layout places between its answers.
	/// </summary>
	public sealed class FormTextItem : FormElementItem
	{
		/// <summary>
		/// Creates a paragraph.
		/// </summary>
		/// <param name="Text">The text.</param>
		public FormTextItem(string Text)
		{
			this.Text = Text;
		}

		/// <summary>
		/// The text.
		/// </summary>
		public string Text { get; }
	}
}
