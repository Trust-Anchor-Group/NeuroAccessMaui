namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// Tells what kind of code a scanned text is, and which kinds need an approved ID or belong to the app.
	/// </summary>
	/// <remarks>
	/// The scheme names are the ones in <c>Constants.UriSchemes</c>. They are repeated here so these rules are plain .NET,
	/// and unit tests can check them without the app.
	/// </remarks>
	public static class ScanCodeKinds
	{
		private static readonly Dictionary<string, ScanCodeKind> kindsByScheme = new(StringComparer.OrdinalIgnoreCase)
		{
			["tagsign"] = ScanCodeKind.SignIn,
			["iotid"] = ScanCodeKind.Person,
			["iotsc"] = ScanCodeKind.Contract,
			["iotdisco"] = ScanCodeKind.Thing,
			["edaler"] = ScanCodeKind.Payment,
			["nfeat"] = ScanCodeKind.Token,
			["xmpp"] = ScanCodeKind.Chat,
			["obinfo"] = ScanCodeKind.Invitation,
			["neuroaccess"] = ScanCodeKind.AppReturn,
			["aes256"] = ScanCodeKind.Encrypted,
			["http"] = ScanCodeKind.WebLink,
			["https"] = ScanCodeKind.WebLink,
			["mailto"] = ScanCodeKind.Email
		};

		/// <summary>
		/// What the general scanner lists under "You can scan codes to", in the order it lists them.
		/// </summary>
		private static readonly ScanCodeKind[] generalScanKinds =
		[
			ScanCodeKind.SignIn,
			ScanCodeKind.Person,
			ScanCodeKind.Payment,
			ScanCodeKind.Contract,
			ScanCodeKind.Token,
			ScanCodeKind.Thing
		];

		/// <summary>
		/// Every kind a scanner can list, with a symbol and a line of text, in the order they are listed.
		/// </summary>
		private static readonly ScanCodeKind[] listableKinds =
		[
			ScanCodeKind.SignIn,
			ScanCodeKind.Person,
			ScanCodeKind.Payment,
			ScanCodeKind.Contract,
			ScanCodeKind.Token,
			ScanCodeKind.Thing,
			ScanCodeKind.Invitation
		];

		/// <summary>
		/// What the general scanner lists, in order: signing in, people, payments, contracts, tokens and things.
		/// </summary>
		public static IReadOnlyList<ScanCodeKind> GeneralScanKinds => generalScanKinds;

		/// <summary>
		/// Every kind a scanner can list, in the order they are listed.
		/// </summary>
		public static IReadOnlyList<ScanCodeKind> ListableKinds => listableKinds;

		/// <summary>
		/// Reads the scheme of a text: the part before the first colon, when it is a valid scheme name.
		/// </summary>
		/// <param name="Text">The scanned or typed text.</param>
		/// <returns>The scheme in lower case, or <c>null</c> if the text has none.</returns>
		public static string? SchemeOf(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			string Value = Text.Trim();
			int Colon = Value.IndexOf(':');
			if (Colon <= 0 || !char.IsAsciiLetter(Value[0]))
				return null;

			for (int i = 1; i < Colon; i++)
			{
				char Character = Value[i];
				if (!char.IsAsciiLetterOrDigit(Character) && Character is not ('+' or '-' or '.'))
					return null;
			}

			return Value[..Colon].ToLowerInvariant();
		}

		/// <summary>
		/// Tells the kind of code a scheme stands for.
		/// </summary>
		/// <param name="Scheme">The scheme, without the colon.</param>
		/// <returns>The kind, or <see cref="ScanCodeKind.Other"/> for a scheme the app does not know.</returns>
		public static ScanCodeKind FromScheme(string? Scheme)
		{
			if (Scheme is not null && kindsByScheme.TryGetValue(Scheme, out ScanCodeKind Kind))
				return Kind;

			return ScanCodeKind.Other;
		}

		/// <summary>
		/// Tells the kind of code a scanned or typed text is.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The kind.</returns>
		public static ScanCodeKind FromText(string? Text)
		{
			return FromScheme(SchemeOf(Text));
		}

		/// <summary>
		/// Gets the schemes accepted by app links and the general scanner. A sign-in request can always open
		/// so the sign-in screen can explain its own requirements.
		/// </summary>
		/// <param name="Status">The current ID status.</param>
		/// <returns>The schemes available to the user.</returns>
		public static string[] AllowedSchemes(ScanIdStatus Status)
		{
			return [.. kindsByScheme.Where(Pair => Pair.Value == ScanCodeKind.SignIn ||
				(Status == ScanIdStatus.Valid && NeedsApprovedId(Pair.Value))).Select(Pair => Pair.Key)];
		}

		/// <summary>
		/// Checks whether a kind of code requires a valid Basic or Personal ID.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <returns>Whether the kind needs an approved ID.</returns>
		public static bool NeedsApprovedId(ScanCodeKind Kind)
		{
			return Kind is ScanCodeKind.Person or ScanCodeKind.Contract or ScanCodeKind.Thing or ScanCodeKind.Payment or
				ScanCodeKind.Token or ScanCodeKind.Chat;
		}

		/// <summary>
		/// Checks whether a kind of code belongs to this app. Such codes can hold keys, so their text is never shown.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <returns>Whether the kind is one of the app's own codes.</returns>
		public static bool IsAppCode(ScanCodeKind Kind)
		{
			return Kind is ScanCodeKind.SignIn or ScanCodeKind.Person or ScanCodeKind.Contract or ScanCodeKind.Thing or
				ScanCodeKind.Payment or ScanCodeKind.Token or ScanCodeKind.Chat or ScanCodeKind.Invitation or
				ScanCodeKind.AppReturn or ScanCodeKind.Encrypted;
		}

		/// <summary>
		/// Checks whether a kind of code is an app link, which may also be written as <c>scheme://data</c>.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <returns>Whether the kind is an app link.</returns>
		public static bool IsAppLink(ScanCodeKind Kind)
		{
			return IsAppCode(Kind) && Kind != ScanCodeKind.Encrypted;
		}
	}
}
