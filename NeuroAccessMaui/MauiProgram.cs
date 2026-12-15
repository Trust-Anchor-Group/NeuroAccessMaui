using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Handlers.Items;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.LifecycleEvents;
using NeuroAccessMaui.OCR;
using NeuroAccessMaui.UI;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Push;
using Microsoft.Maui.Platform;
using SkiaSharp.Views.Maui.Controls.Hosting;
using SkiaSharp.Views.Maui.Controls;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Inputs;
using NeuroAccessMaui.Services.Xml;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.Services.Startup;
using SkiaSharp.Views.Maui.Handlers;



#if DEBUG
using DotNet.Meteor.HotReload.Plugin;
#endif
#if IOS
using UIKit;
#endif
#if WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinScrollBarVisibility = Microsoft.UI.Xaml.Controls.ScrollBarVisibility;
using WinThickness = Microsoft.UI.Xaml.Thickness;
using WinSolidColorBrush = Microsoft.UI.Xaml.Media.SolidColorBrush;
#endif

namespace NeuroAccessMaui
{
	public static class MauiProgram
	{
		private static MauiApp? instance;

		public static MauiApp CreateMauiApp()
		{
			// Build the Waher type inventory in parallel with MAUI startup instead of inside the App constructor.
			RuntimeTypeInventory.EnsureStarted();

			MauiAppBuilder Builder = MauiApp.CreateBuilder();

			Builder.UseMauiApp<App>();
			ConfigureControls(Builder);

			Builder.ConfigureMauiHandlers(handlers =>
			{
#if IOS || MACCATALYST
				handlers.AddHandler<Microsoft.Maui.Controls.CollectionView, Microsoft.Maui.Controls.Handlers.Items2.CollectionViewHandler2>();
				handlers.AddHandler<Microsoft.Maui.Controls.CarouselView, Microsoft.Maui.Controls.Handlers.Items2.CarouselViewHandler2>();
#endif
				handlers.AddHandler<AutoHeightSKCanvasView, SKCanvasViewHandler>();
				handlers.AddHandler(typeof(AspectRatioLayout), typeof(LayoutHandler));
				handlers.AddHandler<NeuroAccessMaui.Camera.CameraView, NeuroAccessMaui.Camera.CameraViewHandler>();
			});

			Builder.ConfigureLifecycleEvents(lifecycle =>
			{
#if ANDROID
				lifecycle.AddAndroid(android =>
					android.OnResume(activity =>
					{
						// App has resumed on Android
						App.RaiseAppActivated();
					}));
#elif IOS
				lifecycle.AddiOS(ios =>
					ios.SceneOnActivated(Scene =>
					{
						// App has resumed on iOS
						App.RaiseAppActivated();
					}));
#elif WINDOWS
				lifecycle.AddWindows(windows =>
					windows.OnActivated((window, args) =>
					{
						// App has resumed on Windows
						App.RaiseAppActivated();
					}));
#endif
			});

			Builder.UseSkiaSharp();
			Builder.RegisterFirebaseServices();
#if DEBUG
			Builder.EnableHotReload();
			Builder.Logging.AddDebug();
#endif

			// NuGets
#if DEBUG
			Builder.UseMauiCommunityToolkit();
#else
			Builder.UseMauiCommunityToolkit(Options =>
			{
				Options.SetShouldSuppressExceptionsInAnimations(true);
				Options.SetShouldSuppressExceptionsInBehaviors(true);
				Options.SetShouldSuppressExceptionsInConverters(true);
			});
#endif
			Builder.UseMauiCommunityToolkitMarkup();
			Builder.UseLocalizationManager<AppResources>();

			// Register platform specific implementation
#if ANDROID || IOS || WINDOWS
			Builder.Services.AddSingleton<IPlatformSpecific, PlatformSpecific>();
			Builder.Services.AddSingleton<IKeyboardInsetsService, KeyboardInsetsService>();
#endif

			Builder.RegisterTypes();
			Builder.RegisterOcrServices();
			Builder.RegisterPages();

			instance = Builder.Build();

			// Setup the service provider
			ServiceRef.Initialize(new HybridServiceProvider(instance.Services));

			return instance;
		}

		/// <summary>
		/// Current MAUI app instance.
		/// </summary>
		public static MauiApp? Current => instance;

		/// <summary>
		/// Configures the fonts and native control mappings shared by hosts of the production views.
		/// </summary>
		/// <param name="Builder">The application hosting the controls.</param>
		public static void ConfigureControls(MauiAppBuilder Builder)
		{
			Builder.ConfigureFonts(Fonts =>
			{
				Fonts.AddFont("SpaceGrotesk-Bold.ttf", "SpaceGroteskBold");
				Fonts.AddFont("SpaceGrotesk-SemiBold.ttf", "SpaceGroteskSemiBold");
				Fonts.AddFont("SpaceGrotesk-Medium.ttf", "SpaceGroteskMedium");
				Fonts.AddFont("SpaceGrotesk-Regular.ttf", "SpaceGroteskRegular");
				Fonts.AddFont("NHaasGroteskTXPro-75Bd.ttf", "HaasGroteskBold");
				Fonts.AddFont("NHaasGroteskTXPro-65Md.ttf", "HaasGroteskMedium");
				Fonts.AddFont("NHaasGroteskTXPro-55Rg.ttf", "HaasGroteskRegular");
			});

			InitMauiControlsHandlers();
		}

		private static void InitMauiControlsHandlers()
		{
			// Views marked as buttons get the button role for screen readers, again each time their semantics are set.
			ViewHandler.ViewMapper.AppendToMapping(nameof(IView.Semantics), (Handler, View) => ButtonRole.Apply(Handler, View));

			// Number fields read their text strictly themselves, so on Android MAUI's numeric filter must not change what is
			// typed or pasted. The field's own key listener is set again after each mapping that sets the keyboard.
			foreach (string Property in NumberInput.KeyboardMappings)
				EntryHandler.Mapper.AppendToMapping(Property, (Handler, View) => NumberInput.Apply(Handler, View));

			// Layouts (Grid, StackLayout, etc.)
			LayoutHandler.Mapper.AppendToMapping("GlobalIgnoreSafeArea", (handler, view) =>
			{
				// Sets once at handler creation. CustomShell applies safe-area insets itself, so MAUI must not add its own.
				if (view is Microsoft.Maui.Controls.Layout Layout)
					Layout.SafeAreaEdges = Microsoft.Maui.SafeAreaEdges.None;
			});

#if IOS
			ScrollViewHandler.Mapper.AppendToMapping("BouncesScrollViewHandler", (handler, view) =>
			{
				if (handler.PlatformView is UIScrollView scroll)
				{
					scroll.Bounces = false;
				}
			});

			CollectionViewHandler.Mapper.AppendToMapping("BouncesCollectionViewHandler", (handler, view) =>
			{
				if (handler.PlatformView is UIScrollView scroll)
				{
					scroll.Bounces = false;
				}
			});

			Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("BorderStyleEntryHandler", (handler, view) =>
			{
				handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
			});

			EditorHandler.Mapper.AppendToMapping("BorderlessEditorHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
			});

			PickerHandler.Mapper.AppendToMapping("BorderlessPickerHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
			});

			DatePickerHandler.Mapper.AppendToMapping("BorderlessDatePickerHandler", (handler, view) =>
			{
				handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
				handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
			});

			TimePickerHandler.Mapper.AppendToMapping("BorderlessTimePickerHandler", (handler, view) =>
			{
				handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
				handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
			});
#elif ANDROID
			ScrollViewHandler.Mapper.AppendToMapping("OverScrollModeScrollViewHandler", (handler, view) =>
			{
				handler.PlatformView.OverScrollMode = Android.Views.OverScrollMode.Never;
			});

			CollectionViewHandler.Mapper.AppendToMapping("OverScrollModeCollectionViewHandler", (handler, view) =>
			{
				handler.PlatformView.OverScrollMode = Android.Views.OverScrollMode.Never;
			});

			EntryHandler.Mapper.AppendToMapping("NoUnderlineEntryHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
			});
			EditorHandler.Mapper.AppendToMapping("NoUnderlineEditorHandler", (Handler, View) =>
			{
				Handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
			});
			PickerHandler.Mapper.AppendToMapping("NoUnderlinePickerHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
			});
			TimePickerHandler.Mapper.AppendToMapping("NoUnderlineTimePickerHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
			});
			DatePickerHandler.Mapper.AppendToMapping("NoUnderlineDatePickerHandler", (handler, view) =>
			{
				handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
			});
			ImageHandler.Mapper.PrependToMapping(nameof(Microsoft.Maui.IImage.Source), (handler, view) =>
			{
				handler.PlatformView?.Clear();
			});
#elif WINDOWS
			ScrollViewHandler.Mapper.AppendToMapping("HideScrollBarsScrollViewHandler", (handler, view) =>
			{
				if (handler.PlatformView is ScrollViewer ScrollViewer)
				{
					ScrollViewer.VerticalScrollBarVisibility = WinScrollBarVisibility.Hidden;
					ScrollViewer.HorizontalScrollBarVisibility = WinScrollBarVisibility.Hidden;
				}
			});

			CollectionViewHandler.Mapper.AppendToMapping("HideScrollBarsCollectionViewHandler", (handler, view) =>
			{
				if (handler.PlatformView is ListViewBase ListViewBase)
				{
					ScrollViewer? NestedScrollViewer = FindDescendantScrollViewer(ListViewBase);
					if (NestedScrollViewer is not null)
					{
						NestedScrollViewer.VerticalScrollBarVisibility = WinScrollBarVisibility.Hidden;
						NestedScrollViewer.HorizontalScrollBarVisibility = WinScrollBarVisibility.Hidden;
					}
				}
			});

			EntryHandler.Mapper.AppendToMapping("NoBorderEntryHandler", (handler, view) =>
			{
				if (handler.PlatformView is TextBox TextBox)
				{
					TextBox.BorderThickness = new WinThickness(0);
					TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					TextBox.Background = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					TextBox.GotFocus += (sender, args) =>
					{
						TextBox.BorderThickness = new WinThickness(0);
						TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
					TextBox.Loaded += (sender, args) =>
					{
						TextBox.BorderThickness = new WinThickness(0);
						TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
				}
			});

			EditorHandler.Mapper.AppendToMapping("NoBorderEditorHandler", (handler, view) =>
			{
				if (handler.PlatformView is TextBox TextBox)
				{
					TextBox.BorderThickness = new WinThickness(0);
					TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					TextBox.Background = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					TextBox.GotFocus += (sender, args) =>
					{
						TextBox.BorderThickness = new WinThickness(0);
						TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
					TextBox.Loaded += (sender, args) =>
					{
						TextBox.BorderThickness = new WinThickness(0);
						TextBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
				}
			});

			PickerHandler.Mapper.AppendToMapping("NoBorderPickerHandler", (handler, view) =>
			{
				if (handler.PlatformView is ComboBox ComboBox)
				{
					ComboBox.BorderThickness = new WinThickness(0);
					ComboBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					ComboBox.Background = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					ComboBox.GotFocus += (sender, args) =>
					{
						ComboBox.BorderThickness = new WinThickness(0);
						ComboBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
					ComboBox.Loaded += (sender, args) =>
					{
						ComboBox.BorderThickness = new WinThickness(0);
						ComboBox.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
				}
			});

			DatePickerHandler.Mapper.AppendToMapping("NoBorderDatePickerHandler", (handler, view) =>
			{
				if (handler.PlatformView is CalendarDatePicker CalendarDatePicker)
				{
					CalendarDatePicker.BorderThickness = new WinThickness(0);
					CalendarDatePicker.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					CalendarDatePicker.Background = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					CalendarDatePicker.GotFocus += (sender, args) =>
					{
						CalendarDatePicker.BorderThickness = new WinThickness(0);
						CalendarDatePicker.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
					CalendarDatePicker.Loaded += (sender, args) =>
					{
						CalendarDatePicker.BorderThickness = new WinThickness(0);
						CalendarDatePicker.BorderBrush = new WinSolidColorBrush(Microsoft.UI.Colors.Transparent);
					};
				}
			});
			// Windows TimePicker styling skipped (native control lacks BorderThickness). Add custom template if needed.
#endif
		}

#if WINDOWS
		private static ScrollViewer? FindDescendantScrollViewer(DependencyObject Root)
		{
			int Count = VisualTreeHelper.GetChildrenCount(Root);
			for (int i = 0; i < Count; i++)
			{
				DependencyObject Child = VisualTreeHelper.GetChild(Root, i);
				if (Child is ScrollViewer Found)
				{
					return Found;
				}

				ScrollViewer? Nested = FindDescendantScrollViewer(Child);
				if (Nested is not null)
				{
					return Nested;
				}
			}

			return null;
		}
#endif
	}
}
