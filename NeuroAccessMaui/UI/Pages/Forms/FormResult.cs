using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// What came back after the form page sent a form, and so what the page does next.
	/// </summary>
	public sealed class FormResult
	{
		/// <summary>
		/// What the page does next.
		/// </summary>
		public FormResultKind Kind { get; init; }

		/// <summary>
		/// The banner's bold first line, such as "1 of 2 changes applied", or null.
		/// </summary>
		public string? BannerTitle { get; init; }

		/// <summary>
		/// The banner's text, such as "Your changes are kept. Try again when it's online.", or null.
		/// </summary>
		public string? BannerText { get; init; }

		/// <summary>
		/// The banner's tone.
		/// </summary>
		public FormBannerTone BannerTone { get; init; }

		/// <summary>
		/// Messages for single fields, by variable name, shown under the fields, or null.
		/// </summary>
		public IReadOnlyDictionary<string, string>? FieldErrors { get; init; }

		/// <summary>
		/// The next form, when <see cref="Kind"/> is <see cref="FormResultKind.NextForm"/>.
		/// </summary>
		public DataForm? NextForm { get; init; }

		/// <summary>
		/// If the banner offers "Try again", which sends the form again as it is.
		/// </summary>
		public bool OffersRetry { get; init; }

		/// <summary>
		/// The text of a button that continues elsewhere, such as "Continue in the browser", or null.
		/// </summary>
		public string? FallbackText { get; init; }

		/// <summary>
		/// Runs when the button in <see cref="FallbackText"/> is tapped, or null.
		/// </summary>
		public Func<Task>? FallbackAsync { get; init; }

		/// <summary>
		/// A toast shown when the page closes after <see cref="FormResultKind.Done"/>, in place of the header's done toast, or
		/// null to show the header's.
		/// </summary>
		public string? Toast { get; init; }

		/// <summary>
		/// The page closes and shows a toast.
		/// </summary>
		/// <param name="Toast">The toast, or null for the header's done toast.</param>
		/// <returns>The result.</returns>
		public static FormResult Done(string? Toast = null)
		{
			return new FormResult
			{
				Kind = FormResultKind.Done,
				Toast = Toast
			};
		}

		/// <summary>
		/// The page reads the form again and shows it with a success banner.
		/// </summary>
		/// <param name="BannerTitle">The banner's bold first line, or null for the page's own.</param>
		/// <param name="BannerText">The banner's text, or null.</param>
		/// <returns>The result.</returns>
		public static FormResult DoneAndReload(string? BannerTitle = null, string? BannerText = null)
		{
			return new FormResult
			{
				Kind = FormResultKind.DoneAndReload,
				BannerTitle = BannerTitle,
				BannerText = BannerText,
				BannerTone = FormBannerTone.Success
			};
		}

		/// <summary>
		/// The page shows the next form.
		/// </summary>
		/// <param name="NextForm">The next form.</param>
		/// <returns>The result.</returns>
		public static FormResult Next(DataForm NextForm)
		{
			return new FormResult
			{
				Kind = FormResultKind.NextForm,
				NextForm = NextForm
			};
		}

		/// <summary>
		/// The page stays with a banner, keeping the user's values.
		/// </summary>
		/// <param name="BannerTitle">The banner's bold first line, or null.</param>
		/// <param name="BannerText">The banner's text, or null.</param>
		/// <param name="BannerTone">The banner's tone.</param>
		/// <param name="OffersRetry">If the banner offers "Try again".</param>
		/// <param name="FieldErrors">Messages for single fields, by variable name, or null.</param>
		/// <returns>The result.</returns>
		public static FormResult Stay(string? BannerTitle, string? BannerText, FormBannerTone BannerTone, bool OffersRetry = false,
			IReadOnlyDictionary<string, string>? FieldErrors = null)
		{
			return new FormResult
			{
				Kind = FormResultKind.Stay,
				BannerTitle = BannerTitle,
				BannerText = BannerText,
				BannerTone = BannerTone,
				OffersRetry = OffersRetry,
				FieldErrors = FieldErrors
			};
		}
	}
}
