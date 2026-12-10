using System.Buffers;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides how the app asks before it shows or sends the user's ID, for each way it does, and cleans the name of the
	/// person who gets it before that name is shown on the PIN sheet.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it. Every way the app shows or sends the user's ID goes through
	/// <see cref="OwnIdActions.ShareAsync"/>, which asks as decided here, so a
	/// change to how the app asks is made in this one place.
	/// </para>
	/// <para>
	/// The code and the link only let the person who gets them ask for the ID: the server gives an ID only to its owner, and
	/// to those the owner has said yes to. So sharing or copying the code or the link keeps the plain check for viewing the ID,
	/// and the user's yes to the request that follows is asked as <see cref="OwnIdShareAct.AnswerRequest"/>. Show my ID puts
	/// the user's ID on the screen for whoever holds the phone, so opening it asks every time, even right after the user
	/// confirmed who they are for something else. Everything that sends the ID itself to someone asks again with a strong
	/// purpose, once, after the user has seen what is sent.
	/// </para>
	/// </remarks>
	public static class IdShareRules
	{
		/// <summary>
		/// The longest name shown on the PIN sheet, in UTF-16 code units, the ending ellipsis included.
		/// </summary>
		public const int MaxNameLength = 64;

		/// <summary>
		/// The longest chat address shown on the send sheet and the PIN sheet, in UTF-16 code units, the starting ellipsis
		/// included. A longer address keeps its end, where the domain is.
		/// </summary>
		public const int MaxAddressLength = 96;

		/// <summary>
		/// The most combining marks kept after one letter, such as accents. More are dropped, so a name can't grow over the
		/// lines around it.
		/// </summary>
		public const int MaxCombiningMarks = 2;

		/// <summary>
		/// The character that ends a name that was cut: the horizontal ellipsis, U+2026.
		/// </summary>
		public const char Ellipsis = (char)0x2026;

		/// <summary>
		/// The Hangul choseong filler, U+115F, a letter that shows as nothing.
		/// </summary>
		private const int hangulChoseongFiller = 0x115F;

		/// <summary>
		/// The Hangul jungseong filler, U+1160, a letter that shows as nothing.
		/// </summary>
		private const int hangulJungseongFiller = 0x1160;

		/// <summary>
		/// The blank Braille pattern, U+2800, which shows as nothing.
		/// </summary>
		private const int braillePatternBlank = 0x2800;

		/// <summary>
		/// The Hangul filler, U+3164, a letter that shows as nothing.
		/// </summary>
		private const int hangulFiller = 0x3164;

		/// <summary>
		/// The halfwidth Hangul filler, U+FFA0, a letter that shows as nothing.
		/// </summary>
		private const int halfwidthHangulFiller = 0xFFA0;

		/// <summary>
		/// Decides how the app asks before it shows or sends the user's ID one way.
		/// </summary>
		/// <param name="Act">The way the ID is shown or sent.</param>
		/// <returns>How to ask.</returns>
		public static OwnIdShareCheck CheckFor(OwnIdShareAct Act)
		{
			return Act switch
			{
				OwnIdShareAct.ShowCode => new OwnIdShareCheck(AuthenticationPurpose.ViewId, true, false, false),
				OwnIdShareAct.ShareCode => new OwnIdShareCheck(AuthenticationPurpose.ViewId, false, false, false),
				OwnIdShareAct.CopyLink => new OwnIdShareCheck(AuthenticationPurpose.ViewId, false, false, false),
				OwnIdShareAct.ContactRequest => new OwnIdShareCheck(AuthenticationPurpose.ShareIdentity, true, true, true),
				OwnIdShareAct.ChatMessage => new OwnIdShareCheck(AuthenticationPurpose.ShareIdentity, true, true, true),
				OwnIdShareAct.GroupMessage => new OwnIdShareCheck(AuthenticationPurpose.ShareIdentity, true, true, true),
				OwnIdShareAct.AnswerRequest => new OwnIdShareCheck(AuthenticationPurpose.PetitionIdentity, true, false, true),
				_ => throw new ArgumentOutOfRangeException(nameof(Act), Act, "No check is defined for the act.")
			};
		}

		/// <summary>
		/// Gets how the one who gets the user's ID is named on the send sheet and the PIN sheet: by the name in their checked
		/// ID when there is one, else by their whole chat address, so a name someone chose for themselves never stands in for
		/// who they are.
		/// </summary>
		/// <param name="VerifiedName">The name from their checked ID, or the name the user gave them, if any.</param>
		/// <param name="Address">Their chat address, if known.</param>
		/// <returns>The cleaned name or address, or null when neither is known.</returns>
		public static string? RecipientLabel(string? VerifiedName, string? Address)
		{
			return CleanName(VerifiedName) ?? CleanAddress(Address);
		}

		/// <summary>
		/// Cleans the name of the person who gets the user's ID, before it is shown on the PIN sheet and the fingerprint
		/// prompt. The name comes from someone else, so it must read as it is stored, on one line, and short enough that the
		/// rest of the line still shows.
		/// </summary>
		/// <remarks>
		/// The name is read character by character, never by halves of a character. Control characters, line and paragraph
		/// separators, and letters that look blank (U+115F, U+1160, U+2800, U+3164 and U+FFA0) become spaces. Invisible
		/// characters that steer how text is shown, such as zero-width spaces, right-to-left overrides and tag characters, are
		/// removed, as are halves of characters that have no other half. A combining mark without a letter before it is
		/// removed, and at most <see cref="MaxCombiningMarks"/> follow one letter. Runs of white space become one space. A name
		/// longer than <see cref="MaxNameLength"/> is cut at its end, never in the middle of a character, and ends with an
		/// ellipsis.
		/// </remarks>
		/// <param name="Name">The name, as the app has it, or null.</param>
		/// <returns>The name to show, or null when nothing is left to show.</returns>
		public static string? CleanName(string? Name)
		{
			StringBuilder? Result = CleanText(Name);
			if (Result is null)
				return null;

			if (Result.Length > MaxNameLength)
			{
				int Cut = MaxNameLength - 1;

				// A character made of two code units is never split.
				if (char.IsHighSurrogate(Result[Cut - 1]))
					Cut--;

				Result.Length = Cut;
				Result.Append(Ellipsis);
			}

			return Result.ToString();
		}

		/// <summary>
		/// Cleans a chat address before it is shown on the send sheet and the PIN sheet, as <see cref="CleanName"/> cleans a
		/// name. An address longer than <see cref="MaxAddressLength"/> keeps its end, where the domain is, and starts with an
		/// ellipsis, so the domain is never cut off.
		/// </summary>
		/// <param name="Address">The address, or null.</param>
		/// <returns>The address to show, or null when nothing is left to show.</returns>
		public static string? CleanAddress(string? Address)
		{
			StringBuilder? Result = CleanText(Address);
			if (Result is null)
				return null;

			if (Result.Length > MaxAddressLength)
			{
				int Start = Result.Length - (MaxAddressLength - 1);

				// A character made of two code units is never split.
				if (char.IsLowSurrogate(Result[Start]))
					Start++;

				return Ellipsis + Result.ToString(Start, Result.Length - Start);
			}

			return Result.ToString();
		}

		/// <summary>
		/// Cleans text from someone else character by character: see <see cref="CleanName"/>.
		/// </summary>
		/// <param name="Text">The text, or null.</param>
		/// <returns>The cleaned text, not yet shortened, or null when nothing is left.</returns>
		private static StringBuilder? CleanText(string? Text)
		{
			if (string.IsNullOrEmpty(Text))
				return null;

			StringBuilder Result = new(Text.Length);
			bool PendingSpace = false;
			int Marks = 0;
			int i = 0;

			while (i < Text.Length)
			{
				OperationStatus Status = Rune.DecodeFromUtf16(Text.AsSpan(i), out Rune Character, out int Used);
				i += Math.Max(Used, 1);

				// Half of a character without its other half is dropped.
				if (Status != OperationStatus.Done)
					continue;

				if (IsBlank(Character))
				{
					PendingSpace = Result.Length > 0;
					Marks = 0;
					continue;
				}

				UnicodeCategory Category = Rune.GetUnicodeCategory(Character);

				if (Category == UnicodeCategory.Format)
					continue;

				if (Category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
				{
					// A mark belongs to the letter before it: without one, or after too many, it is dropped.
					if (Result.Length == 0 || PendingSpace || ++Marks > MaxCombiningMarks)
						continue;
				}
				else
					Marks = 0;

				if (PendingSpace)
				{
					Result.Append(' ');
					PendingSpace = false;
				}

				Result.Append(Character.ToString());
			}

			return Result.Length == 0 ? null : Result;
		}

		/// <summary>
		/// Gets if a character shows as nothing but space: white space, a control character, or a letter that looks blank.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is shown as a space.</returns>
		private static bool IsBlank(Rune Character)
		{
			return Rune.IsWhiteSpace(Character) || Rune.IsControl(Character) ||
				Character.Value is hangulChoseongFiller or hangulJungseongFiller or braillePatternBlank or hangulFiller or
					halfwidthHangulFiller;
		}
	}
}
