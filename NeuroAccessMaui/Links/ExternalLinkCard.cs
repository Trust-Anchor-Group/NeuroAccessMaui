namespace NeuroAccessMaui.Links
{
	/// <summary>
	/// What the question before a link opens outside the app shows about the link: a bold line that names where it goes,
	/// and the link itself below it.
	/// </summary>
	public static class ExternalLinkCard
	{
		private const int maxLinkLength = 200;

		/// <summary>
		/// Gets the bold line. A web link shows its host in ASCII form, so a look-alike name in another alphabet, or a
		/// trusted name put before an @, can't pass for a trusted site. Other links, such as mail links, show their scheme,
		/// since the part after an @ there is not where the link goes.
		/// </summary>
		/// <param name="Link">The link.</param>
		/// <returns>The line.</returns>
		public static string HostLine(Uri Link)
		{
			bool IsWebLink = string.Equals(Link.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Link.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

			return IsWebLink && !string.IsNullOrEmpty(Link.IdnHost) ? Link.IdnHost : Link.Scheme;
		}

		/// <summary>
		/// Gets the line below: the link in the form it is opened in. Characters outside ASCII are percent-encoded, so marks
		/// that turn text around can't make it read as another link. A long link is cut after 200 characters.
		/// </summary>
		/// <param name="Link">The link.</param>
		/// <returns>The line.</returns>
		public static string LinkLine(Uri Link)
		{
			string Text = Link.AbsoluteUri;
			return Text.Length > maxLinkLength ? Text[..maxLinkLength] + "…" : Text;
		}
	}
}
