using Microsoft.Maui.Layouts;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// Gives visible actions equal columns when their labels fit, otherwise stacks them at full width.
	/// </summary>
	public sealed class ActionButtonGroup : Layout, ILayoutManager
	{
		private double widestButton;
		private int visibleCount;

		/// <inheritdoc/>
		protected override ILayoutManager CreateLayoutManager() => this;

		/// <inheritdoc/>
		Size ILayoutManager.Measure(double WidthConstraint, double HeightConstraint)
		{
			this.visibleCount = 0;
			this.widestButton = 0;

			// Measure the actual localized labels and icons at the current text scale before deciding how many fit.
			foreach (IView Button in this)
			{
				if (Button.Visibility == Visibility.Collapsed)
					continue;

				Size Natural = Button.Measure(double.PositiveInfinity, double.PositiveInfinity);
				this.widestButton = Math.Max(this.widestButton, Natural.Width);
				this.visibleCount++;
			}

			ActionButtonSizing Sizing = this.GetSizing(WidthConstraint);
			double Height = 0;
			foreach (IView Button in this)
			{
				if (Button.Visibility == Visibility.Collapsed)
					continue;

				double ButtonHeight = Button.Measure(Sizing.ButtonWidth, double.PositiveInfinity).Height;
				Height = Sizing.Stacked ? Height + ButtonHeight : Math.Max(Height, ButtonHeight);
			}

			if (Sizing.Stacked)
				Height += (this.visibleCount - 1) * ActionButtonSizing.Spacing;

			return new Size(Sizing.Width + this.Padding.HorizontalThickness, Height + this.Padding.VerticalThickness);
		}

		/// <inheritdoc/>
		Size ILayoutManager.ArrangeChildren(Rect Bounds)
		{
			ActionButtonSizing Sizing = this.GetSizing(Bounds.Width);
			double x = Bounds.Left + this.Padding.Left;
			double y = Bounds.Top + this.Padding.Top;
			double RowHeight = Math.Max(0, Bounds.Height - this.Padding.VerticalThickness);

			foreach (IView Button in this)
			{
				if (Button.Visibility == Visibility.Collapsed)
					continue;

				double Height = Sizing.Stacked ? Button.DesiredSize.Height : RowHeight;
				Button.Arrange(new Rect(x, y, Sizing.ButtonWidth, Height));

				if (Sizing.Stacked)
					y += Height + ActionButtonSizing.Spacing;
				else
					x += Sizing.ButtonWidth + ActionButtonSizing.Spacing;
			}

			return Bounds.Size;
		}

		private ActionButtonSizing GetSizing(double Width)
		{
			return ActionButtonSizing.Calculate(Width - this.Padding.HorizontalThickness, this.visibleCount, this.widestButton);
		}
	}
}
