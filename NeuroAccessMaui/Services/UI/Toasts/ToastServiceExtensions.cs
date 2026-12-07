using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Toasts;

namespace NeuroAccessMaui.Services.UI.Toasts
{
	/// <summary>
	/// Shortcuts for showing simple toasts.
	/// </summary>
	public static class ToastServiceExtensions
	{
		private static readonly TimeSpan doneDuration = TimeSpan.FromSeconds(4);

		/// <summary>
		/// Shows a short note that something was done or copied, such as "Link copied", above the tab bar for four seconds,
		/// and has the screen reader read it out. It has no buttons. While an alert shows, the note shows at the top, so it
		/// does not cover the alert's buttons. Errors are logged, not thrown.
		/// </summary>
		/// <param name="ToastService">The toast service.</param>
		/// <param name="Message">What was done. Plain text.</param>
		/// <returns>A task that completes when the note shows.</returns>
		public static async Task ShowDoneAsync(this IToastService ToastService, string Message)
		{
			try
			{
				(DoneToastView Toast, bool OverAlert)? Shown = await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Application.Current is null || Application.Current.Windows.Count == 0 || ServiceRef.NavigationService.CurrentPage is null)
						return ((DoneToastView, bool)?)null;

					bool AlertOpen = UiPageResolver.GetPresentedPage() is CustomShell { HasOpenAlert: true };
					return (new DoneToastView(Message), AlertOpen);
				});

				if (Shown is null)
					return;

				(DoneToastView Toast, bool OverAlert) = Shown.Value;

				ToastTransition Transition = OverAlert ? ToastTransition.SlideFromTop : ToastTransition.SlideFromBottom;
				ToastOptions Options = new()
				{
					Placement = OverAlert ? ToastPlacement.Top : ToastPlacement.Bottom,
					ShowTransition = Transition,
					HideTransition = Transition,
					Duration = doneDuration
				};

				await ToastService.ShowAsync(Toast, Options);
				ScreenReader.Announce(Message);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows a short message as a toast, when the app has a page to show it on. Errors are logged, not thrown.
		/// </summary>
		/// <param name="ToastService">The toast service.</param>
		/// <param name="Message">The message to show. Plain text.</param>
		/// <param name="Tapped">What to do when the toast is tapped, if anything. The toast is hidden first.</param>
		public static async Task ShowTextAsync(this IToastService ToastService, string Message, Func<Task>? Tapped = null)
		{
			try
			{
				NotificationToastView? Toast = await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Application.Current is null || Application.Current.Windows.Count == 0 || ServiceRef.NavigationService.CurrentPage is null)
						return null;

					Func<Task>? OnTapped = null;
					if (Tapped is not null)
					{
						OnTapped = async () =>
						{
							await ToastService.HideAsync();
							await Tapped();
						};
					}

					return new NotificationToastView(Message, null, OnTapped);
				});

				if (Toast is null)
					return;

				await ToastService.ShowAsync(Toast);
				ScreenReader.Announce(Message);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
