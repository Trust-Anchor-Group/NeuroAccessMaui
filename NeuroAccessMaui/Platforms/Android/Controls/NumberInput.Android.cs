using Android.Widget;

namespace NeuroAccessMaui.UI.Controls.Inputs
{
	/// <summary>
	/// Android part of <see cref="NumberInput"/>: a number field gets a key listener that keeps the number keypad and lets
	/// the text through as it is typed or pasted.
	/// </summary>
	public static partial class NumberInput
	{
		/// <summary>
		/// Sets the key listener that keeps the text as typed, unless the field already has it.
		/// </summary>
		/// <param name="PlatformView">The platform view.</param>
		static partial void ApplyPlatform(object PlatformView)
		{
			if (PlatformView is EditText Field && Field.KeyListener is not UnfilteredNumberKeyListener)
				Field.KeyListener = UnfilteredNumberKeyListener.Instance;
		}
	}
}
