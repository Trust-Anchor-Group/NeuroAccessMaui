using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The last onboarding step, which says that everything is set up and goes on to the app.
	/// </summary>
	public partial class FinalizeOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		/// <summary>
		/// Creates the view model of the last step.
		/// </summary>
		public FinalizeOnboardingStepViewModel() : base(OnboardingStep.Finalize) { }

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpDoneTitle)];

		/// <inheritdoc/>
		public override string Description => ServiceRef.Localizer[nameof(AppResources.SuccessTitle)];

		/// <summary>
		/// Finishes onboarding and opens the app.
		/// </summary>
		[RelayCommand]
		private async Task ContinueAsync()
		{
			if (this.CoordinatorViewModel is not null)
				await this.CoordinatorViewModel.GoToNextCommand.ExecuteAsync(null);
		}
	}
}
