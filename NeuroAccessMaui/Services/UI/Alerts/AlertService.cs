using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Popups.Alerts;
using Waher.Events;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <inheritdoc/>
	[Singleton]
	public sealed class AlertService : IAlertService
	{
		private static readonly TimeSpan pageWaitLimit = TimeSpan.FromSeconds(10);
		private static readonly TimeSpan pageWaitStep = TimeSpan.FromMilliseconds(200);

		private readonly AlertQueue queue = new();

		/// <summary>
		/// If the last wait for a page ran out. The alerts after it don't wait again until the app has a page, so alerts asked
		/// for without a window never hold each other up.
		/// </summary>
		private bool pageWaitRanOut;

		/// <summary>
		/// Creates the service.
		/// </summary>
		public AlertService()
		{
		}

		/// <inheritdoc/>
		public Task<AlertAnswer> ShowAsync(AlertRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Request);
			return this.queue.RunAsync(() => this.PresentAsync(Request));
		}

		/// <inheritdoc/>
		public async Task<bool> AskAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			AlertMark Mark = AlertMark.Default)
		{
			AlertRequest Request = new(AlertKind.Question, Title, Message)
			{
				AcceptText = AcceptText,
				CancelText = CancelText,
				Mark = Mark
			};

			AlertAnswer Answer = await this.ShowAsync(Request);
			return Answer.Accepted;
		}

		/// <inheritdoc/>
		public async Task<bool> ConfirmAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			AlertMark Mark = AlertMark.Default)
		{
			AlertRequest Request = new(AlertKind.Confirm, Title, Message)
			{
				AcceptText = AcceptText,
				CancelText = CancelText,
				Mark = Mark
			};

			AlertAnswer Answer = await this.ShowAsync(Request);
			return Answer.Accepted;
		}

		/// <inheritdoc/>
		public async Task ShowNoticeAsync(string Title, string Message, string? CloseText = null)
		{
			AlertRequest Request = new(AlertKind.Notice, Title, Message)
			{
				CancelText = CloseText
			};

			await this.ShowAsync(Request);
		}

		/// <inheritdoc/>
		public async Task<bool> ShowErrorAsync(string Title, string Message, string? TryAgainText = null,
			string? SupportDetails = null)
		{
			AlertRequest Request = new(AlertKind.Error, Title, Message)
			{
				AcceptText = TryAgainText,
				SupportDetails = SupportDetails
			};

			AlertAnswer Answer = await this.ShowAsync(Request);
			return Answer.Accepted;
		}

		/// <inheritdoc/>
		public async Task ShowExceptionAsync(Exception Exception, string? Title = null)
		{
			ArgumentNullException.ThrowIfNull(Exception);

			Exception = Log.UnnestException(Exception);

			AlertRequest Request = new(AlertKind.Error, Title ?? ServiceRef.Localizer[nameof(AppResources.SomethingWentWrong)],
				ExceptionMessages.ForUser(Exception))
			{
				SupportDetails = AlertRules.SupportText(Exception)
			};

			await this.ShowAsync(Request);
		}

		/// <inheritdoc/>
		public async Task<string?> PromptAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			string? Placeholder = null, string? InitialText = null)
		{
			AlertRequest Request = new(AlertKind.Prompt, Title, Message)
			{
				AcceptText = AcceptText,
				CancelText = CancelText,
				Placeholder = Placeholder,
				InitialText = InitialText
			};

			AlertAnswer Answer = await this.ShowAsync(Request);
			return Answer.Accepted ? Answer.Text ?? string.Empty : null;
		}

		/// <summary>
		/// Shows an alert where it can be shown, once the app has a page, and waits for the answer.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>How the user answered. An alert that can't be shown counts as closed without its main action.</returns>
		private async Task<AlertAnswer> PresentAsync(AlertRequest Request)
		{
			try
			{
				Page? Page = await this.WaitForPageAsync();
				return await MainThread.InvokeOnMainThreadAsync(() => PresentOnAsync(Page, Request));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return AlertAnswer.Cancelled;
			}
		}

		/// <summary>
		/// Shows an alert on the page the app shows. Runs on the main thread.
		/// </summary>
		/// <param name="Page">The page the app shows, or null if it has none.</param>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>How the user answered.</returns>
		private static Task<AlertAnswer> PresentOnAsync(Page? Page, AlertRequest Request)
		{
			return AlertRules.PresenterFor(Page is not null, Page is CustomShell) switch
			{
				AlertPresenter.Sheet when Page is CustomShell Shell => AlertSheet.ShowAsync(Shell, Request),
				AlertPresenter.Phone when Page is not null => ShowOnPhoneAsync(Page, Request),
				_ => Task.FromResult(AlertAnswer.Cancelled)
			};
		}

		/// <summary>
		/// Waits until the app's window has a page, for an alert asked for while the app starts. Gives up after a while, and
		/// once a wait has run out, the alerts after it don't wait until the app has a page again, so alerts asked for without
		/// a window, such as while the app runs in the background, never hold up the ones after them for long. Runs in the
		/// alert's turn, so one wait at a time.
		/// </summary>
		/// <returns>The page the app shows, or null if it still has none.</returns>
		private async Task<Page?> WaitForPageAsync()
		{
			DateTime GiveUpAt = DateTime.UtcNow + pageWaitLimit;

			while (true)
			{
				Page? Page = await MainThread.InvokeOnMainThreadAsync(() => UiPageResolver.GetPresentedPage());

				if (Page is not null)
				{
					this.pageWaitRanOut = false;
					return Page;
				}

				if (this.pageWaitRanOut || DateTime.UtcNow >= GiveUpAt)
				{
					this.pageWaitRanOut = true;
					return null;
				}

				await Task.Delay(pageWaitStep);
			}
		}

		/// <summary>
		/// Shows an alert in the phone's own alert, on a page outside the app's shell, such as the page shown when the app
		/// could not start. Runs on the main thread.
		/// </summary>
		/// <param name="Page">The page.</param>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>How the user answered.</returns>
		private static async Task<AlertAnswer> ShowOnPhoneAsync(Page Page, AlertRequest Request)
		{
			string PlainText = AlertRules.PlainButtonText(Request, ServiceRef.Localizer[nameof(AppResources.Close)],
				ServiceRef.Localizer[nameof(AppResources.Cancel)]);
			string Message = AlertRules.PhoneMessage(Request);

			if (Request.Kind == AlertKind.Prompt)
			{
				string? Text = await Page.DisplayPromptAsync(Request.Title, Message, Request.AcceptText ?? PlainText,
					PlainText, Request.Placeholder, initialValue: Request.InitialText ?? string.Empty);

				return Text is null ? AlertAnswer.Cancelled : new AlertAnswer(true, Text);
			}

			if (AlertRules.HasMainAction(Request))
			{
				bool Accepted = await Page.DisplayAlertAsync(Request.Title, Message, Request.AcceptText, PlainText);
				return new AlertAnswer(Accepted, null);
			}

			await Page.DisplayAlertAsync(Request.Title, Message, PlainText);
			return AlertAnswer.Cancelled;
		}
	}
}
