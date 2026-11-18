namespace NeuroAccessMaui.UI.Controls.Tabs
{
	/// <summary>
	/// Sizes a label with the phone's text size, but only up to <see cref="TabTextScaleLimit.MaxScale"/> times its normal
	/// size, so five tab labels fit side by side in every language. Set <c>FontSize</c> on a label instead of its own
	/// font size: <c>tabs:TabTextScale.FontSize="{StaticResource FontSizeCaption}"</c>.
	/// </summary>
	/// <remarks>
	/// MAUI either scales a label's text with the phone without a limit, or not at all. This turns the platform's scaling
	/// off and applies the capped scale itself. The phone's text size is read when the size is set.
	/// </remarks>
	public static class TabTextScale
	{
		/// <summary>
		/// Identifies the attached property that holds the label's font size at the phone's normal text size.
		/// </summary>
		public static readonly BindableProperty FontSizeProperty = BindableProperty.CreateAttached(
			"FontSize",
			typeof(double),
			typeof(TabTextScale),
			0.0,
			propertyChanged: OnFontSizeChanged);

		/// <summary>
		/// Gets the label's font size at the phone's normal text size.
		/// </summary>
		/// <param name="View">The label.</param>
		/// <returns>The font size.</returns>
		public static double GetFontSize(BindableObject View)
		{
			return (double)View.GetValue(FontSizeProperty);
		}

		/// <summary>
		/// Sets the label's font size at the phone's normal text size.
		/// </summary>
		/// <param name="View">The label.</param>
		/// <param name="Value">The font size.</param>
		public static void SetFontSize(BindableObject View, double Value)
		{
			View.SetValue(FontSizeProperty, Value);
		}

		/// <summary>
		/// Gets the phone's text size, as a multiple of the normal size.
		/// </summary>
		/// <returns>The text size, 1 when it is normal or unknown.</returns>
		public static double SystemScale()
		{
#if ANDROID
			float FontScale = global::Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1f;
			return FontScale;
#elif IOS || MACCATALYST
			// The factor iOS applies to body text, which is also what MAUI scales labels by.
			return (double)global::UIKit.UIFontMetrics.DefaultMetrics.GetScaledValue(1);
#else
			return 1.0;
#endif
		}

		private static void OnFontSizeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is not Label Label)
				return;

			Label.FontAutoScalingEnabled = false;
			Label.FontSize = TabTextScaleLimit.Apply((double)NewValue, SystemScale());
		}
	}
}
