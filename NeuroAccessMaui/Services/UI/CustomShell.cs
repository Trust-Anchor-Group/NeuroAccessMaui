using NeuroAccessMaui.UI.Pages;
using NeuroAccessMaui.UI.Pages.Startup;             // for LoadingPage
using NeuroAccessMaui.UI;
using NeuroAccessMaui.UI.Popups;
using NeuroAccessMaui.UI.Popups.Alerts;
using ControlsVisualElement = Microsoft.Maui.Controls.VisualElement;
using Microsoft.Maui.Devices;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Behaviors;
using NeuroAccessMaui.Animations;
using NeuroAccessMaui.Services.Theme;

namespace NeuroAccessMaui.Services.UI
{
    /// <summary>
    /// Custom shell hosting app content, popups and Toast layers.
    /// </summary>
    public class CustomShell : ContentPage, IShellPresenter
    {
        private readonly Grid layout;
        private readonly ContentView topBar;
        private readonly ContentView navBar;
        private readonly ContentView contentHostA;
        private readonly ContentView contentHostB;
        private bool isSlotAActive = true;
        private readonly Grid popupOverlay;
        private readonly BoxView popupBackground;
        private readonly Grid popupHost;
        private PopupVisualState? currentPopupState;
        private readonly Grid toastLayer;
        private readonly Thickness toastBasePadding = new Thickness(16, 32, 16, 16);
        private readonly IKeyboardInsetsService keyboardInsetsService;
        private readonly IAnimationCoordinator animationCoordinator;
        private View? activeToast;
        private ToastPlacement activeToastPlacement = ToastPlacement.Top;
        private ContentView? currentScreen;
        private double currentKeyboardInset;
        private bool isKeyboardVisible;
		private const double alertDimOpacity = 0.7;
		private const double alertDimOverPopupOpacity = 0.35;
		private readonly Grid alertOverlay;
		private readonly BoxView alertBackground;
		private readonly Grid alertHost;
		private AlertSheet? activeAlert;
        public event EventHandler? PopupBackgroundTapped;
        public event EventHandler? PopupBackRequested;

        /// <summary>
        /// Initializes a new instance of <see cref="CustomShell"/>.
        /// </summary>
        public CustomShell(LoadingPage loadingPage, IKeyboardInsetsService keyboardInsetsService, IAnimationCoordinator animationCoordinator)
            : this((BaseContentPage)loadingPage, keyboardInsetsService, animationCoordinator)
        {
        }

        /// <summary>Creates a shell with an explicitly supplied initial screen.</summary>
        /// <param name="InitialScreen">The first screen, whose host owns its initialization.</param>
        /// <param name="KeyboardInsetsService">The keyboard inset provider.</param>
        /// <param name="AnimationCoordinator">The screen animation coordinator.</param>
        public CustomShell(BaseContentPage InitialScreen, IKeyboardInsetsService KeyboardInsetsService, IAnimationCoordinator AnimationCoordinator)
        {
            ArgumentNullException.ThrowIfNull(InitialScreen);
            ArgumentNullException.ThrowIfNull(KeyboardInsetsService);
            ArgumentNullException.ThrowIfNull(AnimationCoordinator);
            this.keyboardInsetsService = KeyboardInsetsService;
            this.animationCoordinator = AnimationCoordinator;
            this.currentKeyboardInset = this.keyboardInsetsService.KeyboardHeight;
            this.isKeyboardVisible = this.keyboardInsetsService.IsKeyboardVisible;
            this.keyboardInsetsService.KeyboardInsetChanged += this.OnKeyboardInsetChanged;

            this.layout = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                    new RowDefinition { Height = GridLength.Auto }
                }
            };
			this.layout.SetDynamicResource(Grid.BackgroundColorProperty, "SurfaceBackgroundWL");

            this.topBar = new ContentView { IsVisible = false };
            this.navBar = new ContentView { IsVisible = false };
            this.contentHostA = new ContentView();
            this.contentHostB = new ContentView();
            this.contentHostA.IsVisible = true;
            this.contentHostB.IsVisible = false;

			// The dim behind popups is dark in both themes; each popup sets how strong it is through the opacity.
			this.popupBackground = new BoxView { Opacity = 0 };
			this.popupBackground.SetDynamicResource(BoxView.ColorProperty, "SurfaceSpecialDim");
			this.popupOverlay = new Grid { IsVisible = false, InputTransparent = false };
			this.popupOverlay.Add(this.popupBackground);
			this.popupHost = new Grid { VerticalOptions = LayoutOptions.Fill, HorizontalOptions = LayoutOptions.Fill };
			this.popupOverlay.Add(this.popupHost);
            this.popupOverlay.SafeAreaEdges = SafeAreaEdges.None;
			// The host is padded by the safe area itself, see UpdateOverlayInsets, so it must not also get the platform's inset.
			this.popupHost.SafeAreaEdges = SafeAreaEdges.None;

			TapGestureRecognizer popupBackgroundTap = new();
            popupBackgroundTap.Tapped += this.OnPopupBackgroundTapped;
            this.popupBackground.GestureRecognizers.Add(popupBackgroundTap);

			// Alerts have a layer of their own above the popups, so an alert shows over an open sheet, such as the PIN sheet,
			// without closing it, and closing every popup leaves it open. Its host is padded like the popup host.
			this.alertBackground = new BoxView { Opacity = 0 };
			this.alertBackground.SetDynamicResource(BoxView.ColorProperty, "SurfaceSpecialDim");
			this.alertHost = new Grid { VerticalOptions = LayoutOptions.Fill, HorizontalOptions = LayoutOptions.Fill };
			this.alertHost.SafeAreaEdges = SafeAreaEdges.None;
			this.alertOverlay = new Grid { IsVisible = false };
			this.alertOverlay.SafeAreaEdges = SafeAreaEdges.None;
			this.alertOverlay.Add(this.alertBackground);
			this.alertOverlay.Add(this.alertHost);

			TapGestureRecognizer AlertBackgroundTap = new();
			AlertBackgroundTap.Tapped += this.OnAlertBackgroundTapped;
			this.alertBackground.GestureRecognizers.Add(AlertBackgroundTap);

            this.toastLayer = new Grid { IsVisible = false, InputTransparent = false, Padding = this.toastBasePadding, VerticalOptions = LayoutOptions.Fill, HorizontalOptions = LayoutOptions.Fill };
            this.toastLayer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            this.toastLayer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            this.toastLayer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            this.toastLayer.SafeAreaEdges = SafeAreaEdges.None;


            this.layout.Add(this.topBar, 0, 0);
            this.layout.Add(this.contentHostA, 0, 1);
            this.layout.Add(this.contentHostB, 0, 1);
            this.layout.Add(this.navBar, 0, 2);
            this.layout.Add(this.popupOverlay);
            Grid.SetRowSpan(this.popupOverlay, 3);
			this.layout.Add(this.alertOverlay);
			Grid.SetRowSpan(this.alertOverlay, 3);
            this.layout.Add(this.toastLayer);
            Grid.SetRowSpan(this.toastLayer, 3);

            // The shell applies safe-area and keyboard insets itself (see ApplyInsetsToHost), so MAUI must not add its own.
            this.layout.SafeAreaEdges = SafeAreaEdges.None;
            this.SafeAreaEdges = SafeAreaEdges.None;
            this.HideSoftInputOnTapped = true;

            this.Content = this.layout;
            this.Padding = 0;
            this.SetDynamicResource(BackgroundColorProperty, "SurfaceBackgroundWL");
            
            BaseContentPage loadingPageInstance = InitialScreen;
            this.contentHostA.Content = loadingPageInstance;
            this.contentHostB.Content = null;
            this.currentScreen = loadingPageInstance;
	            Thickness initialSafeArea = this.ApplyInsetsToHost(this.contentHostA, loadingPageInstance, false, false);
	            this.UpdateOverlayInsets(initialSafeArea, false);

            this.Dispatcher.Dispatch(async () => await this.InitializeLoadingPageAsync());

#if !WINDOWS
			// The behaviour keeps the status bar transparent over the shell, which draws edge to edge. The theme service sets
			// the icons of the bars whenever the colours change; the behaviour is kept in step with it, so that it never sets
			// an old style again.
			StatusBarBehavior StatusBehaviour = new() { StatusBarColor = Colors.Transparent, StatusBarStyle = GetStatusBarStyle(SystemBars.UsesDarkIcons()) };
			this.Behaviors.Add(StatusBehaviour);
			ServiceRef.ThemeService.ThemeApplied += (Sender, Args) => StatusBehaviour.StatusBarStyle = GetStatusBarStyle(SystemBars.UsesDarkIcons());
#endif
			this.SizeChanged += this.OnShellSizeChanged;
        }

        private Task? loadingTask;

        /// <summary>Starts or rejoins loading-page work after a successful foreground activation.</summary>
        /// <returns>The observed loading-page operation.</returns>
        internal Task InitializeLoadingPageAsync()
        {
            if (this.currentScreen is not LoadingPage Page)
                return Task.CompletedTask;
            if (this.loadingTask?.IsCompleted != false)
                this.loadingTask = this.InitializeLoadingPageAsync(Page);
            return this.loadingTask;
        }

        private async Task InitializeLoadingPageAsync(LoadingPage Page)
        {
            try
            {
                await App.WaitForServicesAsync();
                await Page.OnInitializeAsync();
                await Page.OnAppearingAsync();
                UiTelemetry.LogPageAppeared(ServiceRef.LogService, Page, "Startup");
            }
            catch (Exception Ex) when (App.IsLifecycleException(Ex)) { }
            catch (Exception Ex)
            {
                UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, Page, "Appearing", "Startup", Ex);
                ServiceRef.LogService.LogException(Ex);
            }
        }

#if !WINDOWS
        /// <summary>
		/// Picks the status bar content style that stays readable on the colours the app shows.
        /// </summary>
		/// <param name="DarkIcons">If the bars need dark icons, as <see cref="SystemBars.UsesDarkIcons"/> decides.</param>
		/// <returns>Dark content for dark icons, light content otherwise.</returns>
		private static StatusBarStyle GetStatusBarStyle(bool DarkIcons)
        {
			return DarkIcons ? StatusBarStyle.DarkContent : StatusBarStyle.LightContent;
        }
#endif

        private void OnPopupBackgroundTapped(object? sender, EventArgs e)
        {
            if (this.currentPopupState is null)
                return;
            if (!this.currentPopupState.AllowBackgroundTap)
                return;
            this.PopupBackgroundTapped?.Invoke(this, EventArgs.Empty);
        }

        public BaseContentPage? CurrentPage => this.currentScreen as BaseContentPage;

        public async Task ShowScreen(ContentView Screen, TransitionType Transition = TransitionType.Fade)
        {
            ContentView ActiveSlot = this.isSlotAActive ? this.contentHostA : this.contentHostB;
            ContentView InactiveSlot = this.isSlotAActive ? this.contentHostB : this.contentHostA;
            BaseContentPage? OutgoingPage = ActiveSlot.Content as BaseContentPage;

            InactiveSlot.Content = Screen;
            InactiveSlot.BindingContext = Screen.BindingContext;
            InactiveSlot.IsVisible = true;
            _ = this.ApplyInsetsToHost(InactiveSlot, Screen, false, false);
            this.UpdateBars(Screen);

            AnimationContextOptions ContextOptions = this.CreateAnimationContextOptions();
            try
            {
                if (Transition == TransitionType.Fade)
                {
                    await this.animationCoordinator.PlayTransitionAsync(AnimationKeys.Shell.PageCrossFade, InactiveSlot, ActiveSlot, null, ContextOptions);
                }
                else if (Transition == TransitionType.SwipeLeft)
                {
                    await this.animationCoordinator.PlayTransitionAsync(AnimationKeys.Shell.PageSlideLeft, InactiveSlot, ActiveSlot, null, ContextOptions);
                }
                else if (Transition == TransitionType.SwipeRight)
                {
                    await this.animationCoordinator.PlayTransitionAsync(AnimationKeys.Shell.PageSlideRight, InactiveSlot, ActiveSlot, null, ContextOptions);
                }
                else
                {
                    InactiveSlot.Opacity = 1;
                    ActiveSlot.Opacity = 1;
                }
            }
            finally
            {
                InactiveSlot.TranslationX = 0;
                ActiveSlot.TranslationX = 0;
                InactiveSlot.Opacity = 1;
                ActiveSlot.Opacity = 1;
            }

            if (OutgoingPage is not null)
            {
                try { await OutgoingPage.OnDisappearingAsync(); }
                catch (Exception ex)
                {
                    UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, OutgoingPage, "Disappearing", "ShowScreen", ex);
                    ServiceRef.LogService.LogException(ex);
                }
            }

            ActiveSlot.IsVisible = false;
            ActiveSlot.Content = null;
            this.isSlotAActive = !this.isSlotAActive;
            this.currentScreen = Screen;
            ContentView NewlyActiveSlot = this.isSlotAActive ? this.contentHostA : this.contentHostB;
	            Thickness SafeAreaThickness = this.ApplyInsetsToHost(NewlyActiveSlot, Screen, false, true);
	            this.UpdateOverlayInsets(SafeAreaThickness, false);
        }

        public async Task ShowPopup(ContentView popup, PopupTransition transition, PopupVisualState visualState)
        {
            ArgumentNullException.ThrowIfNull(popup);
            ArgumentNullException.ThrowIfNull(visualState);

            bool overlayWasVisible = this.popupOverlay.IsVisible;
            if (!overlayWasVisible)
            {
                this.popupOverlay.IsVisible = true;
                this.popupBackground.Opacity = 0;
            }

            this.ApplyOverlayInteractionState(visualState);

            double targetOpacity = visualState.OverlayOpacity;
            double currentOpacity = this.popupBackground.Opacity;
            if (!overlayWasVisible)
            {
                await this.FadePopupBackgroundAsync(targetOpacity, 150);
            }
            else if (Math.Abs(currentOpacity - targetOpacity) > 0.01)
            {
                await this.FadePopupBackgroundAsync(targetOpacity, 120);
            }

            if (popup is BasePopupView popupView)
            {
                popupView.BackgroundTapped -= this.OnPopupBackgroundTapped;
                popupView.BackgroundTapped += this.OnPopupBackgroundTapped;
            }

			this.popupHost.Children.Add(popup);
			this.NotifyKeyboardAwareTargets(popup);
			popup.ZIndex = this.popupHost.Children.Count;

			if (transition == PopupTransition.None)
			{
				popup.Opacity = 1;
				popup.Scale = 1;
				popup.TranslationX = 0;
				popup.TranslationY = 0;
			}
			else
			{
				AnimationKey? ShowKey = transition switch
				{
					PopupTransition.Fade => AnimationKeys.Shell.PopupShowFade,
					PopupTransition.Scale => AnimationKeys.Shell.PopupShowScale,
					PopupTransition.SlideUp => AnimationKeys.Shell.PopupShowSlideUp,
					_ => (AnimationKey?)null
				};

				if (ShowKey.HasValue)
					await this.animationCoordinator.PlayAsync(ShowKey.Value, popup, null, this.CreateAnimationContextOptions());
				else
					popup.Opacity = 1;
			}

			popup.TranslationX = 0;
			popup.TranslationY = 0;
			popup.Scale = 1;
			popup.Opacity = 1;

			this.currentPopupState = visualState;
		}

		public async Task HidePopup(ContentView popup, PopupTransition transition, PopupVisualState? nextVisualState)
		{
			ArgumentNullException.ThrowIfNull(popup);

			if (transition == PopupTransition.None)
			{
				popup.Opacity = 0;
			}
			else
			{
				AnimationKey? HideKey = transition switch
				{
					PopupTransition.Fade => AnimationKeys.Shell.PopupHideFade,
					PopupTransition.Scale => AnimationKeys.Shell.PopupHideScale,
					PopupTransition.SlideUp => AnimationKeys.Shell.PopupHideSlideUp,
					_ => (AnimationKey?)null
				};

				if (HideKey.HasValue)
					await this.animationCoordinator.PlayAsync(HideKey.Value, popup, null, this.CreateAnimationContextOptions());
				else
					popup.Opacity = 0;
			}

			popup.TranslationX = 0;
			popup.TranslationY = 0;
			popup.Scale = 1;
			popup.Opacity = 0;
			if (popup is BasePopupView popupView)
				popupView.BackgroundTapped -= this.OnPopupBackgroundTapped;

			this.popupHost.Children.Remove(popup);

            if (nextVisualState is null)
            {
                await this.FadePopupBackgroundAsync(0, 150);
                this.popupOverlay.IsVisible = false;
                this.popupOverlay.InputTransparent = true;
                this.currentPopupState = null;

				// An alert shown over the sheet dimmed less, as the sheet dimmed the page too. Now it dims the page alone.
				if (this.activeAlert is not null)
					await this.FadeAlertBackgroundAsync(alertDimOpacity, 150);
            }
            else
            {
                this.ApplyOverlayInteractionState(nextVisualState);
                double targetOpacity = nextVisualState.OverlayOpacity;
                double currentOpacity = this.popupBackground.Opacity;
                if (!this.popupOverlay.IsVisible)
                    this.popupOverlay.IsVisible = true;
                if (Math.Abs(currentOpacity - targetOpacity) > 0.01)
                    await this.FadePopupBackgroundAsync(targetOpacity, 120);
                this.currentPopupState = nextVisualState;
            }
        }

		/// <summary>
		/// Fades the dimmed popup backdrop to the given opacity, or sets it at once when motion is reduced.
		/// </summary>
		/// <param name="TargetOpacity">The opacity to end at.</param>
		/// <param name="Duration">The fade length in milliseconds.</param>
		/// <returns>A task that completes when the backdrop has reached the opacity.</returns>
		private Task FadePopupBackgroundAsync(double TargetOpacity, uint Duration)
		{
			if (MotionPreferences.ReduceMotion)
			{
				Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(this.popupBackground);
				this.popupBackground.Opacity = TargetOpacity;
				return Task.CompletedTask;
			}

			return this.popupBackground.FadeToAsync(TargetOpacity, Duration, Easing.CubicOut);
		}

		/// <summary>
		/// Shows an alert on the alert layer, above the page and any open popups, which stay open under it. While it shows,
		/// the page and the popups under it are hidden from screen readers.
		/// </summary>
		/// <param name="Alert">The alert.</param>
		/// <returns>A task that completes when the alert has slid in.</returns>
		public async Task ShowAlertAsync(AlertSheet Alert)
		{
			ArgumentNullException.ThrowIfNull(Alert);

			this.activeAlert = Alert;
			Alert.BackgroundTapped += this.OnAlertBackgroundTapped;
			this.SetHiddenFromScreenReaders(true);

			// The sheet is added unseen, so it can't be seen or tapped in its final place before it slides in.
			Alert.Opacity = 0;
			this.alertBackground.Opacity = 0;
			this.alertOverlay.IsVisible = true;
			this.alertHost.Children.Add(Alert);
			this.NotifyKeyboardAwareTargets(Alert);

			// Over an open sheet, which already dims the page, the alert dims less.
			double DimOpacity = this.popupOverlay.IsVisible ? alertDimOverPopupOpacity : alertDimOpacity;
			await this.FadeAlertBackgroundAsync(DimOpacity, 150);
			await this.animationCoordinator.PlayAsync(AnimationKeys.Shell.PopupShowSlideUp, Alert, null,
				this.CreateAnimationContextOptions());

			Alert.TranslationX = 0;
			Alert.TranslationY = 0;
			Alert.Scale = 1;
			Alert.Opacity = 1;
		}

		/// <summary>
		/// Takes an alert off the alert layer. Once the layer is empty, the page and the popups under it can be reached by
		/// screen readers again.
		/// </summary>
		/// <param name="Alert">The alert.</param>
		/// <returns>A task that completes when the alert has slid out.</returns>
		public async Task HideAlertAsync(AlertSheet Alert)
		{
			ArgumentNullException.ThrowIfNull(Alert);

			Alert.BackgroundTapped -= this.OnAlertBackgroundTapped;

			if (this.alertHost.Children.Contains(Alert))
			{
				try
				{
					await this.animationCoordinator.PlayAsync(AnimationKeys.Shell.PopupHideSlideUp, Alert, null,
						this.CreateAnimationContextOptions());
				}
				catch (Exception Ex)
				{
					// The alert is taken off even if it could not slide out, or it would cover the app.
					ServiceRef.LogService.LogException(Ex);
				}

				this.alertHost.Children.Remove(Alert);
			}

			if (ReferenceEquals(this.activeAlert, Alert))
				this.activeAlert = null;

			if (this.alertHost.Children.Count == 0)
			{
				try
				{
					await this.FadeAlertBackgroundAsync(0, 150);
				}
				finally
				{
					// Even if the dim could not fade, the empty layer must not keep taking taps or hide the app from screen readers.
					this.alertOverlay.IsVisible = false;
					this.SetHiddenFromScreenReaders(false);
				}
			}
		}

		/// <summary>
		/// If an alert shows on the alert layer.
		/// </summary>
		public bool HasOpenAlert => this.activeAlert is not null;

		/// <summary>
		/// Closes the alert that shows, if any, as Cancel does. Used when the shell is about to be taken off the window, where
		/// nobody could answer the alert.
		/// </summary>
		public void CancelAlert()
		{
			this.activeAlert?.Cancel();
		}

		/// <summary>
		/// Fades the dim behind alerts to the given opacity, or sets it at once when motion is reduced.
		/// </summary>
		/// <param name="TargetOpacity">The opacity to end at.</param>
		/// <param name="Duration">The fade length in milliseconds.</param>
		/// <returns>A task that completes when the dim has reached the opacity.</returns>
		private Task FadeAlertBackgroundAsync(double TargetOpacity, uint Duration)
		{
			if (MotionPreferences.ReduceMotion)
			{
				Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(this.alertBackground);
				this.alertBackground.Opacity = TargetOpacity;
				return Task.CompletedTask;
			}

			return this.alertBackground.FadeToAsync(TargetOpacity, Duration, Easing.CubicOut);
		}

		/// <summary>
		/// Closes the alert as Cancel does after a tap outside it, unless it is a confirm, which only its buttons and Back
		/// close.
		/// </summary>
		/// <param name="Sender">The dim behind the alert, or the alert's own area outside its sheet.</param>
		/// <param name="Args">Not used.</param>
		private void OnAlertBackgroundTapped(object? Sender, EventArgs Args)
		{
			if (this.activeAlert is not null && this.activeAlert.CloseOnBackgroundTap)
				this.activeAlert.Cancel();
		}

		/// <summary>
		/// Hides the bars, the page and the popup layer from screen readers while an alert shows, so they start at the alert's
		/// title and can't reach what is behind it, or makes them reachable again.
		/// </summary>
		/// <param name="Hidden">If they are hidden.</param>
		private void SetHiddenFromScreenReaders(bool Hidden)
		{
			View[] Parts = [this.topBar, this.contentHostA, this.contentHostB, this.navBar, this.popupOverlay];

			// Set on the platform views: on Android, AutomationProperties.ExcludedWithChildren hides them but false does not
			// make them reachable again.
			foreach (View Part in Parts)
			{
#if ANDROID
				if (Part.Handler?.PlatformView is Android.Views.View Native)
				{
					Native.ImportantForAccessibility = Hidden
						? Android.Views.ImportantForAccessibility.NoHideDescendants
						: Android.Views.ImportantForAccessibility.Auto;
				}
#elif IOS || MACCATALYST
				if (Part.Handler?.PlatformView is UIKit.UIView Native)
					Native.AccessibilityElementsHidden = Hidden;
#else
				AutomationProperties.SetExcludedWithChildren(Part, Hidden);
#endif
			}
		}

		/// <summary>
		/// Gets how far a toast at the bottom is lifted so it sits above the tab bar, which the toast layer's padding does not
		/// cover. While the keyboard is open, or the page has no tab bar, it is not lifted.
		/// </summary>
		/// <returns>The lift.</returns>
		private double GetTabBarLift()
		{
			if (!this.navBar.IsVisible || this.isKeyboardVisible || this.navBar.Height <= 0)
				return 0;

			// The toast layer is already padded for the bottom safe area, which the tab bar's own padding repeats.
			return Math.Max(0, this.navBar.Height - this.navBar.Padding.Bottom);
		}

		public async Task ShowToast(View Toast, ToastTransition Transition = ToastTransition.SlideFromTop, ToastPlacement Placement = ToastPlacement.Top)
		{
			ArgumentNullException.ThrowIfNull(Toast);
			if (this.activeToast is not null)
				this.toastLayer.Children.Remove(this.activeToast);
			this.activeToast = Toast;
			this.activeToastPlacement = Placement;
			if (Placement == ToastPlacement.Bottom)
				Toast.Margin = new Thickness(0, 0, 0, this.GetTabBarLift());
			int TargetRow = Placement == ToastPlacement.Top ? 0 : 2;
			Grid.SetRow(Toast, TargetRow);
			if (!this.toastLayer.Children.Contains(Toast))
				this.toastLayer.Children.Add(Toast);
			if (Toast is BindableObject toastBindable)
				this.NotifyKeyboardAwareTargets(toastBindable);
			this.toastLayer.IsVisible = true;

			AnimationKey? ShowKey = Transition switch
			{
				ToastTransition.Fade => AnimationKeys.Shell.ToastShowFade,
				ToastTransition.SlideFromBottom => AnimationKeys.Shell.ToastShowSlideBottom,
				ToastTransition.SlideFromTop when Placement == ToastPlacement.Bottom => AnimationKeys.Shell.ToastShowSlideBottom,
				ToastTransition.SlideFromTop => AnimationKeys.Shell.ToastShowSlideTop,
				_ => (AnimationKey?)null
			};

			if (ShowKey.HasValue)
			{
				await this.animationCoordinator.PlayAsync(ShowKey.Value, Toast, null, this.CreateAnimationContextOptions());
			}
			else
			{
				Toast.Opacity = 1;
				Toast.TranslationX = 0;
				Toast.TranslationY = 0;
			}

			Toast.TranslationX = 0;
			Toast.TranslationY = 0;
			Toast.Opacity = 1;
		}

		public async Task HideToast(ToastTransition Transition = ToastTransition.SlideFromTop)
		{
			if (this.activeToast is null)
				return;
			View Toast = this.activeToast;

			AnimationKey? HideKey = Transition switch
			{
				ToastTransition.Fade => AnimationKeys.Shell.ToastHideFade,
				ToastTransition.SlideFromBottom => AnimationKeys.Shell.ToastHideSlideBottom,
				ToastTransition.SlideFromTop when this.activeToastPlacement == ToastPlacement.Bottom => AnimationKeys.Shell.ToastHideSlideBottom,
				ToastTransition.SlideFromTop => AnimationKeys.Shell.ToastHideSlideTop,
				_ => (AnimationKey?)null
			};

			if (HideKey.HasValue)
			{
				await this.animationCoordinator.PlayAsync(HideKey.Value, Toast, null, this.CreateAnimationContextOptions());
			}
			else
			{
				Toast.Opacity = 0;
			}

			this.toastLayer.Children.Remove(Toast);
			this.activeToast = null;
			this.activeToastPlacement = ToastPlacement.Top;
			if (this.toastLayer.Children.Count == 0)
				this.toastLayer.IsVisible = false;
		}

		private AnimationContextOptions CreateAnimationContextOptions()
		{
			double? ViewportWidth = this.Width > 0 ? this.Width : null;
			double? ViewportHeight = this.Height > 0 ? this.Height : null;
			return new AnimationContextOptions
			{
				KeyboardInset = this.currentKeyboardInset,
				ViewportWidth = ViewportWidth,
				ViewportHeight = ViewportHeight
			};
		}

		private void ApplyOverlayInteractionState(PopupVisualState visualState)
		{
			this.popupOverlay.InputTransparent = false;
		}

        private void OnShellSizeChanged(object? sender, EventArgs e)
        {
            if (this.currentScreen is null)
                return;

            ContentView ActiveSlot = this.isSlotAActive ? this.contentHostA : this.contentHostB;
	            Thickness SafeArea = this.ApplyInsetsToHost(ActiveSlot, this.currentScreen, false, true);
	            this.UpdateOverlayInsets(SafeArea, false);
        }

        private Thickness ApplyInsetsToHost(ContentView host, BindableObject screen, bool animate, bool notify)
        {
            ArgumentNullException.ThrowIfNull(screen);
            ArgumentNullException.ThrowIfNull(host);

            Thickness SafeAreaThickness = SafeArea.ResolveInsetsFor(screen);
            KeyboardInsetMode Mode = KeyboardInsets.GetMode(screen);
            double KeyboardInsetForPadding = Mode == KeyboardInsetMode.Automatic ? this.ResolveEffectiveKeyboardInset(SafeAreaThickness) : 0;
            Thickness TargetPadding = new Thickness(
                SafeAreaThickness.Left,
                SafeAreaThickness.Top,
                SafeAreaThickness.Right,
                SafeAreaThickness.Bottom + KeyboardInsetForPadding);

            this.SetViewPadding(host, TargetPadding, animate);

            if (notify)
                this.NotifyKeyboardAwareTargets(screen);

            return SafeAreaThickness;
        }

	        private void UpdateOverlayInsets(Thickness safeArea, bool animate)
        {
			double EffectiveKeyboardInset = this.ResolveOverlayKeyboardInset(safeArea);
            Thickness OverlayPadding = new Thickness(safeArea.Left, safeArea.Top, safeArea.Right, safeArea.Bottom + EffectiveKeyboardInset);

			// The popups keep clear of the system bars and the keyboard, while the dim behind them covers the whole window,
			// status bar included.
            this.SetViewPadding(this.popupHost, OverlayPadding, animate);
			this.SetViewPadding(this.alertHost, OverlayPadding, animate);

            Thickness ToastPadding = new Thickness(
                this.toastBasePadding.Left + safeArea.Left,
                this.toastBasePadding.Top + safeArea.Top,
                this.toastBasePadding.Right + safeArea.Right,
                this.toastBasePadding.Bottom + safeArea.Bottom + EffectiveKeyboardInset);
            this.SetViewPadding(this.toastLayer, ToastPadding, animate);

            Thickness TopBarPadding = new Thickness(safeArea.Left, safeArea.Top, safeArea.Right, 0);
            this.SetViewPadding(this.topBar, TopBarPadding, animate);

            Thickness NavBarPadding = new Thickness(safeArea.Left, 0, safeArea.Right, safeArea.Bottom);
            this.SetViewPadding(this.navBar, NavBarPadding, animate);
        }

        private double ResolveEffectiveKeyboardInset(Thickness safeArea)
        {
            double EffectiveInset = this.currentKeyboardInset;

            // On iOS the reported keyboard height already includes the home-indicator safe area.
            if (DeviceInfo.Platform == DevicePlatform.iOS)
            {
                EffectiveInset -= safeArea.Bottom;
            }

            if (EffectiveInset < 0)
                return 0;
            return EffectiveInset;
        }

		/// <summary>
		/// Gets the room to add below the popup layer and the toast layer while the keyboard is open: the whole distance from
		/// the page's bottom safe area to the keyboard's top edge, as <see cref="KeyboardOverlap"/> works out.
		/// </summary>
		/// <remarks>
		/// Pages keep <see cref="ResolveEffectiveKeyboardInset"/>. A page that leaves its bottom edge to itself pads that edge
		/// for the system bar on its own, as the main page's tab bar does, and that padding lies behind the keyboard. Popups
		/// and toasts have no such padding, so on Android, where the reported height leaves out the system bar, they would
		/// otherwise end up partly behind the keyboard on such a page.
		/// </remarks>
		/// <param name="PageSafeArea">The page's safe area, as the shell applies it.</param>
		/// <returns>The room, or 0 while the keyboard is closed.</returns>
		private double ResolveOverlayKeyboardInset(Thickness PageSafeArea)
		{
			// iOS reports the keyboard's height from the bottom of the screen. Android leaves out the bottom system bar.
			bool HeightIncludesBottomBar = DeviceInfo.Platform == DevicePlatform.iOS;
			double BottomBarInset = HeightIncludesBottomBar || this.currentKeyboardInset <= 0
				? 0
				: SafeArea.ResolveInsetsForMode(SafeAreaMode.Bottom).Bottom;

			return KeyboardOverlap.AboveSafeArea(this.currentKeyboardInset, HeightIncludesBottomBar, BottomBarInset,
				PageSafeArea.Bottom);
		}

        private void SetViewPadding(ControlsVisualElement view, Thickness targetPadding, bool animate)
        {
            if (!this.TryGetPadding(view, out Thickness currentPadding))
                return;

            if (!animate || MotionPreferences.ReduceMotion)
            {
                this.AssignPadding(view, targetPadding);
                return;
            }

            if (this.AreThicknessClose(currentPadding, targetPadding))
            {
                this.AssignPadding(view, targetPadding);
                return;
            }

            const uint Duration = 180;
            Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(view);
            view.Animate(
                "KeyboardPadding",
                progress => this.AssignPadding(view, this.InterpolateThickness(currentPadding, targetPadding, progress)),
                rate: 16,
                length: Duration,
                easing: Easing.CubicInOut,
                finished: (v, cancelled) => this.AssignPadding(view, targetPadding));
        }

        private bool TryGetPadding(ControlsVisualElement Element, out Thickness Padding)
        {
            switch (Element)
            {
                case Layout LayoutElement:
                    Padding = LayoutElement.Padding;
                    return true;
                case ContentView ContentViewElement:
                    Padding = ContentViewElement.Padding;
                    return true;
                case TemplatedView TemplatedViewElement:
                    Padding = TemplatedViewElement.Padding;
                    return true;
                case Border BorderElement:
                    Padding = BorderElement.Padding;
                    return true;
                default:
                    Padding = new Thickness(0);
                    return false;
            }
        }

        private void AssignPadding(ControlsVisualElement Element, Thickness Padding)
        {
            switch (Element)
            {
                case Layout LayoutElement:
                    LayoutElement.Padding = Padding;
                    break;
                case ContentView ContentViewElement:
                    ContentViewElement.Padding = Padding;
                    break;
                case TemplatedView TemplatedViewElement:
                    TemplatedViewElement.Padding = Padding;
                    break;
                case Border BorderElement:
                    BorderElement.Padding = Padding;
                    break;
            }
        }

        private Thickness InterpolateThickness(Thickness From, Thickness To, double Progress)
        {
            return new Thickness(
                this.InterpolateDouble(From.Left, To.Left, Progress),
                this.InterpolateDouble(From.Top, To.Top, Progress),
                this.InterpolateDouble(From.Right, To.Right, Progress),
                this.InterpolateDouble(From.Bottom, To.Bottom, Progress));
        }

        private double InterpolateDouble(double From, double To, double Progress)
        {
            return From + ((To - From) * Progress);
        }

        private bool AreThicknessClose(Thickness a, Thickness b)
        {
            return Math.Abs(a.Left - b.Left) < 0.5 &&
                   Math.Abs(a.Top - b.Top) < 0.5 &&
                   Math.Abs(a.Right - b.Right) < 0.5 &&
                   Math.Abs(a.Bottom - b.Bottom) < 0.5;
        }

        private void NotifyKeyboardAwareTargets(BindableObject Screen)
        {
            KeyboardInsetChangedEventArgs Args = new KeyboardInsetChangedEventArgs(this.currentKeyboardInset, this.isKeyboardVisible);

            if (Screen is IKeyboardInsetAware awareView)
                awareView.OnKeyboardInsetChanged(Args);

            if (Screen.BindingContext is IKeyboardInsetAware awareContext)
                awareContext.OnKeyboardInsetChanged(Args);
        }

        private void OnKeyboardInsetChanged(object? sender, KeyboardInsetChangedEventArgs e)
        {
            this.currentKeyboardInset = e.KeyboardHeight;
            this.isKeyboardVisible = e.IsVisible;

	            if (this.currentScreen is not null)
	            {
	                ContentView activeSlot = this.isSlotAActive ? this.contentHostA : this.contentHostB;
	                Thickness safeArea = this.ApplyInsetsToHost(activeSlot, this.currentScreen, true, true);
	                this.UpdateOverlayInsets(safeArea, true);
	            }

            foreach (Microsoft.Maui.IView Child in this.popupHost.Children)
            {
                if (Child is BindableObject bindableChild)
                    this.NotifyKeyboardAwareTargets(bindableChild);
            }

			foreach (Microsoft.Maui.IView Child in this.alertHost.Children)
			{
				if (Child is BindableObject AlertChild)
					this.NotifyKeyboardAwareTargets(AlertChild);
			}

            if (this.activeToast is BindableObject toastBindable)
                this.NotifyKeyboardAwareTargets(toastBindable);
        }

        public void UpdateBars(BindableObject Screen)
        {
            bool TopVisible = NavigationBars.GetTopBarVisible(Screen);
            bool NavVisible = NavigationBars.GetNavBarVisible(Screen);
            this.topBar.IsVisible = TopVisible;
            this.navBar.IsVisible = NavVisible;
            if (Screen is IBarContentProvider Provider)
            {
                this.topBar.Content = Provider.TopBarContent;
                this.navBar.Content = Provider.NavBarContent;
            }
            else
            {
                this.topBar.Content = null;
                this.navBar.Content = null;
            }

	            if (ReferenceEquals(Screen, this.currentScreen))
	            {
	                ContentView ActiveSlot = this.isSlotAActive ? this.contentHostA : this.contentHostB;
	                Thickness SafeAreaThickness = this.ApplyInsetsToHost(ActiveSlot, Screen, false, true);
	                this.UpdateOverlayInsets(SafeAreaThickness, false);
	            }
        }

        protected override bool OnBackButtonPressed()
        {
            try
            {
				// Back closes an alert as Cancel does, and never reaches the sheet or the page under it.
				if (this.activeAlert is not null)
				{
					this.activeAlert.Cancel();
					return true;
				}
                if (this.popupHost.Children.Count > 0)
                {
                    this.PopupBackRequested?.Invoke(this, EventArgs.Empty);
                    return true;
                }
                if (this.activeToast is not null)
                {
                    _ = this.Dispatcher.DispatchAsync(async () => await this.HideToast());
                    return true;
                }
                NavigationService? nav = ServiceRef.Provider.GetService<INavigationService>() as NavigationService;
                if (nav is not null && nav.WouldHandleBack())
                {
                    _ = this.Dispatcher.DispatchAsync(async () => await nav.HandleBackAsync());
                    return true;
                }
            }
            catch (Exception ex)
            {
                ServiceRef.LogService.LogException(ex);
            }
            return base.OnBackButtonPressed();
        }
    }

    /// <summary>
    /// Transition types for page navigation in CustomShell.
    /// </summary>
    public enum TransitionType
    {
        None,
        Fade,
        SwipeLeft,
        SwipeRight
    }

    public enum PopupTransition
    {
        None,
        Fade,
        Scale,
        SlideUp
    }

    public enum ToastTransition
    {
        Fade,
        SlideFromTop,
        SlideFromBottom
    }

    public enum ToastPlacement
    {
        Top,
        Bottom
    }

    /// <summary>
    /// Optional interface for pages that provide their own bar content.
    /// </summary>
    public interface IBarContentProvider
    {
        View TopBarContent { get; }
        View NavBarContent { get; }
    }

    /// <summary>
    /// Helper class for attached properties To show/hide bars.
    /// </summary>
    public static class NavigationBars
    {
        public static readonly BindableProperty TopBarVisibleProperty =
            BindableProperty.CreateAttached(
                "TopBarVisible",
                typeof(bool),
                typeof(NavigationBars),
                false);

        public static readonly BindableProperty NavBarVisibleProperty =
            BindableProperty.CreateAttached(
                "NavBarVisible",
                typeof(bool),
                typeof(NavigationBars),
                false);

        public static bool GetTopBarVisible(BindableObject View) => (bool)View.GetValue(TopBarVisibleProperty);
        public static void SetTopBarVisible(BindableObject View, bool Value) => View.SetValue(TopBarVisibleProperty, Value);
        public static bool GetNavBarVisible(BindableObject View) => (bool)View.GetValue(NavBarVisibleProperty);
        public static void SetNavBarVisible(BindableObject View, bool Value) => View.SetValue(NavBarVisibleProperty, Value);
    }
}
