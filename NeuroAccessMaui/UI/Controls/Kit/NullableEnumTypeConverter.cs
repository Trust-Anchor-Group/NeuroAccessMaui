using System.ComponentModel;
using System.Globalization;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Lets XAML set a property that takes an optional enum value by name, such as <c>Tint="Grey"</c> or
	/// <c>CardPosition="Only"</c>. An empty text gives null.
	/// </summary>
	/// <typeparam name="TEnum">The enum.</typeparam>
	public class NullableEnumTypeConverter<TEnum> : TypeConverter
		where TEnum : struct, Enum
	{
		/// <inheritdoc/>
		public override bool CanConvertFrom(ITypeDescriptorContext? Context, Type SourceType)
		{
			return SourceType == typeof(string) || base.CanConvertFrom(Context, SourceType);
		}

		/// <inheritdoc/>
		public override object? ConvertFrom(ITypeDescriptorContext? Context, CultureInfo? Culture, object Value)
		{
			if (Value is string Text)
			{
				if (string.IsNullOrWhiteSpace(Text))
					return null;

				return Enum.Parse<TEnum>(Text.Trim(), true);
			}

			return base.ConvertFrom(Context, Culture, Value);
		}
	}
}
