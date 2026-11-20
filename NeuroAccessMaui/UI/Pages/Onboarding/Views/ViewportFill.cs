using System;

namespace NeuroAccessMaui.UI.Pages.Onboarding.Views
{
	/// <summary>
	/// Makes a layout at least as tall as the scroll view it is in, so what is set at its end, such as a step's main buttons,
	/// sits at the bottom of the screen when the content is short, and scrolls with the content when it is long or the text
	/// is large.
	/// </summary>
	/// <remarks>
	/// Set <c>views:ViewportFill.IsEnabled="True"</c> on a grid with a <c>*</c> row above an <c>Auto</c> row. The space the
	/// paddings and margins between the layout and the scroll view take is left out, and the height follows the scroll view,
	/// which shrinks while the keyboard shows. Only the layout's minimum height is set; nothing else changes.
	/// </remarks>
	public static class ViewportFill
	{
		/// <summary>
		/// Identifies the attached property that makes a layout fill the scroll view it is in.
		/// </summary>
		public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
			"IsEnabled",
			typeof(bool),
			typeof(ViewportFill),
			false,
			propertyChanged: OnIsEnabledChanged);

		private static readonly BindableProperty watcherProperty = BindableProperty.CreateAttached(
			"Watcher",
			typeof(Watcher),
			typeof(ViewportFill),
			null);

		/// <summary>
		/// Gets if a layout fills the scroll view it is in.
		/// </summary>
		/// <param name="View">The layout.</param>
		/// <returns>If it fills the scroll view.</returns>
		public static bool GetIsEnabled(BindableObject View)
		{
			return (bool)View.GetValue(IsEnabledProperty);
		}

		/// <summary>
		/// Sets if a layout fills the scroll view it is in.
		/// </summary>
		/// <param name="View">The layout.</param>
		/// <param name="Value">If it fills the scroll view.</param>
		public static void SetIsEnabled(BindableObject View, bool Value)
		{
			View.SetValue(IsEnabledProperty, Value);
		}

		private static void OnIsEnabledChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is not VisualElement Element)
				return;

			if (Element.GetValue(watcherProperty) is Watcher Old)
			{
				Old.Detach();
				Element.ClearValue(watcherProperty);
			}

			if (NewValue is true)
			{
				Watcher New = new(Element);
				Element.SetValue(watcherProperty, New);
				New.Attach();
			}
		}

		/// <summary>
		/// Follows the height of the scroll view a layout is in, while the layout is shown.
		/// </summary>
		private sealed class Watcher
		{
			private readonly VisualElement element;
			private ScrollView? scroll;

			/// <summary>
			/// Creates a watcher for a layout.
			/// </summary>
			/// <param name="Element">The layout.</param>
			public Watcher(VisualElement Element)
			{
				this.element = Element;
			}

			/// <summary>
			/// Starts following the scroll view, now if the layout is shown, otherwise once it is.
			/// </summary>
			public void Attach()
			{
				this.element.Loaded += this.Element_Loaded;
				this.element.Unloaded += this.Element_Unloaded;

				if (this.element.IsLoaded)
					this.Follow();
			}

			/// <summary>
			/// Stops following the scroll view.
			/// </summary>
			public void Detach()
			{
				this.element.Loaded -= this.Element_Loaded;
				this.element.Unloaded -= this.Element_Unloaded;
				this.Release();
			}

			private void Element_Loaded(object? Sender, EventArgs E)
			{
				this.Follow();
			}

			private void Element_Unloaded(object? Sender, EventArgs E)
			{
				this.Release();
			}

			private void Scroll_SizeChanged(object? Sender, EventArgs E)
			{
				this.Update();
			}

			private void Follow()
			{
				this.Release();

				for (Element? Parent = this.element.Parent; Parent is not null; Parent = Parent.Parent)
				{
					if (Parent is ScrollView Scroll)
					{
						this.scroll = Scroll;
						break;
					}
				}

				if (this.scroll is null)
					return;

				this.scroll.SizeChanged += this.Scroll_SizeChanged;
				this.Update();
			}

			private void Release()
			{
				if (this.scroll is null)
					return;

				this.scroll.SizeChanged -= this.Scroll_SizeChanged;
				this.scroll = null;
			}

			/// <summary>
			/// Sets the layout's minimum height to the scroll view's height, less the paddings and margins in between.
			/// </summary>
			private void Update()
			{
				if (this.scroll is null || this.scroll.Height <= 0)
					return;

				double Taken = this.scroll.Padding.VerticalThickness;

				if (this.element is View Self)
					Taken += Self.Margin.VerticalThickness;

				for (Element? Parent = this.element.Parent; Parent is not null && Parent != this.scroll; Parent = Parent.Parent)
				{
					if (Parent is Microsoft.Maui.IPadding Padded)
						Taken += Padded.Padding.VerticalThickness;

					if (Parent is View ParentView)
						Taken += ParentView.Margin.VerticalThickness;
				}

				this.element.MinimumHeightRequest = Math.Max(0, this.scroll.Height - Taken);
			}
		}
	}
}
