using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// View model for the page shown when the app could not start. It shows the failure's details, copies them for support,
	/// and starts the app's session again.
	/// </summary>
	/// <remarks>
	/// The page replaces the app's shell, so this view model cannot use navigation, popups or toasts, and app services may not
	/// have started. It only uses localized texts, the clipboard, the screen reader and <see cref="App.ResumeAsync(bool)"/>.
	/// </remarks>
	public partial class BootstrapErrorViewModel : BaseViewModel
	{
		/// <summary>
		/// Creates the view model.
		/// </summary>
		/// <param name="TraceTitle">The error message.</param>
		/// <param name="TraceText">The stack trace.</param>
		public BootstrapErrorViewModel(string TraceTitle, string TraceText)
		{
			this.Details = ComposeDetails(TraceTitle, TraceText);
		}

		/// <summary>
		/// The error message and the stack trace, as shown under Details and copied for support.
		/// </summary>
		[ObservableProperty]
		private string details = string.Empty;

		/// <summary>
		/// If the last try to start again failed too.
		/// </summary>
		[ObservableProperty]
		private bool hasRetryFailed;

		/// <summary>
		/// If the details have been copied to the clipboard.
		/// </summary>
		[ObservableProperty]
		private bool isCopied;

		/// <summary>
		/// Copies the details, for the user to send to support.
		/// </summary>
		[RelayCommand]
		private async Task CopyToClipboardAsync()
		{
			try
			{
				await Clipboard.SetTextAsync(this.Details);
				this.IsCopied = true;
				Announce(nameof(AppResources.SuccessfullyCopiedToClipboard));
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		/// <summary>
		/// Starts the app's session again, as when the app comes back to the foreground. If it starts, the app replaces the
		/// page. If it fails again, for example because the failure was in work that runs once per process, the page says so and
		/// shows the new failure's details.
		/// </summary>
		[RelayCommand]
		private async Task RetryAsync()
		{
			this.HasRetryFailed = false;
			this.IsCopied = false;

			App? Current = App.Current;
			if (Current is null)
				return;

			try
			{
				await Current.ResumeAsync(isBackground: false);
			}
			catch (OperationCanceledException)
			{
				// The app went to the background meanwhile. It starts again when it comes back.
			}
			catch (Exception Ex)
			{
				this.Details = ComposeDetails(Ex.Message, Ex.StackTrace ?? string.Empty);
				this.HasRetryFailed = true;
				Announce(nameof(AppResources.StartupErrorStillFailing));
			}
		}

		/// <summary>
		/// Puts the error message and the stack trace together.
		/// </summary>
		/// <param name="TraceTitle">The error message.</param>
		/// <param name="TraceText">The stack trace, or an empty string when there is none.</param>
		/// <returns>The details, as shown under Details and copied for support.</returns>
		private static string ComposeDetails(string TraceTitle, string TraceText)
		{
			return string.IsNullOrEmpty(TraceText) ? TraceTitle : TraceTitle + "\n\n" + TraceText;
		}

		/// <summary>
		/// Reads a status out to screen reader users. The banners' texts do not change when they appear, so they are not read
		/// out on their own. The text is looked up inside the guard, since startup failed and lookups may fail too.
		/// </summary>
		/// <param name="ResourceKey">The key of the localized text to read.</param>
		private static void Announce(string ResourceKey)
		{
			try
			{
				SemanticScreenReader.Default.Announce(ServiceRef.Localizer[ResourceKey]);
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		/// <summary>
		/// Logs an error, if the log can be reached. Startup failed, so it may not be.
		/// </summary>
		/// <param name="Ex">The error.</param>
		private static void LogException(Exception Ex)
		{
			try
			{
				ServiceRef.LogService.LogException(Ex);
			}
			catch (Exception LogError)
			{
				Debug.WriteLine(Ex);
				Debug.WriteLine(LogError);
			}
		}
	}
}
