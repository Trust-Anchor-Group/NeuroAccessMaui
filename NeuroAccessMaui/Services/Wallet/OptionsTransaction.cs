using Waher.Persistence;

namespace NeuroAccessMaui.Services.Wallet
{
	/// <summary>
	/// Maintains the status of an ongoing retrieval of payment options.
	/// </summary>
	/// <param name="TransactionId">Transaction ID</param>
	/// <param name="GivenUp">Called with the transaction ID when the app stops waiting, so a later message for it is
	/// ignored.</param>
	public class OptionsTransaction(string TransactionId, Action<string> GivenUp) : Transaction(TransactionId)
	{
		private readonly TaskCompletionSource<IDictionary<CaseInsensitiveString, object>[]> result = new();

		/// <summary>
		/// Called with the transaction ID when the app stops waiting.
		/// </summary>
		private readonly Action<string> givenUp = GivenUp;

		/// <summary>
		/// Completes when the service opens a page for the user, such as a bank's sign-in page.
		/// </summary>
		private readonly TaskCompletionSource pageOpened = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>
		/// Guards <see cref="isPageOpen"/> and <see cref="isGivenUp"/>.
		/// </summary>
		private readonly object synch = new();

		/// <summary>
		/// If the service has opened a page for the user.
		/// </summary>
		private bool isPageOpen;

		/// <summary>
		/// If the app has stopped waiting for the options, so a page from the service must not open any more.
		/// </summary>
		private bool isGivenUp;

		/// <summary>
		/// Called when procedure has failed.
		/// </summary>
		/// <param name="Message">Error message</param>
		public override void ErrorReported(string Message)
		{
			this.result.TrySetException(new Exception(Message));
		}

		/// <summary>
		/// Called when procedure has completed.
		/// </summary>
		/// <param name="Options">Available options.</param>
		public void Completed(IDictionary<CaseInsensitiveString, object>[] Options)
		{
			this.result.TrySetResult(Options);
		}

		/// <summary>
		/// Notes that the service wants to open a page for the user, unless the app has stopped waiting.
		/// </summary>
		/// <returns>If the page may open.</returns>
		public bool TryOpenPage()
		{
			lock (this.synch)
			{
				if (this.isGivenUp)
					return false;

				this.isPageOpen = true;
			}

			this.pageOpened.TrySetResult();
			return true;
		}

		/// <summary>
		/// Waits for the options. The service must give them, or open a page for the user, within the time limit; once
		/// a page is open, the user takes the time they need.
		/// </summary>
		/// <param name="TimeLimit">How long the service has to answer or open a page.</param>
		/// <param name="Cancel">Stops waiting, such as when the user leaves.</param>
		/// <returns>Available options</returns>
		/// <exception cref="TimeoutException">The service neither answered nor opened a page in time.</exception>
		/// <exception cref="OperationCanceledException">The wait was stopped.</exception>
		public async Task<IDictionary<CaseInsensitiveString, object>[]> WaitAsync(TimeSpan TimeLimit, CancellationToken Cancel)
		{
			try
			{
				return await ServiceAnswerWait.WaitAsync(this.result.Task, this.pageOpened.Task, TimeLimit, this.TryGiveUp,
					Cancel);
			}
			catch (OperationCanceledException)
			{
				lock (this.synch)
				{
					this.isGivenUp = true;
				}

				this.Forget();
				throw;
			}
		}

		/// <summary>
		/// Stops waiting when the time is up, unless the service opened a page meanwhile.
		/// </summary>
		/// <returns>If the app stopped waiting.</returns>
		private bool TryGiveUp()
		{
			lock (this.synch)
			{
				if (this.isPageOpen)
					return false;

				this.isGivenUp = true;
			}

			this.Forget();
			return true;
		}

		/// <summary>
		/// Lets go of the transaction once the app has stopped waiting. An error the service reports later is read here,
		/// since nobody waits for it any more, and the transaction is forgotten, so a later message for it is ignored.
		/// </summary>
		private void Forget()
		{
			_ = this.result.Task.ContinueWith(static Answer => { _ = Answer.Exception; }, CancellationToken.None,
				TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

			this.givenUp(this.TransactionId);
		}
	}
}
