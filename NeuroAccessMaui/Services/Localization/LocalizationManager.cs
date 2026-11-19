using Microsoft.Extensions.Localization;
using NeuroAccessMaui.Exceptions;
using NeuroAccessMaui.Resources.Languages;
using System.ComponentModel;
using System.Globalization;
using Waher.Events;

namespace NeuroAccessMaui.Services.Localization
{
	public class LocalizationManager : INotifyPropertyChanged
	{
		private static LocalizationManager? current;
		public static LocalizationManager Current => current ??= new();

		/// <summary>
		/// The culture of the app's language, as it was last set, or null before it is set.
		/// </summary>
		private CultureInfo? language;

		/// <summary>
		/// If the app reads the phone's region again each time it comes to the foreground.
		/// </summary>
		private bool followsRegion;

#pragma warning disable CA2211 // Non-constant fields should not be visible
		public static Type DefaultStringResource = typeof(AppResources);
		public static EventHandler<CultureInfo>? CurrentCultureChanged;
		public static EventHandler<FlowDirection>? FlowDirectionChanged;
#pragma warning restore CA2211 // Non-constant fields should not be visible

		public static IStringLocalizer GetStringLocalizer(Type? StringResource = null)
		{
			Type[] Arguments = [StringResource ?? DefaultStringResource];
			Type GenericType = typeof(IStringLocalizer<>).MakeGenericType(Arguments);

			try
			{
				return (IStringLocalizer)ServiceHelper.GetService(GenericType);
			}
			catch (Exception ex)
			{
				throw new LocalizationException("There is no localization service", ex);
			}
		}

		public static IStringLocalizer GetStringLocalizer<TStringResource>()
		{
			try
			{
				return ServiceHelper.GetService<IStringLocalizer<TStringResource>>();
			}
			catch (Exception ex)
			{
				throw new LocalizationException("There is no localization service", ex);
			}
		}

		public static FlowDirection FlowDirection
		{
			get
			{
				return CultureInfo.CurrentCulture.TextInfo.IsRightToLeft
					? FlowDirection.RightToLeft
					: FlowDirection.LeftToRight;
			}
		}

		/// <summary>Gets or sets the selected application culture independently of an async caller's thread culture.</summary>
		/// <remarks>
		/// The culture that is applied keeps the language's name, texts, dates and sorting, and takes its number format from
		/// the phone's region, see <see cref="AppCultureBuilder"/>. Its name is the language's, so comparing names with the
		/// selected language works as before.
		/// </remarks>
		public CultureInfo CurrentCulture
		{
			get => AppResources.Culture ?? CultureInfo.CurrentCulture;

			set
			{
				if (this.CurrentCulture.Name == value.Name)
				{
					return;
				}

				this.language = value;
				this.FollowRegion();
				this.Apply(AppCultureBuilder.Build(value, AppCultureBuilder.RegionCulture(PhoneRegion.Read())));

				FlowDirectionChanged.Raise(this, FlowDirection);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FlowDirection)));
			}
		}

		/// <summary>
		/// Reads the phone's region again, and applies its number format when it has changed, such as when the user changed
		/// the region while the app was in the background. The language stays as it is.
		/// </summary>
		public void RefreshRegion()
		{
			if (this.language is null)
				return;

			CultureInfo Updated = AppCultureBuilder.Build(this.language, AppCultureBuilder.RegionCulture(PhoneRegion.Read()));

			if (!AppCultureBuilder.SameNumberFormat(this.CurrentCulture.NumberFormat, Updated.NumberFormat))
				this.Apply(Updated);
		}

		/// <summary>
		/// Makes the app's threads, texts and bindings use a culture, and tells those that listen.
		/// </summary>
		/// <remarks>
		/// The culture of a thread is kept per async flow: one set inside an async method is undone when the method returns.
		/// Changes of language and region come from such methods, so the culture is set for the calling code, for threads
		/// that have none of their own, and for the texts, and the main thread's culture is set again from a callback
		/// queued to it, which runs outside any async method and so keeps it. Code that must not depend on the thread reads
		/// <see cref="CurrentCulture"/> instead.
		/// </remarks>
		/// <param name="Culture">The culture to use.</param>
		private void Apply(CultureInfo Culture)
		{
			CultureInfo.DefaultThreadCurrentCulture = Culture;
			CultureInfo.DefaultThreadCurrentUICulture = Culture;
			AppResources.Culture = Culture;

			SetThreadCulture(Culture);
			QueueMainThreadCulture(Culture);

			CurrentCultureChanged.Raise(null, Culture);
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.CurrentCulture)));
		}

		/// <summary>
		/// Sets the culture of the calling thread, for formatting and for texts.
		/// </summary>
		/// <param name="Culture">The culture.</param>
		private static void SetThreadCulture(CultureInfo Culture)
		{
			CultureInfo.CurrentCulture = Culture;
			CultureInfo.CurrentUICulture = Culture;
		}

		/// <summary>
		/// Sets the main thread's culture from a callback queued to the main thread. The dispatcher always queues the
		/// callback, also when called on the main thread, so it runs on its own, outside the caller's async method.
		/// </summary>
		/// <param name="Culture">The culture.</param>
		private static void QueueMainThreadCulture(CultureInfo Culture)
		{
			IDispatcher? Dispatcher = Application.Current?.Dispatcher;
			Dispatcher?.Dispatch(() => SetThreadCulture(Culture));
		}

		/// <summary>
		/// Reads the phone's region again each time the app comes to the foreground, from the first time a language is set.
		/// </summary>
		private void FollowRegion()
		{
			if (this.followsRegion)
				return;

			this.followsRegion = true;
			App.AppActivated += this.App_AppActivated;
		}

		/// <summary>
		/// Reads the phone's region again when the app comes to the foreground. Called on the main thread.
		/// </summary>
		private void App_AppActivated(object? Sender, EventArgs Args)
		{
			try
			{
				this.RefreshRegion();
			}
			catch (Exception Ex)
			{
				Log.Exception(Ex);
			}
		}

		public event PropertyChangedEventHandler? PropertyChanged;
	}
}
