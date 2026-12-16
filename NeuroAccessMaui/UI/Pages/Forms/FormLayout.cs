using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms.Fields;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.FieldTypes;
using Xdl = Waher.Networking.XMPP.DataForms.Layout;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// Lays a form out for the page: one tab for each page of the form's layout, groups for its sections, and an item for each
	/// field and text. A form without a layout gets one list of all its fields that aren't hidden.
	/// </summary>
	/// <remarks>
	/// Fields the layout doesn't refer to aren't shown; when the whole form is sent they go back as they came, and when only
	/// changes are sent they are left out. An image the form parser split off a field shows right after that field, keyed by
	/// that field's name. A tab without a label is called "Page N", counting only the tabs shown, and the label of a form's
	/// only page shows as a heading, since one page shows no tabs.
	/// </remarks>
	internal sealed class FormLayout
	{
		private readonly DataForm form;
		private readonly IFormFieldHost host;
		private readonly IReadOnlyDictionary<string, FormFieldItem>? previous;
		private readonly Action<FormTabItem> select;
		private readonly HashSet<string> placed = new(StringComparer.Ordinal);
		private readonly Dictionary<string, MediaField> attachedMedia = new(StringComparer.Ordinal);
		private readonly HashSet<MediaField> splitOffMedia = new(ReferenceEqualityComparer.Instance);

		private FormLayout(DataForm Form, IFormFieldHost Host, IReadOnlyDictionary<string, FormFieldItem>? Previous,
			Action<FormTabItem> Select)
		{
			this.form = Form;
			this.host = Host;
			this.previous = Previous;
			this.select = Select;
		}

		/// <summary>
		/// The tabs, one for each page of the layout that has something to show.
		/// </summary>
		public List<FormTabItem> Tabs { get; } = [];

		/// <summary>
		/// Every answer shown, on any tab, by variable name.
		/// </summary>
		public Dictionary<string, FormFieldItem> FieldsByVar { get; } = new(StringComparer.Ordinal);

		/// <summary>
		/// Every answer shown, on any tab, in the layout's order.
		/// </summary>
		public List<FormFieldItem> Fields { get; } = [];

		/// <summary>
		/// Lays out a form.
		/// </summary>
		/// <param name="Form">The form.</param>
		/// <param name="Host">The page.</param>
		/// <param name="Previous">The answers the page showed before the form was updated by its sender, by variable name, so
		/// the user's changes are kept; or null.</param>
		/// <param name="Select">Called when the user taps a tab.</param>
		/// <returns>The layout.</returns>
		public static FormLayout Build(DataForm Form, IFormFieldHost Host, IReadOnlyDictionary<string, FormFieldItem>? Previous,
			Action<FormTabItem> Select)
		{
			FormLayout Layout = new(Form, Host, Previous, Select);

			Layout.FindSplitOffMedia();

			if (Form.HasPages)
				Layout.BuildPages();
			else
				Layout.BuildList();

			return Layout;
		}

		private void BuildPages()
		{
			Xdl.Page[] Pages = this.form.Pages ?? [];
			List<List<FormBlockItem>> BlocksByPage = [];
			List<(string? Label, bool HasContent)> Outline = [];

			foreach (Xdl.Page Page in Pages)
			{
				List<FormBlockItem> Blocks = this.BlocksOf(Page.Elements);

				BlocksByPage.Add(Blocks);
				Outline.Add((Page.Label, Blocks.Count > 0));
			}

			IReadOnlyList<FormTabPlan> Plan = FormTabRules.Plan(Outline);
			string? Heading = FormTabRules.SinglePageHeading(Plan);

			foreach (FormTabPlan Tab in Plan)
			{
				List<FormBlockItem> Blocks = BlocksByPage[Tab.Index];

				if (Heading is not null)
					Blocks = WithHeading(Blocks, Heading);

				string Label = Tab.Label ?? FormTexts.Format(nameof(AppResources.FormPageNumber), Tab.Number);

				this.Tabs.Add(new FormTabItem(Tab.Position.ToString(CultureInfo.InvariantCulture), Label, Blocks, this.select));
			}
		}

		/// <summary>
		/// Puts the label of a form's only page above its groups, as the heading of the first group when it has none.
		/// </summary>
		/// <param name="Blocks">The page's groups.</param>
		/// <param name="Heading">The page's label.</param>
		/// <returns>The groups with the heading.</returns>
		private static List<FormBlockItem> WithHeading(List<FormBlockItem> Blocks, string Heading)
		{
			List<FormBlockItem> Result = [];

			if (Blocks.Count > 0 && !Blocks[0].HasTitle)
			{
				FormBlockItem First = new(Heading);
				First.Elements.AddRange(Blocks[0].Elements);

				Result.Add(First);
				Result.AddRange(Blocks.Skip(1));
			}
			else
			{
				Result.Add(new FormBlockItem(Heading));
				Result.AddRange(Blocks);
			}

			return Result;
		}

		private void BuildList()
		{
			FormBlockItem Block = new(null);

			foreach (Field Field in this.form.Fields ?? [])
				this.Add(Block, Field);

			if (Block.HasElements)
				this.Tabs.Add(new FormTabItem("1", string.Empty, [Block], this.select));
		}

		private List<FormBlockItem> BlocksOf(Xdl.LayoutElement[]? Elements)
		{
			List<FormBlockItem> Blocks = [];
			FormBlockItem? Loose = null;

			foreach (Xdl.LayoutElement Element in Elements ?? [])
			{
				if (Element is Xdl.Section Section)
				{
					Blocks.AddRange(this.SectionBlocks(Section));
					Loose = null;
				}
				else
				{
					if (Loose is null)
					{
						Loose = new FormBlockItem(null);
						Blocks.Add(Loose);
					}

					this.Add(Loose, Element);
				}
			}

			Blocks.RemoveAll(Block => !Block.HasElements && !Block.HasTitle);
			return Blocks;
		}

		private List<FormBlockItem> SectionBlocks(Xdl.Section Section)
		{
			List<FormBlockItem> Blocks = [];
			FormBlockItem Current = new(Section.Label);

			Blocks.Add(Current);

			foreach (Xdl.LayoutElement Element in Section.Elements ?? [])
			{
				if (Element is Xdl.Section Inner)
				{
					Blocks.AddRange(this.SectionBlocks(Inner));
					Current = new FormBlockItem(null);
					Blocks.Add(Current);
				}
				else
					this.Add(Current, Element);
			}

			Blocks.RemoveAll(Block => !Block.HasElements && !Block.HasTitle);

			// A heading with nothing under it, and no group after it, isn't shown.
			if (Blocks.Count == 1 && !Blocks[0].HasElements)
				Blocks.Clear();

			return Blocks;
		}

		private void Add(FormBlockItem Block, Xdl.LayoutElement Element)
		{
			switch (Element)
			{
				case Xdl.FieldReference Reference:
					if (string.IsNullOrEmpty(Reference.Var))
						break;

					Field? Field = this.form[Reference.Var];
					if (Field is not null)
						this.Add(Block, Field);
					break;

				case Xdl.TextElement Text:
					string Paragraph = Text.Text?.Trim() ?? string.Empty;
					if (Paragraph.Length > 0)
						Block.Elements.Add(new FormTextItem(Paragraph));
					break;
			}
		}

		private void Add(FormBlockItem Block, Field Field)
		{
			// An image split off a field shows only after that field.
			if (Field is MediaField SplitOff && this.splitOffMedia.Contains(SplitOff))
				return;

			string Var = Field.Var ?? string.Empty;

			if (Var.Length > 0 && !this.placed.Add(Var))
				return;

			FormElementItem? Item = FormFieldFactory.Create(Field, this.host);
			if (Item is null)
				return;

			if (Item is FormFieldItem Answer)
			{
				if (Var.Length > 0 && this.previous is not null && this.previous.TryGetValue(Var, out FormFieldItem? Before))
					Answer.KeepEditsFrom(Before);

				this.Fields.Add(Answer);

				if (Var.Length > 0)
					this.FieldsByVar[Var] = Answer;
			}

			Block.Elements.Add(Item);

			if (Var.Length > 0 && this.attachedMedia.Remove(Var, out MediaField? Media))
			{
				// Keyed by its field's name, since the parser names a split-off image anew each time it reads the form.
				FormMediaItem? Image = FormMediaItem.TryCreate(Media, Var);
				if (Image is not null)
					Block.Elements.Add(Image);
			}
		}

		/// <summary>
		/// Finds images the form parser split off a field, so they show after their field and nowhere else.
		/// </summary>
		private void FindSplitOffMedia()
		{
			HashSet<string> Referenced = new(StringComparer.Ordinal);

			foreach (Xdl.Page Page in this.form.Pages ?? [])
				CollectReferences(Page.Elements, Referenced);

			Field[] All = this.form.Fields ?? [];

			for (int i = 1; i < All.Length; i++)
			{
				Field Owner = All[i - 1];

				if (All[i] is MediaField Media && !Referenced.Contains(Media.Var ?? string.Empty) &&
					FormMediaRules.IsSplitOff(Media.Var, Media.Label, Media.ReadOnly, Owner is MediaField, Owner.Var))
				{
					this.attachedMedia[Owner.Var] = Media;
					this.splitOffMedia.Add(Media);
				}
			}
		}

		private static void CollectReferences(Xdl.LayoutElement[]? Elements, HashSet<string> Referenced)
		{
			foreach (Xdl.LayoutElement Element in Elements ?? [])
			{
				if (Element is Xdl.FieldReference Reference && !string.IsNullOrEmpty(Reference.Var))
					Referenced.Add(Reference.Var);
				else if (Element is Xdl.Section Section)
					CollectReferences(Section.Elements, Referenced);
			}
		}
	}
}
