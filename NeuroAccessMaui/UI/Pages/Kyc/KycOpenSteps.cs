using System;
using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Runs the steps of opening an application, each with a time limit, and keeps the name of the step that runs, so a
	/// failure can say where opening stopped. A step that never ends then ends the opening with a
	/// <see cref="TimeoutException"/>, instead of leaving the page loading for ever.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. A step that is given up goes on in the background; only the
	/// waiting for it stops.
	/// </remarks>
	public sealed class KycOpenSteps
	{
		private readonly TimeSpan stepTimeout;

		/// <summary>
		/// Creates the steps of opening an application.
		/// </summary>
		/// <param name="StepTimeout">How long a step may take before the opening stops waiting for it.</param>
		public KycOpenSteps(TimeSpan StepTimeout)
		{
			this.stepTimeout = StepTimeout;
		}

		/// <summary>
		/// The name of the step that runs, or ran last. Empty before the first step.
		/// </summary>
		public string Current { get; private set; } = string.Empty;

		/// <summary>
		/// Marks the start of a step that runs at once, without waiting, so a failure in it names it.
		/// </summary>
		/// <param name="Step">The step's name.</param>
		public void Begin(string Step)
		{
			this.Current = Step;
		}

		/// <summary>
		/// Runs a step and stops waiting for it when it takes longer than the time limit.
		/// </summary>
		/// <param name="Step">The step's name.</param>
		/// <param name="Work">Starts the step.</param>
		/// <returns>A task that ends with the step, or with a <see cref="TimeoutException"/> when the step takes too long.</returns>
		public Task RunAsync(string Step, Func<Task> Work)
		{
			this.Current = Step;
			return Work().WaitAsync(this.stepTimeout);
		}

		/// <summary>
		/// Runs a step that gives a result, and stops waiting for it when it takes longer than the time limit.
		/// </summary>
		/// <typeparam name="T">The type of the result.</typeparam>
		/// <param name="Step">The step's name.</param>
		/// <param name="Work">Starts the step.</param>
		/// <returns>The step's result. The task ends with a <see cref="TimeoutException"/> when the step takes too long.</returns>
		public Task<T> RunAsync<T>(string Step, Func<Task<T>> Work)
		{
			this.Current = Step;
			return Work().WaitAsync(this.stepTimeout);
		}
	}
}
