using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// The box around an input on a form page: a rounded frame at least 48 high, with a red, thicker frame when the answer has
	/// an error, and a dashed frame on a quieter background when the answer is locked.
	/// </summary>
	public class FormInputBox : Border
	{
		/// <summary>
		/// See <see cref="HasError"/>.
		/// </summary>
		public static readonly BindableProperty HasErrorProperty = BindableProperty.Create(
			nameof(HasError),
			typeof(bool),
			typeof(FormInputBox),
			false,
			propertyChanged: OnLookChanged);

		/// <summary>
		/// See <see cref="IsLocked"/>.
		/// </summary>
		public static readonly BindableProperty IsLockedProperty = BindableProperty.Create(
			nameof(IsLocked),
			typeof(bool),
			typeof(FormInputBox),
			false,
			propertyChanged: OnLookChanged);

		/// <summary>
		/// Creates the box around an input.
		/// </summary>
		public FormInputBox()
		{
			this.Padding = new Thickness(12, 0, 4, 0);
			this.MinimumHeightRequest = 48;
			this.StrokeShape = KitShapes.Rounded("ButtonCornerRadius");
			this.ApplyLook();
		}

		/// <summary>
		/// If the answer has an error, so the frame is red and thicker.
		/// </summary>
		public bool HasError
		{
			get => (bool)this.GetValue(HasErrorProperty);
			set => this.SetValue(HasErrorProperty, value);
		}

		/// <summary>
		/// If the answer is locked, so the frame is dashed on a quieter background.
		/// </summary>
		public bool IsLocked
		{
			get => (bool)this.GetValue(IsLockedProperty);
			set => this.SetValue(IsLockedProperty, value);
		}

		private static void OnLookChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((FormInputBox)Bindable).ApplyLook();
		}

		private void ApplyLook()
		{
			if (this.IsLocked)
			{
				this.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation2WL");
				this.SetDynamicResource(StrokeProperty, "InputFieldsSurfaceStrokeInactive");
				this.SetDynamicResource(StrokeThicknessProperty, "ThinStrokeThickness");
				this.StrokeDashArray = new DoubleCollection { 4, 4 };
			}
			else
			{
				this.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation1WL");
				this.ClearValue(StrokeDashArrayProperty);

				if (this.HasError)
				{
					this.SetDynamicResource(StrokeProperty, "TnPDangerContentWL");
					this.SetDynamicResource(StrokeThicknessProperty, "MediumStrokeThickness");
				}
				else
				{
					this.SetDynamicResource(StrokeProperty, "InputFieldsSurfaceStrokeInactive");
					this.SetDynamicResource(StrokeThicknessProperty, "ThinStrokeThickness");
				}
			}
		}
	}
}
