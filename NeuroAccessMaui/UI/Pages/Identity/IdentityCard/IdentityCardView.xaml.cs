using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// The ID card that Your ID and Show my ID share, so the two always show an ID the same way: what the ID is called and its
	/// state, the picture, the name, when the person was born, their nationality, when the ID is valid until, what the state
	/// means, and who verified the ID.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The binding context is an <see cref="IdentityCardFace"/>, made by <see cref="IdentityCardBuilder"/>. Without one the
	/// card is hidden.
	/// </para>
	/// <para>
	/// Show my ID asks for two things Your ID doesn't: the large card, with a larger picture and name, for someone who checks
	/// the ID by looking (<see cref="IsLarge"/>), and a soft band of light that sweeps across the card while the page is shown
	/// (<see cref="ShowsSheen"/> and <see cref="IsSheenRunning"/>).
	/// </para>
	/// </remarks>
	public partial class IdentityCardView : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="IsLarge"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsLargeProperty = BindableProperty.Create(
			nameof(IsLarge),
			typeof(bool),
			typeof(IdentityCardView),
			false,
			propertyChanged: OnIsLargeChanged);

		/// <summary>
		/// Identifies the <see cref="ShowsSheen"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsSheenProperty = BindableProperty.Create(
			nameof(ShowsSheen),
			typeof(bool),
			typeof(IdentityCardView),
			false,
			propertyChanged: OnSheenChanged);

		/// <summary>
		/// Identifies the <see cref="IsSheenRunning"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsSheenRunningProperty = BindableProperty.Create(
			nameof(IsSheenRunning),
			typeof(bool),
			typeof(IdentityCardView),
			false,
			propertyChanged: OnSheenChanged);

		/// <summary>
		/// Creates the card.
		/// </summary>
		public IdentityCardView()
		{
			this.InitializeComponent();
			this.IsVisible = false;
			this.ApplySize();
			this.ApplySheen();
		}

		/// <summary>
		/// If the card is the large one, with a larger picture and name, as on Show my ID.
		/// </summary>
		public bool IsLarge
		{
			get => (bool)this.GetValue(IsLargeProperty);
			set => this.SetValue(IsLargeProperty, value);
		}

		/// <summary>
		/// If the card has the band of light that sweeps across it, as on Show my ID. Off by default.
		/// </summary>
		public bool ShowsSheen
		{
			get => (bool)this.GetValue(ShowsSheenProperty);
			set => this.SetValue(ShowsSheenProperty, value);
		}

		/// <summary>
		/// If the band of light moves now: while the page is shown and the app is in the foreground. The page that shows the
		/// card sets it.
		/// </summary>
		public bool IsSheenRunning
		{
			get => (bool)this.GetValue(IsSheenRunningProperty);
			set => this.SetValue(IsSheenRunningProperty, value);
		}

		/// <inheritdoc/>
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();

			// The card shows only what an ID card says, and nothing while there is none.
			this.IsVisible = this.BindingContext is IdentityCardFace;
			this.ApplySheen();
		}

		private static void OnIsLargeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((IdentityCardView)Bindable).ApplySize();
		}

		private static void OnSheenChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((IdentityCardView)Bindable).ApplySheen();
		}

		/// <summary>
		/// Sizes the picture and the name for the large card or the normal one.
		/// </summary>
		private void ApplySize()
		{
			this.Picture.Size = this.IsLarge ? AvatarSize.PortraitLarge : AvatarSize.Portrait;
			this.NameLabel.SetDynamicResource(Label.FontSizeProperty, this.IsLarge ? "FontSize5xl" : "FontSize4xl");
		}

		/// <summary>
		/// Shows the band of light on a card that has it, and moves it while the page runs it and the card shows an ID.
		/// </summary>
		private void ApplySheen()
		{
			this.Sheen.IsVisible = this.ShowsSheen;
			this.Sheen.IsRunning = this.ShowsSheen && this.IsSheenRunning && this.BindingContext is IdentityCardFace;
		}
	}
}
