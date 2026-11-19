using Microsoft.Maui.Handlers;

namespace NeuroAccessMaui.UI.Controls.Inputs
{
	/// <summary>
	/// Marks an entry whose text the app reads as a number itself, strictly in the app's culture, such as an amount. Set
	/// <see cref="IsNumberProperty"/> on the entry, or <see cref="CompositeEntry.IsNumber"/> on a composite entry, together
	/// with the numeric keyboard.
	/// </summary>
	/// <remarks>
	/// On Android, MAUI's numeric keyboard comes with a filter that drops every character but the digits and the decimal
	/// separator of the phone's locale, so "1,25" typed with a point as separator becomes "125", a different amount that
	/// looks valid. A marked entry keeps the number keypad but gets a key listener that lets the text through as it is
	/// typed or pasted, so the app can refuse what doesn't fit and say why. iOS doesn't filter, so nothing changes there.
	/// </remarks>
	public static partial class NumberInput
	{
		/// <summary>
		/// The entry properties whose mappings set the keyboard on Android, and with it MAUI's own key listener. The number
		/// field's key listener is set again after each of them.
		/// </summary>
		public static readonly string[] KeyboardMappings =
		[
			nameof(IEntry.Keyboard),
			nameof(IEntry.IsReadOnly),
			nameof(IEntry.IsTextPredictionEnabled),
			nameof(IEntry.IsSpellCheckEnabled),
			nameof(IEntry.IsPassword)
		];

		/// <summary>
		/// Identifies the attached property that marks an entry as a number field.
		/// </summary>
		public static readonly BindableProperty IsNumberProperty = BindableProperty.CreateAttached(
			"IsNumber",
			typeof(bool),
			typeof(NumberInput),
			false,
			propertyChanged: OnIsNumberChanged);

		/// <summary>
		/// Gets if an entry is a number field.
		/// </summary>
		/// <param name="View">The entry.</param>
		/// <returns>If the entry is a number field.</returns>
		public static bool GetIsNumber(BindableObject View)
		{
			return (bool)View.GetValue(IsNumberProperty);
		}

		/// <summary>
		/// Sets if an entry is a number field.
		/// </summary>
		/// <param name="View">The entry.</param>
		/// <param name="Value">If the entry is a number field.</param>
		public static void SetIsNumber(BindableObject View, bool Value)
		{
			View.SetValue(IsNumberProperty, Value);
		}

		/// <summary>
		/// Gives a number field's platform view the key listener that keeps the text as typed. Called after each mapping in
		/// <see cref="KeyboardMappings"/>, so the listener is kept when MAUI sets the keyboard again. A read-only field is
		/// left as MAUI made it.
		/// </summary>
		/// <param name="Handler">The entry's handler.</param>
		/// <param name="Entry">The entry.</param>
		public static void Apply(IEntryHandler Handler, IEntry Entry)
		{
			if (Entry is BindableObject Bindable && GetIsNumber(Bindable) && !Entry.IsReadOnly && Handler.PlatformView is not null)
				ApplyPlatform(Handler.PlatformView);
		}

		/// <summary>
		/// Gives a platform view the key listener that keeps the text as typed. Implemented for Android.
		/// </summary>
		/// <param name="PlatformView">The platform view.</param>
		static partial void ApplyPlatform(object PlatformView);

		private static void OnIsNumberChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			// An entry that already has a platform view gets its keyboard again, which applies the listener.
			if (Bindable is Entry Entry)
				Entry.Handler?.UpdateValue(nameof(IEntry.Keyboard));
		}
	}
}
