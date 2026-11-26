using NeuroAccessMaui.Animations;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract.Views
{
	/// <summary>
	/// The step of the new-contract wizard where the user fills in the contract's values.
	/// </summary>
	public partial class ParametersView : BaseNewContractView
	{
		/// <summary>
		/// How long the scrolling to a field waits, so a list that was just shown again has laid out its rows.
		/// </summary>
		private static readonly TimeSpan scrollDelay = TimeSpan.FromMilliseconds(100);

		/// <summary>
		/// The view model whose requests to show a field this step follows.
		/// </summary>
		private NewContractViewModel? viewModel;

		/// <summary>
		/// Creates the step where the user fills in the contract's values.
		/// </summary>
		public ParametersView()
		{
			this.InitializeComponent();
		}

		/// <inheritdoc/>
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();

			if (this.viewModel is not null)
				this.viewModel.ParameterToShowRequested -= this.ViewModel_ParameterToShowRequested;

			this.viewModel = this.BindingContext as NewContractViewModel;

			if (this.viewModel is not null)
				this.viewModel.ParameterToShowRequested += this.ViewModel_ParameterToShowRequested;
		}

		/// <summary>
		/// Scrolls a field to the top of the list: the one the "needs a fix" banner names, or the first one the contract's text
		/// shows as not filled in yet.
		/// </summary>
		/// <param name="Sender">The view model.</param>
		/// <param name="Parameter">The field.</param>
		private void ViewModel_ParameterToShowRequested(object? Sender, ObservableParameter Parameter)
		{
			this.Dispatcher.DispatchDelayed(scrollDelay, () =>
			{
				try
				{
					this.ParametersList.ScrollTo(Parameter, position: ScrollToPosition.Start, animate: !MotionPreferences.ReduceMotion);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}
	}
}
