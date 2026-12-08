namespace NeuroAccessMaui.Services.Wallet
{
	/// <summary>
	/// Waits for a payment service's answer to a request that may need the user on a page of the service's own, such as
	/// a bank's sign-in page. The service must answer, or open such a page, within a time limit. Once the page is open,
	/// the user takes the time they need, and can stop waiting.
	/// </summary>
	public static class ServiceAnswerWait
	{
		/// <summary>
		/// Waits for the answer.
		/// </summary>
		/// <typeparam name="T">The kind of answer.</typeparam>
		/// <param name="Answer">Completes with the service's answer, or fails with the error it reported.</param>
		/// <param name="PageOpened">Completes when the service opens a page for the user.</param>
		/// <param name="TimeLimit">How long the service has to answer or open a page.</param>
		/// <param name="TryGiveUp">Stops waiting when the time is up, unless a page opened meanwhile. Returns if it did.</param>
		/// <param name="Cancel">Stops waiting, such as when the user leaves.</param>
		/// <returns>The answer.</returns>
		/// <exception cref="TimeoutException">The service neither answered nor opened a page in time.</exception>
		/// <exception cref="OperationCanceledException">The wait was stopped.</exception>
		public static async Task<T> WaitAsync<T>(Task<T> Answer, Task PageOpened, TimeSpan TimeLimit, Func<bool> TryGiveUp,
			CancellationToken Cancel)
		{
			using (CancellationTokenSource DelayCancel = CancellationTokenSource.CreateLinkedTokenSource(Cancel))
			{
				Task TimeUp = Task.Delay(TimeLimit, DelayCancel.Token);
				Task First = await Task.WhenAny(Answer, PageOpened, TimeUp);
				DelayCancel.Cancel();

				if (ReferenceEquals(First, TimeUp))
				{
					Cancel.ThrowIfCancellationRequested();

					// An answer that came at the same moment as the time limit still counts.
					if (!Answer.IsCompleted && TryGiveUp())
						throw new TimeoutException();
				}
			}

			return await Answer.WaitAsync(Cancel);
		}
	}
}
