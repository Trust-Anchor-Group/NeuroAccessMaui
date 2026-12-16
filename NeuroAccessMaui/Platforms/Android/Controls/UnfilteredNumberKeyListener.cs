using Android.Text;
using Android.Text.Method;

namespace NeuroAccessMaui.UI.Controls.Inputs
{
	/// <summary>
	/// A key listener for number fields that keeps the number keypad, but never changes the text that is typed or pasted.
	/// </summary>
	/// <remarks>
	/// The keypad keys for digits, points, commas, apostrophes, spaces and signs all type their character, so the user can
	/// write a number the way the app's culture writes it, whatever the phone's locale is. Pasted text is let through as it
	/// is, letters included. The app reads the text strictly and says what is wrong with it, instead of the field quietly
	/// turning "1,25" into "125".
	/// </remarks>
	public sealed class UnfilteredNumberKeyListener : NumberKeyListener
	{
		/// <summary>
		/// The characters the keypad's keys may type: digits, the separators of any culture, and signs.
		/// </summary>
		private static readonly char[] acceptedChars =
		[
			'0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
			'.', ',', '\'', '\u2019', ' ', '\u00A0', '\u202F', '-', '+'
		];

		/// <summary>
		/// The listener, shared by all number fields since it keeps no state.
		/// </summary>
		public static UnfilteredNumberKeyListener Instance { get; } = new();

		/// <summary>
		/// A number with decimals and a sign, which shows the number keypad.
		/// </summary>
		public override InputTypes InputType => InputTypes.ClassNumber | InputTypes.NumberFlagDecimal | InputTypes.NumberFlagSigned;

		/// <summary>
		/// Gives the characters the keypad's keys may type.
		/// </summary>
		/// <returns>The characters.</returns>
		protected override char[] GetAcceptedChars()
		{
			return acceptedChars;
		}

		/// <summary>
		/// Keeps typed and pasted text as it is.
		/// </summary>
		/// <param name="Source">The text being added.</param>
		/// <param name="Start">Where the added text starts in <paramref name="Source"/>.</param>
		/// <param name="End">Where the added text ends in <paramref name="Source"/>.</param>
		/// <param name="Dest">The text in the field.</param>
		/// <param name="Dstart">Where the replaced text starts in the field.</param>
		/// <param name="Dend">Where the replaced text ends in the field.</param>
		/// <returns>Null, which keeps the text unchanged.</returns>
		public override Java.Lang.ICharSequence? FilterFormatted(Java.Lang.ICharSequence? Source, int Start, int End, ISpanned? Dest,
			int Dstart, int Dend)
		{
			return null;
		}
	}
}
