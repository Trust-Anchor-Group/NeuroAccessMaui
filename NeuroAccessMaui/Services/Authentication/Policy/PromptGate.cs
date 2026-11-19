using System;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Lets one authentication prompt run at a time. A second request waits until the first has finished, instead of opening a
	/// second PIN sheet or biometric prompt that could leave one of them waiting for good. It never grants by itself: a request
	/// that waits too long, is cancelled, is refused, or comes after the gate is closed gets the refusal its caller gave.
	/// </summary>
	/// <remarks>
	/// The continuation stays on the caller's context, so a prompt started from the main thread runs on the main thread.
	/// </remarks>
	public sealed class PromptGate : IDisposable
	{
		private readonly SemaphoreSlim semaphore = new(1, 1);
		private readonly CancellationTokenSource closing = new();
		private readonly object sync = new();
		private long nextTicket;
		private long refusedUpTo;
		private int users;
		private bool isDisposed;
		private int isSemaphoreDisposed;

		/// <summary>
		/// Runs a prompt when no other prompt is running.
		/// </summary>
		/// <typeparam name="T">The prompt's result.</typeparam>
		/// <param name="Prompt">The prompt. It gets a token that is cancelled when <paramref name="Token"/> is, or the gate
		/// closes.</param>
		/// <param name="Refusal">The result when the prompt does not run, or is cancelled. It must never grant anything.</param>
		/// <param name="WaitLimit">How long to wait for another prompt to finish.</param>
		/// <param name="Token">Cancels the wait and the prompt.</param>
		/// <returns>The prompt's result, or <paramref name="Refusal"/>.</returns>
		public async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> Prompt, T Refusal, TimeSpan WaitLimit, CancellationToken Token)
		{
			long Ticket;
			CancellationToken Closing;

			lock (this.sync)
			{
				if (this.isDisposed)
					return Refusal;

				this.users++;
				Ticket = ++this.nextTicket;
				Closing = this.closing.Token;
			}

			try
			{
				using CancellationTokenSource Linked = CancellationTokenSource.CreateLinkedTokenSource(Token, Closing);
				bool Entered;

				try
				{
					Entered = await this.semaphore.WaitAsync(WaitLimit, Linked.Token);
				}
				catch (OperationCanceledException)
				{
					return Refusal;
				}

				if (!Entered)
					return Refusal;

				try
				{
					// A wait can be granted in the same moment it is cancelled, as the gate closes or the caller gives up. The
					// semaphore then reports it entered, so the cancellation is checked here as well.
					if (Linked.Token.IsCancellationRequested || this.IsRefused(Ticket))
						return Refusal;

					return await Prompt(Linked.Token);
				}
				catch (OperationCanceledException)
				{
					return Refusal;
				}
				finally
				{
					this.semaphore.Release();
				}
			}
			finally
			{
				bool DisposeNow;

				lock (this.sync)
				{
					this.users--;
					DisposeNow = this.isDisposed && this.users == 0;
				}

				if (DisposeNow)
					this.DisposeSemaphore();
			}
		}

		/// <summary>
		/// Refuses every request that is waiting now. The prompt that is running carries on, and requests made later run as
		/// usual. Used when the user is sent to define a new PIN, so no waiting prompt runs over it.
		/// </summary>
		public void RefuseWaiting()
		{
			lock (this.sync)
			{
				this.refusedUpTo = this.nextTicket;
			}
		}

		/// <summary>
		/// Closes the gate. Waiting and running prompts are cancelled, later requests are refused, and the gate's resources are
		/// released once no prompt holds it.
		/// </summary>
		public void Dispose()
		{
			bool DisposeNow;

			lock (this.sync)
			{
				if (this.isDisposed)
					return;

				this.isDisposed = true;
				DisposeNow = this.users == 0;
			}

			this.closing.Cancel();

			if (DisposeNow)
				this.DisposeSemaphore();

			this.closing.Dispose();
		}

		/// <summary>
		/// Gets if a request was waiting when <see cref="RefuseWaiting"/> was called.
		/// </summary>
		/// <param name="Ticket">The request's ticket, numbered in the order requests came in.</param>
		/// <returns>If the request is refused.</returns>
		private bool IsRefused(long Ticket)
		{
			lock (this.sync)
			{
				return this.isDisposed || Ticket <= this.refusedUpTo;
			}
		}

		/// <summary>
		/// Disposes the semaphore once, when no prompt holds it.
		/// </summary>
		private void DisposeSemaphore()
		{
			if (Interlocked.Exchange(ref this.isSemaphoreDisposed, 1) == 0)
				this.semaphore.Dispose();
		}
	}
}
