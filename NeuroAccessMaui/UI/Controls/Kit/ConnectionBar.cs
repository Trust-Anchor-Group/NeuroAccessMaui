using System.Windows.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A slim bar at the top of a page that says when the app is offline, connecting, or can't reach the server, with a
	/// way to try again, and when the server said no, with a way to see the details. It is hidden while the app is
	/// connected, and screen readers read it out when it changes.
	/// </summary>
	/// <remarks>
	/// The bar only draws the state it is given. Whoever hosts it sets <see cref="State"/> and <see cref="Text"/>.
	/// </remarks>
	public class ConnectionBar : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="State"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StateProperty = BindableProperty.Create(
			nameof(State),
			typeof(ConnectionBarState),
			typeof(ConnectionBar),
			ConnectionBarState.Connected,
			propertyChanged: OnStateValueChanged);

		/// <summary>
		/// Identifies the <see cref="Text"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(ConnectionBar),
			string.Empty,
			propertyChanged: OnTextChanged);

		/// <summary>
		/// Identifies the <see cref="RetryCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty RetryCommandProperty = BindableProperty.Create(
			nameof(RetryCommand),
			typeof(ICommand),
			typeof(ConnectionBar),
			null,
			propertyChanged: OnStateChanged);

		/// <summary>
		/// Identifies the <see cref="RetryText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty RetryTextProperty = BindableProperty.Create(
			nameof(RetryText),
			typeof(string),
			typeof(ConnectionBar),
			null,
			propertyChanged: OnStateChanged);

		/// <summary>
		/// Identifies the <see cref="RetryAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty RetryAutomationIdProperty = BindableProperty.Create(
			nameof(RetryAutomationId),
			typeof(string),
			typeof(ConnectionBar),
			null,
			propertyChanged: OnStateChanged);

		/// <summary>
		/// Identifies the <see cref="DetailsCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DetailsCommandProperty = BindableProperty.Create(
			nameof(DetailsCommand),
			typeof(ICommand),
			typeof(ConnectionBar),
			null,
			propertyChanged: OnStateChanged);

		/// <summary>
		/// Identifies the <see cref="DetailsAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DetailsAutomationIdProperty = BindableProperty.Create(
			nameof(DetailsAutomationId),
			typeof(string),
			typeof(ConnectionBar),
			null,
			propertyChanged: OnStateChanged);

		private readonly InfoBanner banner;

		/// <summary>
		/// Creates a connection bar.
		/// </summary>
		public ConnectionBar()
		{
			this.banner = new InfoBanner
			{
				Padding = new Thickness(12, 8),
				MinimumHeightRequest = TemplatedButton.MinimumTouchSize,
				StrokeShape = KitShapes.Rounded("TileCornerRadius")
			};

			this.RetryText = ServiceRef.Localizer[nameof(AppResources.TryAgain)];
			this.Content = this.banner;
			this.ApplyState();
		}

		/// <summary>
		/// What the bar shows.
		/// </summary>
		public ConnectionBarState State
		{
			get => (ConnectionBarState)this.GetValue(StateProperty);
			set => this.SetValue(StateProperty, value);
		}

		/// <summary>
		/// The message, such as "No internet. Showing what is saved on this phone."
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// What trying again does. The action shows only when the server can't be reached.
		/// </summary>
		public ICommand? RetryCommand
		{
			get => (ICommand?)this.GetValue(RetryCommandProperty);
			set => this.SetValue(RetryCommandProperty, value);
		}

		/// <summary>
		/// The text of the action that tries again. It is "Try again" unless set.
		/// </summary>
		public string? RetryText
		{
			get => (string?)this.GetValue(RetryTextProperty);
			set => this.SetValue(RetryTextProperty, value);
		}

		/// <summary>
		/// The automation id of the action that tries again, from <c>AutomationIds</c>.
		/// </summary>
		public string? RetryAutomationId
		{
			get => (string?)this.GetValue(RetryAutomationIdProperty);
			set => this.SetValue(RetryAutomationIdProperty, value);
		}

		/// <summary>
		/// What the Details action does. The action shows when the server said no: a pause, a block, a turned-off account,
		/// or a phone that lost access.
		/// </summary>
		public ICommand? DetailsCommand
		{
			get => (ICommand?)this.GetValue(DetailsCommandProperty);
			set => this.SetValue(DetailsCommandProperty, value);
		}

		/// <summary>
		/// The automation id of the Details action, from <c>AutomationIds</c>.
		/// </summary>
		public string? DetailsAutomationId
		{
			get => (string?)this.GetValue(DetailsAutomationIdProperty);
			set => this.SetValue(DetailsAutomationIdProperty, value);
		}

		private static void OnStateValueChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ConnectionBar Bar = (ConnectionBar)Bindable;
			Bar.ApplyState();
			Bar.AnnounceIfShown();
		}

		private static void OnStateChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ConnectionBar)Bindable).ApplyState();
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ConnectionBar Bar = (ConnectionBar)Bindable;
			Bar.banner.Text = (string)NewValue;
			Bar.AnnounceIfShown();
		}

		/// <summary>
		/// Reads the message out when the bar shows a new state or message. Nothing is read while the bar is hidden.
		/// </summary>
		private void AnnounceIfShown()
		{
			if (this.State != ConnectionBarState.Connected)
				ScreenReader.Announce(this.Text);
		}

		/// <summary>
		/// Picks the tint, the icon and the action for the state: Try again when the server can't be reached, and Details
		/// when the server said no, which never offers to try again.
		/// </summary>
		private void ApplyState()
		{
			ConnectionBarState State = this.State;

			this.IsVisible = State != ConnectionBarState.Connected;
			this.banner.Tint = State switch
			{
				ConnectionBarState.Connecting => Tint.Blue,
				ConnectionBarState.Unreachable or ConnectionBarState.Paused => Tint.Orange,
				ConnectionBarState.Blocked or ConnectionBarState.TurnedOff or ConnectionBarState.LostAccess => Tint.Red,
				_ => Tint.Grey
			};
			this.banner.Icon = State switch
			{
				ConnectionBarState.Unreachable => KitIcons.Warning,
				ConnectionBarState.Paused => KitIcons.Clock,
				ConnectionBarState.Blocked => KitIcons.Blocked,
				ConnectionBarState.TurnedOff => KitIcons.PersonOff,
				ConnectionBarState.LostAccess => KitIcons.LostAccess,
				_ => KitIcons.Offline
			};
			this.banner.ShowsProgress = State == ConnectionBarState.Connecting;

			if (State == ConnectionBarState.Unreachable)
			{
				this.banner.ActionText = this.RetryText;
				this.banner.ActionCommand = this.RetryCommand;
				this.banner.ActionAutomationId = this.RetryAutomationId;
			}
			else if (State is ConnectionBarState.Paused or ConnectionBarState.Blocked or ConnectionBarState.TurnedOff or
				ConnectionBarState.LostAccess)
			{
				this.banner.ActionText = ServiceRef.Localizer[nameof(AppResources.Details)];
				this.banner.ActionCommand = this.DetailsCommand;
				this.banner.ActionAutomationId = this.DetailsAutomationId;
			}
			else
			{
				this.banner.ActionText = null;
				this.banner.ActionCommand = null;
			}
		}
	}
}
