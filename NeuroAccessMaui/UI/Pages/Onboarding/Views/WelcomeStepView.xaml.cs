using System.ComponentModel;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace NeuroAccessMaui.UI.Pages.Onboarding.Views
{
	/// <summary>
	/// The welcome step of sign-up: the app's name, and the ways to start.
	/// </summary>
	public partial class WelcomeStepView : BaseOnboardingView
	{
		/// <summary>
		/// Creates the view with its view model.
		/// </summary>
		/// <returns>The view.</returns>
		public static WelcomeStepView Create()
		{
			return Create<WelcomeStepView>();
		}

		/// <summary>
		/// Creates the view.
		/// </summary>
		/// <param name="ViewModel">The welcome step's view model.</param>
		public WelcomeStepView(WelcomeOnboardingStepViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentViewModel = ViewModel;

			ViewModel.PropertyChanged += this.ViewModel_PropertyChanged;
		}

		/// <summary>
		/// Moves screen reader focus to the title of what now shows, when a way to start is chosen or the user goes back to
		/// the ways to start, since the part they were on has gone.
		/// </summary>
		private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName != nameof(WelcomeOnboardingStepViewModel.ShowsChoices) ||
				Sender is not WelcomeOnboardingStepViewModel ViewModel)
			{
				return;
			}

			Label Heading = ViewModel.ShowsChoices ? this.ChoicesHeading
				: ViewModel.IsInviteShown ? this.InviteHeading
				: this.OldPhoneHeading;

			this.Dispatcher.Dispatch(() => Heading.SetSemanticFocus());
		}
	}
}
