using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// Marks the details of a contract where its text shows them, as spans in the text's label: an encrypted value on
	/// purple, a value that isn't saved on grey, a value from a signer's ID on blue, a place on teal and underlined, and the
	/// words shown in place of a value nobody can see here. A tap on a place opens <see cref="ContractGeoSheet"/>, and a tap
	/// on any other mark opens <see cref="ContractDetailSheet"/>.
	/// </summary>
	/// <remarks>
	/// Screen readers can't reach a span on its own, so a text with marks gets a button for each mark after it, which
	/// screen readers read and open, and which sighted users don't see. See <see cref="WithDetailButtons"/>.
	/// </remarks>
	internal static class ContractMarkViews
	{
		/// <summary>
		/// A space that doesn't break, around a tinted mark, so its tint reaches past the text.
		/// </summary>
		private const string pad = "\u00A0";

		/// <summary>
		/// The height of a button only screen readers use: a line too thin to see.
		/// </summary>
		private const double screenReaderButtonHeight = 1;

		/// <summary>
		/// Opens the sheet about a detail, with its mark as the parameter: the map for a place, and the sheet about the
		/// detail for any other mark.
		/// </summary>
		public static ICommand ShowCommand { get; } = new Command<ContractDetailMark>(Mark =>
		{
			if (Mark is null)
				return;

			if (Mark.Kind == ContractDetailMarkKind.Geo)
				_ = ContractGeoSheet.ShowAsync(Mark);
			else
				_ = ContractDetailSheet.ShowAsync(Mark);
		});

		/// <summary>
		/// Marks a span of a label, which holds the text the mark shows: the tint and the colour of the kind of mark, and a tap
		/// that opens the sheet about the detail.
		/// </summary>
		/// <param name="Span">The span, with the text the mark shows.</param>
		/// <param name="Mark">How the detail is marked.</param>
		public static void StyleSpan(Span Span, ContractDetailMark Mark)
		{
			ContractDetailMarkKind Kind = Mark.Kind;

			Span.FontFamily = FontOf(Kind);
			Span.SetDynamicResource(Span.TextColorProperty, ContentKey(Kind));

			if (Kind == ContractDetailMarkKind.RoleSigned)
				Span.TextDecorations = TextDecorations.Underline;
			else
			{
				Span.Text = pad + Span.Text + pad;
				Span.SetDynamicResource(Span.BackgroundColorProperty, BackgroundKey(Kind));

				// A place is underlined too, as a link to its map.
				if (Kind == ContractDetailMarkKind.Geo)
					Span.TextDecorations = TextDecorations.Underline;
			}

			Span.GestureRecognizers.Add(new TapGestureRecognizer
			{
				Command = ShowCommand,
				CommandParameter = Mark
			});
		}

		/// <summary>
		/// Adds the buttons screen readers use for the marks of a text after it. Each says what its detail is, such as
		/// "Price, encrypted", and opens the sheet about it. They are lines too thin to see, so sighted users tap the marks
		/// themselves.
		/// </summary>
		/// <param name="Text">The text, one label.</param>
		/// <param name="Marks">The marks in the text, one for each place, in order.</param>
		/// <returns>The text alone when it has no marks, or the text with the buttons under it.</returns>
		public static View WithDetailButtons(View Text, IReadOnlyList<ContractDetailMark> Marks)
		{
			if (Marks.Count == 0)
				return Text;

			VerticalStackLayout Stack = new()
			{
				Spacing = 0,
				Children = { Text }
			};

			foreach (ContractDetailMark Mark in Marks)
				Stack.Add(CreateScreenReaderButton(Mark));

			return Stack;
		}

		/// <summary>
		/// Gets the icon of a kind of mark, drawn on a 24 by 24 grid, for the sheet about the detail. Each call gives a new
		/// geometry.
		/// </summary>
		/// <param name="Kind">The kind of mark.</param>
		/// <returns>The icon, or null for a kind without one.</returns>
		public static Geometry? IconOf(ContractDetailMarkKind Kind)
		{
			return Kind switch
			{
				ContractDetailMarkKind.EncryptedValue or ContractDetailMarkKind.EncryptedHidden => KitIcons.Lock,
				ContractDetailMarkKind.TransientValue or ContractDetailMarkKind.TransientNotSaved => KitIcons.EyeOff,
				ContractDetailMarkKind.RoleUnsigned or ContractDetailMarkKind.RoleSigned => KitIcons.Person,
				ContractDetailMarkKind.Geo => KitIcons.Place,
				_ => null
			};
		}

		/// <summary>
		/// Gets the tint of a kind of mark, for the icon tile on the sheet about the detail.
		/// </summary>
		/// <param name="Kind">The kind of mark.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(ContractDetailMarkKind Kind)
		{
			return Kind switch
			{
				ContractDetailMarkKind.EncryptedValue or ContractDetailMarkKind.EncryptedHidden => Tint.Purple,
				ContractDetailMarkKind.RoleUnsigned or ContractDetailMarkKind.RoleSigned => Tint.Blue,
				ContractDetailMarkKind.Geo => Tint.Teal,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Makes the button screen readers use for a mark: a line too thin to see, which says what the detail is and opens the
		/// sheet about it.
		/// </summary>
		/// <param name="Mark">How the detail is marked.</param>
		/// <returns>The button.</returns>
		private static View CreateScreenReaderButton(ContractDetailMark Mark)
		{
			ContentView Button = new()
			{
				HeightRequest = screenReaderButtonHeight,
				HorizontalOptions = LayoutOptions.Fill
			};

			ButtonRole.SetIsButton(Button, true);
			SemanticProperties.SetDescription(Button, Mark.SpokenText);
			Button.GestureRecognizers.Add(new TapGestureRecognizer
			{
				Command = ShowCommand,
				CommandParameter = Mark
			});

			if (!string.IsNullOrEmpty(Mark.Name))
			{
				string Prefix = Mark.Kind == ContractDetailMarkKind.Geo
					? AutomationIds.ButtonContractsTextGeo
					: AutomationIds.ButtonContractsTextDetail;

				Button.AutomationId = AutomationIds.ForKey(Prefix, Mark.Name);
			}

			return Button;
		}

		/// <summary>
		/// Gets the theme key of the background of a kind of mark. A value from a signer's ID that is known has none.
		/// </summary>
		/// <param name="Kind">The kind of mark.</param>
		/// <returns>The key.</returns>
		private static string BackgroundKey(ContractDetailMarkKind Kind)
		{
			return Kind switch
			{
				ContractDetailMarkKind.EncryptedValue => TintKeys.Background(Tint.Purple),
				ContractDetailMarkKind.EncryptedHidden => "ButtonNeutralPrimarybg",
				ContractDetailMarkKind.TransientValue or ContractDetailMarkKind.TransientNotSaved => TintKeys.Background(Tint.Grey),
				ContractDetailMarkKind.Geo => TintKeys.Background(Tint.Teal),
				_ => TintKeys.Background(Tint.Blue)
			};
		}

		/// <summary>
		/// Gets the theme key of the colour of the text of a kind of mark. "Hidden" is light text on a dark tint in the light
		/// theme, and the other way round in the dark theme, with a contrast well above 4.5 to 1 in both.
		/// </summary>
		/// <param name="Kind">The kind of mark.</param>
		/// <returns>The key.</returns>
		private static string ContentKey(ContractDetailMarkKind Kind)
		{
			return Kind switch
			{
				ContractDetailMarkKind.EncryptedValue => TintKeys.Content(Tint.Purple),
				ContractDetailMarkKind.EncryptedHidden => "ButtonNeutralPrimaryContent",
				ContractDetailMarkKind.TransientValue or ContractDetailMarkKind.TransientNotSaved => TintKeys.Content(Tint.Grey),
				ContractDetailMarkKind.Geo => TintKeys.Content(Tint.Teal),
				_ => TintKeys.Content(Tint.Blue)
			};
		}

		/// <summary>
		/// Gets the font of a kind of mark: bold for a value, medium for a word or a label in place of one.
		/// </summary>
		/// <param name="Kind">The kind of mark.</param>
		/// <returns>The font.</returns>
		private static string FontOf(ContractDetailMarkKind Kind)
		{
			return Kind is ContractDetailMarkKind.EncryptedValue or ContractDetailMarkKind.TransientValue or
				ContractDetailMarkKind.RoleSigned or ContractDetailMarkKind.Geo
				? "HaasGroteskBold"
				: "HaasGroteskMedium";
		}
	}
}
