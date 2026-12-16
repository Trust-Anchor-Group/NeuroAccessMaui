using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Maps an access request to what the user is asked, as names of localized texts: the line in Needs you and in the
	/// notification list, the heading of the request page, the line on the PIN sheet, and the words for its choices.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it and check that every text exists in each language kept by hand.
	/// </remarks>
	public static class ThingAccessTexts
	{
		/// <summary>
		/// How many characters of a token name it, when its certificate's name is not known.
		/// </summary>
		private const int shortTokenLength = 8;

		/// <summary>
		/// Gets the text of the request's notification title, with the one who asks as {0} and the thing as {1}.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <returns>The name of the text.</returns>
		public static string TitleKey(ThingAccessKind Kind)
		{
			return Kind switch
			{
				ThingAccessKind.Read => nameof(AppResources.ThingAccessReadTitle),
				ThingAccessKind.Control => nameof(AppResources.ThingAccessControlTitle),
				_ => nameof(AppResources.ThingAccessConnectTitle)
			};
		}

		/// <summary>
		/// Gets the text of the request page's heading, with the one who asks as {0} and the thing as {1}.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <returns>The name of the text.</returns>
		public static string HeadingKey(ThingAccessKind Kind)
		{
			return Kind == ThingAccessKind.Read ? nameof(AppResources.ThingAccessReadHeading) : TitleKey(Kind);
		}

		/// <summary>
		/// Gets the text of the line under the request's title: what the user decides.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <returns>The name of the text.</returns>
		public static string BodyKey(ThingAccessKind Kind)
		{
			return Kind switch
			{
				ThingAccessKind.Read => nameof(AppResources.ThingAccessReadBody),
				ThingAccessKind.Control => nameof(AppResources.ThingAccessControlBody),
				_ => nameof(AppResources.ThingAccessConnectBody)
			};
		}

		/// <summary>
		/// Gets the text of the line on the PIN sheet when the user allows, with who it applies to as {0} and the thing as {1}.
		/// </summary>
		/// <param name="Kind">What is asked.</param>
		/// <returns>The name of the text.</returns>
		public static string AllowDetailsKey(ThingAccessKind Kind)
		{
			return Kind switch
			{
				ThingAccessKind.Read => nameof(AppResources.ThingAccessReadDetails),
				ThingAccessKind.Control => nameof(AppResources.ThingAccessControlDetails),
				_ => nameof(AppResources.ThingAccessConnectDetails)
			};
		}

		/// <summary>
		/// Gets the word for what was asked, as the thing's page lists the answers given.
		/// </summary>
		/// <param name="Kind">What was asked.</param>
		/// <returns>The name of the text.</returns>
		public static string KindKey(ThingAccessKind Kind)
		{
			return Kind switch
			{
				ThingAccessKind.Read => nameof(AppResources.ThingReadings),
				ThingAccessKind.Control => nameof(AppResources.ThingControls),
				_ => nameof(AppResources.ThingAccessKindConnect)
			};
		}

		/// <summary>
		/// Gets the text of a choice of who an answer applies to: with the one who asks as {0}, their domain as {0}, or the
		/// token's name as {0}.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <returns>The name of the text.</returns>
		public static string ScopeKey(ThingAccessScope Scope)
		{
			return Scope switch
			{
				ThingAccessScope.Domain => nameof(AppResources.ThingAccessScopeDomain),
				ThingAccessScope.Anyone => nameof(AppResources.ThingAccessScopeAnyone),
				ThingAccessScope.User => nameof(AppResources.ThingAccessScopeUser),
				ThingAccessScope.Service => nameof(AppResources.ThingAccessScopeService),
				ThingAccessScope.Device => nameof(AppResources.ThingAccessScopeDevice),
				_ => nameof(AppResources.ThingAccessScopeCaller)
			};
		}

		/// <summary>
		/// Gets the text that names who an answer applies to inside a sentence, such as the line on the PIN sheet, or null when
		/// it is the one who asks, named by their name.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <returns>The name of the text, with the domain or the token's name as {0}, or null.</returns>
		public static string? SubjectKey(ThingAccessScope Scope)
		{
			return Scope switch
			{
				ThingAccessScope.Domain => nameof(AppResources.ThingAccessSubjectDomain),
				ThingAccessScope.Anyone => nameof(AppResources.ThingAccessSubjectAnyone),
				ThingAccessScope.User => nameof(AppResources.ThingAccessSubjectUser),
				ThingAccessScope.Service => nameof(AppResources.ThingAccessSubjectService),
				ThingAccessScope.Device => nameof(AppResources.ThingAccessSubjectDevice),
				_ => null
			};
		}

		/// <summary>
		/// Gets the short form a token is shown by: the first characters of the part after its last colon, then an ellipsis.
		/// Tokens begin with the address of the server that gave them, as in address:token, which would read the same for
		/// every token. A token without a colon, or with nothing after it, is shortened whole.
		/// </summary>
		/// <param name="Token">The token.</param>
		/// <returns>The short form.</returns>
		public static string ShortTokenName(string Token)
		{
			string Trimmed = Token.Trim();
			int i = Trimmed.LastIndexOf(':');

			if (i >= 0 && i < Trimmed.Length - 1)
				Trimmed = Trimmed[(i + 1)..];

			return Trimmed.Length <= shortTokenLength ? Trimmed : Trimmed[..shortTokenLength] + "\u2026";
		}

		/// <summary>
		/// Gets the text of the row that lists the tokens not listed at first, with their number as {0} when there are more
		/// than one, or null when all are listed.
		/// </summary>
		/// <param name="Count">How many tokens are not listed.</param>
		/// <returns>The name of the text, or null.</returns>
		public static string? MoreTokensKey(int Count)
		{
			return Count switch
			{
				<= 0 => null,
				1 => nameof(AppResources.ThingAccessMoreTokensOne),
				_ => nameof(AppResources.ThingAccessMoreTokensMany)
			};
		}

		/// <summary>
		/// Gets the word for a kind of value.
		/// </summary>
		/// <param name="Type">The kind of value.</param>
		/// <returns>The name of the text.</returns>
		public static string ReadingTypeKey(ThingReadingTypes Type)
		{
			return Type switch
			{
				ThingReadingTypes.Identity => nameof(AppResources.ThingReadingsIdentity),
				ThingReadingTypes.Status => nameof(AppResources.ThingReadingsStatus),
				ThingReadingTypes.Calculated => nameof(AppResources.ThingReadingsCalculated),
				ThingReadingTypes.Peaks => nameof(AppResources.ThingReadingsPeaks),
				ThingReadingTypes.History => nameof(AppResources.ThingReadingsHistory),
				_ => nameof(AppResources.ThingReadingsNow)
			};
		}

		/// <summary>
		/// Gets the text that says when a request was made: with the time, the weekday or the date as {0}, or none for
		/// yesterday.
		/// </summary>
		/// <param name="Day">How to say when it was made.</param>
		/// <returns>The name of the text.</returns>
		public static string AskedKey(ThingAskedDay Day)
		{
			return Day switch
			{
				ThingAskedDay.Today => nameof(AppResources.ThingAccessAskedAt),
				ThingAskedDay.Yesterday => nameof(AppResources.ThingAccessAskedYesterday),
				_ => nameof(AppResources.ThingAccessAskedOn)
			};
		}

		/// <summary>
		/// Gets a stable key for a kind of value, for automation ids.
		/// </summary>
		/// <param name="Type">The kind of value.</param>
		/// <returns>The key.</returns>
		public static string ReadingTypeId(ThingReadingTypes Type)
		{
			return Type switch
			{
				ThingReadingTypes.Identity => "identity",
				ThingReadingTypes.Status => "status",
				ThingReadingTypes.Calculated => "calculated",
				ThingReadingTypes.Peaks => "peaks",
				ThingReadingTypes.History => "history",
				_ => "now"
			};
		}

		/// <summary>
		/// Gets a stable key for a choice of who an answer applies to, for automation ids.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <returns>The key.</returns>
		public static string ScopeId(ThingAccessScope Scope)
		{
			return Scope switch
			{
				ThingAccessScope.Domain => "domain",
				ThingAccessScope.Anyone => "anyone",
				ThingAccessScope.User => "user",
				ThingAccessScope.Service => "service",
				ThingAccessScope.Device => "device",
				_ => "caller"
			};
		}

		/// <summary>
		/// Gets a stable key for a token choice, for automation ids: the scope's key and the token's place among the choices.
		/// </summary>
		/// <param name="Scope">The token scope.</param>
		/// <param name="Index">The token's place among the token choices, from 0.</param>
		/// <returns>The key.</returns>
		public static string TokenScopeId(ThingAccessScope Scope, int Index)
		{
			return ScopeId(Scope) + "_" + Index.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
	}
}
