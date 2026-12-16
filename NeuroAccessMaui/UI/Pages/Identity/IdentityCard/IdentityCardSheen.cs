using System.Diagnostics;
using NeuroAccessMaui.Animations;
using NeuroAccessMaui.UI.Controls.Kit;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// A soft band of light that sweeps slowly across the ID card, left to right, again and again, so a person who checks the
	/// ID can see it is shown live on the phone. It is clipped to the card's rounded corners.
	/// </summary>
	/// <remarks>
	/// <para>
	/// It is decoration: hidden from screen readers, and taps go through it. It runs only while <see cref="IsRunning"/> is
	/// set and it is on screen, and never while the phone asks for reduced motion or has animations turned off, as
	/// <see cref="MotionPreferences"/> tells. Then nothing is drawn, and no timer runs.
	/// </para>
	/// <para>
	/// The band is <see cref="bandWidth"/> wide, at most <see cref="peakOpacity"/> strong in its middle and clear at its edges,
	/// leans <see cref="tiltDegrees"/> degrees, and crosses the card in <see cref="cycleMs"/> milliseconds, at an even speed.
	/// Its light is the theme's fixed light colour, <c>ContentWhitefixed</c>.
	/// </para>
	/// </remarks>
	public class IdentityCardSheen : SKCanvasView
	{
		/// <summary>
		/// How often the band moves, in milliseconds.
		/// </summary>
		private const double frameIntervalMs = 16;

		/// <summary>
		/// How long the band takes to cross the card, in milliseconds.
		/// </summary>
		private const double cycleMs = 3200;

		/// <summary>
		/// How wide the band is, in device-independent units.
		/// </summary>
		private const float bandWidth = 120;

		/// <summary>
		/// How strong the light is in the middle of the band, from 0 to 1.
		/// </summary>
		private const float peakOpacity = 0.22f;

		/// <summary>
		/// How far the band leans from upright, in degrees, its top to the right.
		/// </summary>
		private const float tiltDegrees = 10;

		/// <summary>
		/// The theme's fixed light colour, which the band is made of.
		/// </summary>
		private const string lightColorKey = "ContentWhitefixed";

		/// <summary>
		/// The radius token of the card's corners, which the band is clipped to.
		/// </summary>
		private const string cornerRadiusKey = "CardCornerRadius";

		/// <summary>
		/// Identifies the <see cref="IsRunning"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsRunningProperty = BindableProperty.Create(
			nameof(IsRunning),
			typeof(bool),
			typeof(IdentityCardSheen),
			false,
			propertyChanged: OnIsRunningChanged);

		private readonly Stopwatch clock = Stopwatch.StartNew();
		private IDispatcherTimer? frameTimer;
		private IMotionSettings? motionSettings;
		private bool isLoaded;

		/// <summary>
		/// Creates the sheen.
		/// </summary>
		public IdentityCardSheen()
		{
			this.IgnorePixelScaling = false;
			this.EnableTouchEvents = false;
			this.InputTransparent = true;
			this.SetValue(AutomationProperties.IsInAccessibleTreeProperty, false);
			this.PaintSurface += this.OnPaintSurface;
			this.Loaded += this.OnLoaded;
			this.Unloaded += this.OnUnloaded;
		}

		/// <summary>
		/// If the band sweeps across the card. When false, nothing is drawn.
		/// </summary>
		public bool IsRunning
		{
			get => (bool)this.GetValue(IsRunningProperty);
			set => this.SetValue(IsRunningProperty, value);
		}

		private static void OnIsRunningChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			IdentityCardSheen Sheen = (IdentityCardSheen)Bindable;

			// Each run starts with the band outside the card's left edge.
			if ((bool)NewValue)
				Sheen.clock.Restart();

			Sheen.InvalidateSurface();
			Sheen.UpdateTimer();
		}

		private void OnLoaded(object? Sender, EventArgs Args)
		{
			this.isLoaded = true;
			this.UnsubscribeFromMotionSettings();
			this.motionSettings = MotionPreferences.Settings;
			if (this.motionSettings is not null)
				this.motionSettings.MotionSettingsChanged += this.OnMotionSettingsChanged;

			this.UpdateTimer();
		}

		private void OnUnloaded(object? Sender, EventArgs Args)
		{
			this.isLoaded = false;
			this.UnsubscribeFromMotionSettings();
			this.frameTimer?.Stop();
		}

		/// <summary>
		/// Stops following changes to the phone's motion setting.
		/// </summary>
		private void UnsubscribeFromMotionSettings()
		{
			if (this.motionSettings is not null)
				this.motionSettings.MotionSettingsChanged -= this.OnMotionSettingsChanged;

			this.motionSettings = null;
		}

		private void OnMotionSettingsChanged(object? Sender, EventArgs Args)
		{
			this.Dispatcher?.Dispatch(() =>
			{
				this.InvalidateSurface();
				this.UpdateTimer();
			});
		}

		/// <summary>
		/// Gets if the band shows now: it runs, it is on screen, and the phone does not ask for reduced motion.
		/// </summary>
		/// <returns>If the band shows.</returns>
		private bool ShowsBand()
		{
			return this.isLoaded && this.IsRunning && !MotionPreferences.ReduceMotion;
		}

		/// <summary>
		/// Runs the timer that moves the band while the band shows, and stops it otherwise.
		/// </summary>
		private void UpdateTimer()
		{
			if (!this.ShowsBand())
			{
				this.frameTimer?.Stop();
				return;
			}

			if (this.frameTimer is null)
			{
				IDispatcher? FrameDispatcher = this.Dispatcher;
				if (FrameDispatcher is null)
					return;

				this.frameTimer = FrameDispatcher.CreateTimer();
				this.frameTimer.Interval = TimeSpan.FromMilliseconds(frameIntervalMs);
				this.frameTimer.IsRepeating = true;
				this.frameTimer.Tick += this.OnFrameTimerTick;
			}

			if (!this.frameTimer.IsRunning)
				this.frameTimer.Start();
		}

		private void OnFrameTimerTick(object? Sender, EventArgs Args)
		{
			this.InvalidateSurface();
		}

		private void OnPaintSurface(object? Sender, SKPaintSurfaceEventArgs Args)
		{
			SKCanvas Canvas = Args.Surface.Canvas;
			Canvas.Clear(SKColors.Transparent);

			double ViewWidth = this.Width;
			double ViewHeight = this.Height;
			if (!this.ShowsBand() || ViewWidth <= 0 || ViewHeight <= 0 || Args.Info.Width <= 0 || Args.Info.Height <= 0)
				return;

			Color? Light = AppStyles.TryGetResource<Color>(lightColorKey);
			if (Light is null)
				return;

			float Width = (float)ViewWidth;
			float Height = (float)ViewHeight;
			float Radius = (float)Math.Clamp(KitShapes.Radius(cornerRadiusKey), 0, Math.Min(ViewWidth, ViewHeight) / 2);
			SKColor BandColor = Light.ToSKColor();

			int SaveCount = Canvas.Save();
			Canvas.Scale((float)(Args.Info.Width / ViewWidth));

			using (SKRoundRect Clip = new(new SKRect(0, 0, Width, Height), Radius, Radius))
				Canvas.ClipRoundRect(Clip, SKClipOperation.Intersect, true);

			// The band starts just outside the left edge and ends just past the right edge, also where it leans furthest.
			float Lean = Height * (float)Math.Tan(tiltDegrees * Math.PI / 180) / 2;
			float Start = -bandWidth - Lean;
			float End = Width + Lean;
			float Phase = (float)(this.clock.Elapsed.TotalMilliseconds % cycleMs / cycleMs);
			float Left = Start + (End - Start) * Phase;

			Canvas.RotateDegrees(tiltDegrees, Left + bandWidth / 2, Height / 2);

			SKColor[] BandColors =
			[
				BandColor.WithAlpha(0),
				BandColor.WithAlpha((byte)Math.Round(byte.MaxValue * peakOpacity)),
				BandColor.WithAlpha(0)
			];
			float[] Positions = [0, 0.5f, 1];

			using SKShader Shader = SKShader.CreateLinearGradient(new SKPoint(Left, 0), new SKPoint(Left + bandWidth, 0), BandColors,
				Positions, SKShaderTileMode.Clamp);
			using SKPaint Paint = new()
			{
				IsAntialias = true,
				Style = SKPaintStyle.Fill,
				Shader = Shader
			};

			Canvas.DrawRect(new SKRect(Left, -Height, Left + bandWidth, 2 * Height), Paint);
			Canvas.RestoreToCount(SaveCount);
		}
	}
}
