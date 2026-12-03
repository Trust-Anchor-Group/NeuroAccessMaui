using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Animations;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The Neuro-Access logo in its four colours, with a wave of colour that runs round it clockwise while something
	/// loads, such as the app starting. With reduced motion the still logo is shown.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The ten shapes come from <see cref="LogoShapes"/> and are drawn as vector paths, one over the other, each the size of
	/// the whole logo, so that each one scales around the centre of the logo. Their colours are the mark's fixed colours,
	/// which no theme or operator palette changes. <see cref="LogoWave"/> times the wave. Each control makes its own
	/// geometries, since a MAUI <see cref="Microsoft.Maui.Controls.Shapes.Path"/> keeps a strong handler on the geometry it
	/// draws, and one geometry shared by many controls would keep all of them, and their pages, alive.
	/// </para>
	/// <para>
	/// The wave runs only while the control is loaded, visible and in the foreground, and while the system plays
	/// animations and motion is not reduced. It stops when the control is hidden, when the app goes to the background, and
	/// when the control is unloaded, as it is when its page goes away. When unloaded it also lets go of the animation, the
	/// motion settings and the window, so nothing outside the control keeps it alive. A page hides the control itself, with
	/// <see cref="VisualElement.IsVisible"/>, to stop the wave. Whenever the wave is not running, the still logo is shown in
	/// full colour. Where nothing loads, such as on the welcome page, <see cref="IsStill"/> keeps the logo still.
	/// </para>
	/// </remarks>
	public class LogoLoader : ContentView
	{
		/// <summary>
		/// The size the logo has when the page does not set one.
		/// </summary>
		public const double DefaultSize = 120;

		private const string waveAnimationName = "LogoLoaderWave";
		private const uint frameMilliseconds = 16;

		/// <summary>
		/// Identifies the <see cref="Size"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SizeProperty = BindableProperty.Create(
			nameof(Size),
			typeof(double),
			typeof(LogoLoader),
			DefaultSize,
			validateValue: (Bindable, Value) => Value is double Side && double.IsFinite(Side) && Side > 0,
			propertyChanged: (Bindable, OldValue, NewValue) => ((LogoLoader)Bindable).ApplySize());

		/// <summary>
		/// Identifies the <see cref="Description"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
			nameof(Description),
			typeof(string),
			typeof(LogoLoader),
			null,
			propertyChanged: (Bindable, OldValue, NewValue) => ((LogoLoader)Bindable).ApplyDescription());

		/// <summary>
		/// Identifies the <see cref="IsStill"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsStillProperty = BindableProperty.Create(
			nameof(IsStill),
			typeof(bool),
			typeof(LogoLoader),
			false,
			propertyChanged: (Bindable, OldValue, NewValue) => ((LogoLoader)Bindable).UpdateWave());

		private readonly Microsoft.Maui.Controls.Shapes.Path[] shapes;
		private readonly PathGeometryConverter converter = new();
		private readonly Stopwatch clock = new();
		private IMotionSettings? motionSettings;
		private Window? window;
		private bool isLoaded;
		private bool isInBackground;
		private bool isWaving;

		/// <summary>
		/// Creates the logo, still and in full colour until it is loaded.
		/// </summary>
		public LogoLoader()
		{
			this.InputTransparent = true;
			AutomationProperties.SetIsInAccessibleTree(this, false);

			Grid Layers = new()
			{
				InputTransparent = true
			};

			this.shapes = new Microsoft.Maui.Controls.Shapes.Path[LogoWave.Count];

			for (int Position = 0; Position < LogoWave.Count; Position++)
			{
				Microsoft.Maui.Controls.Shapes.Path Piece = new()
				{
					Aspect = Stretch.None,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
					InputTransparent = true
				};

				Piece.SetDynamicResource(Shape.FillProperty, LogoShapes.ColorKey(LogoWave.ShapeAt(Position)));
				AutomationProperties.SetIsInAccessibleTree(Piece, false);

				this.shapes[Position] = Piece;
				Layers.Add(Piece);
			}

			this.Content = Layers;
			this.ApplySize();

			this.Loaded += this.LogoLoader_Loaded;
			this.Unloaded += this.LogoLoader_Unloaded;
			this.PropertyChanged += this.LogoLoader_PropertyChanged;
		}

		/// <summary>
		/// The width and height of the logo. 120 by default.
		/// </summary>
		public double Size
		{
			get => (double)this.GetValue(SizeProperty);
			set => this.SetValue(SizeProperty, value);
		}

		/// <summary>
		/// What a screen reader says for the logo, such as what is loading. Without it the logo is left out for screen
		/// readers, as decoration.
		/// </summary>
		public string? Description
		{
			get => (string?)this.GetValue(DescriptionProperty);
			set => this.SetValue(DescriptionProperty, value);
		}

		/// <summary>
		/// If the logo is shown still, in full colour, without the wave, such as on the welcome page where nothing loads.
		/// </summary>
		public bool IsStill
		{
			get => (bool)this.GetValue(IsStillProperty);
			set => this.SetValue(IsStillProperty, value);
		}

		/// <summary>
		/// If the wave may run now: the logo isn't still, the control is loaded, shown and in the foreground, and motion is
		/// not reduced.
		/// </summary>
		private bool CanWave =>
			!this.IsStill &&
			this.isLoaded &&
			this.IsVisible &&
			!this.isInBackground &&
			this.Handler is not null &&
			!MotionPreferences.ReduceMotion &&
			this.SystemAnimationsEnabled;

		/// <summary>
		/// If the system plays animations. When it does not, as under Battery Saver on some Android versions, MAUI finishes
		/// every animation at once and never repeats it, so the wave cannot run, and the still logo is shown as with reduced
		/// motion.
		/// </summary>
		private bool SystemAnimationsEnabled
		{
			get
			{
				Microsoft.Maui.Animations.IAnimationManager? Manager =
					this.Handler?.MauiContext?.Services.GetService<Microsoft.Maui.Animations.IAnimationManager>();

				return Manager?.Ticker.SystemEnabled ?? true;
			}
		}

		/// <summary>
		/// Sizes the control and its shapes, and draws the shapes at that size with new geometries.
		/// </summary>
		private void ApplySize()
		{
			double Side = this.Size;

			this.WidthRequest = Side;
			this.HeightRequest = Side;

			for (int Position = 0; Position < this.shapes.Length; Position++)
			{
				Microsoft.Maui.Controls.Shapes.Path Piece = this.shapes[Position];
				Piece.WidthRequest = Side;
				Piece.HeightRequest = Side;
				Piece.Data = this.CreateGeometry(LogoShapes.Data(LogoWave.ShapeAt(Position), Side));
			}
		}

		/// <summary>
		/// Makes a new geometry for one shape. Geometries are never shared, between shapes or between controls.
		/// </summary>
		/// <param name="PathData">The shape, in SVG path syntax, already at the control's size.</param>
		/// <returns>The geometry.</returns>
		private Geometry CreateGeometry(string PathData)
		{
			return (Geometry)this.converter.ConvertFromInvariantString(PathData)!;
		}

		/// <summary>
		/// Gives the logo the spoken description the page set, or leaves it out for screen readers when there is none.
		/// </summary>
		private void ApplyDescription()
		{
			string? Text = this.Description;

			if (string.IsNullOrEmpty(Text))
			{
				this.ClearValue(SemanticProperties.DescriptionProperty);
				AutomationProperties.SetIsInAccessibleTree(this, false);
			}
			else
			{
				SemanticProperties.SetDescription(this, Text);
				AutomationProperties.SetIsInAccessibleTree(this, true);
			}
		}

		/// <summary>
		/// Starts following the motion settings and the app's window, and starts the wave if it may run.
		/// </summary>
		/// <param name="Sender">The control.</param>
		/// <param name="Args">Not used.</param>
		private void LogoLoader_Loaded(object? Sender, EventArgs Args)
		{
			this.isLoaded = true;
			this.Watch();
			this.UpdateWave();
		}

		/// <summary>
		/// Stops the wave and lets go of everything outside the control that it followed.
		/// </summary>
		/// <param name="Sender">The control.</param>
		/// <param name="Args">Not used.</param>
		private void LogoLoader_Unloaded(object? Sender, EventArgs Args)
		{
			this.isLoaded = false;
			this.Unwatch();
			this.StopWave();
		}

		/// <summary>
		/// Stops the wave when the control is hidden, and starts it again when it is shown.
		/// </summary>
		/// <param name="Sender">The control.</param>
		/// <param name="Args">The name of the property that changed.</param>
		private void LogoLoader_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == IsVisibleProperty.PropertyName)
				this.UpdateWave();
		}

		/// <summary>
		/// Settles or resumes the wave when reduced motion is turned on or off, which usually happens while the app is in the
		/// background.
		/// </summary>
		/// <param name="Sender">The motion settings.</param>
		/// <param name="Args">Not used.</param>
		private void MotionSettings_Changed(object? Sender, EventArgs Args)
		{
			this.Dispatcher.Dispatch(this.UpdateWave);
		}

		/// <summary>
		/// Stops the wave while the app is in the background.
		/// </summary>
		/// <param name="Sender">The window.</param>
		/// <param name="Args">Not used.</param>
		private void Window_Stopped(object? Sender, EventArgs Args)
		{
			this.isInBackground = true;
			this.UpdateWave();
		}

		/// <summary>
		/// Starts the wave again when the app returns to the foreground, or when its window becomes active for the first time.
		/// </summary>
		/// <param name="Sender">The window.</param>
		/// <param name="Args">Not used.</param>
		private void Window_Foreground(object? Sender, EventArgs Args)
		{
			this.isInBackground = false;
			this.UpdateWave();
		}

		/// <summary>
		/// Starts following the motion settings and the window the control is shown in, and takes the window's current state:
		/// a control loaded while the window is not active waits for it to become active.
		/// </summary>
		private void Watch()
		{
			this.Unwatch();

			this.motionSettings = MotionPreferences.Settings;
			if (this.motionSettings is not null)
				this.motionSettings.MotionSettingsChanged += this.MotionSettings_Changed;

			this.window = this.Window ?? Application.Current?.Windows.FirstOrDefault();
			this.isInBackground = this.window is not null && !this.window.IsActivated;

			if (this.window is not null)
			{
				this.window.Stopped += this.Window_Stopped;
				this.window.Resumed += this.Window_Foreground;
				this.window.Activated += this.Window_Foreground;
			}
		}

		/// <summary>
		/// Stops following the motion settings and the window, so neither keeps the control alive.
		/// </summary>
		private void Unwatch()
		{
			if (this.motionSettings is not null)
				this.motionSettings.MotionSettingsChanged -= this.MotionSettings_Changed;

			if (this.window is not null)
			{
				this.window.Stopped -= this.Window_Stopped;
				this.window.Resumed -= this.Window_Foreground;
				this.window.Activated -= this.Window_Foreground;
			}

			this.motionSettings = null;
			this.window = null;
		}

		/// <summary>
		/// Starts the wave when it may run and is not running, and stops it when it may not.
		/// </summary>
		private void UpdateWave()
		{
			if (!this.CanWave)
			{
				this.StopWave();
				return;
			}

			if (this.isWaving)
				return;

			this.isWaving = true;
			this.clock.Restart();
			this.ShowAt(0, false);

			try
			{
				// The animation only paces the frames. Each frame reads the clock, so the wave runs on across the animation's
				// repeats, and the repeat check, once a cycle, also ends a wave whose control lost its handler.
				this.Animate(
					waveAnimationName,
					Value => this.ShowAt(this.clock.Elapsed.TotalMilliseconds, false),
					0,
					1,
					frameMilliseconds,
					(uint)LogoWave.CycleMilliseconds,
					Easing.Linear,
					finished: this.WaveFinished,
					repeat: this.ContinueWave);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.StopWave();
			}
		}

		/// <summary>
		/// Tells the animation, at the end of each cycle, if the wave goes on. When it does not, the still logo is shown.
		/// </summary>
		/// <returns>If the animation repeats.</returns>
		private bool ContinueWave()
		{
			if (this.isWaving && this.CanWave)
				return true;

			this.isWaving = false;
			this.clock.Reset();
			this.ShowAt(0, true);
			return false;
		}

		/// <summary>
		/// Shows the still logo when the wave's animation ends without being asked to repeat: when it is aborted, or when the
		/// system plays no animations, in which case MAUI finishes it at once and never asks <see cref="ContinueWave"/>.
		/// </summary>
		/// <param name="Value">Not used.</param>
		/// <param name="Cancelled">If the animation was aborted or finished at once, rather than ended by
		/// <see cref="ContinueWave"/>.</param>
		private void WaveFinished(double Value, bool Cancelled)
		{
			if (!Cancelled)
				return;

			this.isWaving = false;
			this.clock.Reset();
			this.ShowAt(0, true);
		}

		/// <summary>
		/// Stops the wave, lets go of its animation and shows the still logo.
		/// </summary>
		private void StopWave()
		{
			if (this.isWaving)
			{
				this.isWaving = false;
				this.AbortAnimation(waveAnimationName);
			}

			this.clock.Reset();
			this.ShowAt(0, true);
		}

		/// <summary>
		/// Gives each shape its opacity and scale at a time in the wave.
		/// </summary>
		/// <param name="ElapsedMilliseconds">The time since the wave started.</param>
		/// <param name="Still">If the still logo is shown instead, in full colour.</param>
		private void ShowAt(double ElapsedMilliseconds, bool Still)
		{
			for (int Position = 0; Position < this.shapes.Length; Position++)
			{
				Microsoft.Maui.Controls.Shapes.Path Piece = this.shapes[Position];
				(double Opacity, double Scale) State = LogoWave.StateAt(Position, ElapsedMilliseconds, Still);

				Piece.Opacity = State.Opacity;
				Piece.Scale = State.Scale;
			}
		}
	}
}
