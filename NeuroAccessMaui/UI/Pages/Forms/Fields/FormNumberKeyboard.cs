namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// Gives a number input on iOS a keyboard with a minus key when the answer may be negative. The numeric keyboard MAUI
	/// gives on iOS is a decimal pad, which has no minus key. Android's number keypad has one, so nothing changes there.
	/// </summary>
	/// <remarks>
	/// Set <see cref="AllowsMinusProperty"/> on the entry together with the numeric keyboard. On iOS the entry gets the
	/// numbers and punctuation keyboard once its platform view exists.
	/// </remarks>
	public static class FormNumberKeyboard
	{
		/// <summary>
		/// Identifies the attached property that tells if a number input needs a minus key.
		/// </summary>
		public static readonly BindableProperty AllowsMinusProperty = BindableProperty.CreateAttached(
			"AllowsMinus",
			typeof(bool),
			typeof(FormNumberKeyboard),
			false,
			propertyChanged: OnAllowsMinusChanged);

		/// <summary>
		/// Gets if a number input needs a minus key.
		/// </summary>
		/// <param name="View">The entry.</param>
		/// <returns>If the entry needs a minus key.</returns>
		public static bool GetAllowsMinus(BindableObject View)
		{
			return (bool)View.GetValue(AllowsMinusProperty);
		}

		/// <summary>
		/// Sets if a number input needs a minus key.
		/// </summary>
		/// <param name="View">The entry.</param>
		/// <param name="Value">If the entry needs a minus key.</param>
		public static void SetAllowsMinus(BindableObject View, bool Value)
		{
			View.SetValue(AllowsMinusProperty, Value);
		}

		private static void OnAllowsMinusChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is not Entry Input)
				return;

			Input.HandlerChanged -= Input_HandlerChanged;

			if (NewValue is true)
				Input.HandlerChanged += Input_HandlerChanged;

			Apply(Input);
		}

		private static void Input_HandlerChanged(object? Sender, EventArgs Args)
		{
			if (Sender is Entry Input)
				Apply(Input);
		}

		/// <summary>
		/// Gives the entry's platform view the keyboard with a minus key, on iOS, when the entry needs one.
		/// </summary>
		/// <param name="Input">The entry.</param>
		private static void Apply(Entry Input)
		{
#if IOS
			if (GetAllowsMinus(Input) && Input.Handler?.PlatformView is UIKit.UITextField TextField)
			{
				TextField.KeyboardType = UIKit.UIKeyboardType.NumbersAndPunctuation;

				if (TextField.IsFirstResponder)
					TextField.ReloadInputViews();
			}
#endif
		}
	}
}
