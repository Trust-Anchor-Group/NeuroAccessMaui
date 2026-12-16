namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Attached properties that give a view a theme colour picked by a binding, so the colour still follows the theme.
	/// </summary>
	/// <remarks>
	/// A binding to a colour value keeps that value when the theme changes. Binding the colour's resource key instead, the
	/// view takes the colour through a dynamic resource, which every theme change updates. In XAML, with
	/// <c>xmlns:theme="clr-namespace:NeuroAccessMaui.Services.Theme"</c>:
	/// <code>&lt;Label theme:ThemeColor.Text="{Binding ChangeColorKey}" /&gt;</code>
	/// </remarks>
	public static class ThemeColor
	{
		/// <summary>
		/// Identifies the attached property that holds the resource key of a label's text colour.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.CreateAttached(
			"Text",
			typeof(string),
			typeof(ThemeColor),
			null,
			propertyChanged: OnTextChanged);

		/// <summary>
		/// Gets the resource key of a label's text colour.
		/// </summary>
		/// <param name="View">The label.</param>
		/// <returns>The resource key, or <c>null</c> if none is set.</returns>
		public static string? GetText(BindableObject View)
		{
			return (string?)View.GetValue(TextProperty);
		}

		/// <summary>
		/// Sets the resource key of a label's text colour, such as <c>ContentPrimaryWL</c>.
		/// </summary>
		/// <param name="View">The label.</param>
		/// <param name="Value">The resource key. An empty key leaves the colour as it is.</param>
		public static void SetText(BindableObject View, string? Value)
		{
			View.SetValue(TextProperty, Value);
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is Label TextLabel && NewValue is string Key && Key.Length > 0)
				TextLabel.SetDynamicResource(Label.TextColorProperty, Key);
		}
	}
}
