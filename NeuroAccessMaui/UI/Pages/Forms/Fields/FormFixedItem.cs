using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// Fixed text from a form (a fixed field), shown as a plain paragraph with its label as a caption when it has one.
	/// </summary>
	public sealed class FormFixedItem : FormElementItem
	{
		private FormFixedItem(string Var, string Caption, string Text)
		{
			this.Var = Var;
			this.Caption = Caption;
			this.Text = Text;
		}

		/// <summary>
		/// The variable name of the field, often empty, which keys its automation id.
		/// </summary>
		public string Var { get; }

		/// <summary>
		/// The caption above the text, or an empty string.
		/// </summary>
		public string Caption { get; }

		/// <summary>
		/// If the text has a caption.
		/// </summary>
		public bool HasCaption => this.Caption.Length > 0;

		/// <summary>
		/// The text.
		/// </summary>
		public string Text { get; }

		/// <summary>
		/// Makes the paragraph for a fixed field.
		/// </summary>
		/// <param name="Field">The fixed field.</param>
		/// <returns>The paragraph, or null when the field has neither text nor a label.</returns>
		public static FormFixedItem? TryCreate(Field Field)
		{
			string Text = string.Join("\n", Field.ValueStrings ?? []).Trim();
			string Caption = Field.Label?.Trim() ?? string.Empty;

			if (Text.Length == 0)
			{
				if (Caption.Length == 0)
					return null;

				Text = Caption;
				Caption = string.Empty;
			}

			return new FormFixedItem(Field.Var ?? string.Empty, Caption, Text);
		}
	}
}
