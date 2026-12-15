using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Contracts.SigningBlockers
{
	/// <summary>
	/// Explains what prevents signing and offers the actions that can help.
	/// </summary>
	public sealed class SigningBlockersPopup : BottomSheetPopup
	{
		/// <summary>
		/// Creates the signing sheet.
		/// </summary>
		/// <param name="Model">The reasons and available actions.</param>
		private SigningBlockersPopup(SigningBlockersViewModel Model)
		{
			this.BindingContext = Model;
			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.ContractGuardTitle)], null));

			foreach (ContractSigningBlocker Blocker in Model.Blockers)
			{
				Label Message = CreateText(Blocker.Message, "FontSizeLg", false);
				Message.Padding = new Thickness(4, 0);
				Message.LineHeight = 1.25;
				this.Add(Message);

				if (Blocker.HasAction && Blocker.ActionText is string ActionText)
				{
					TextButton Action = CreateButton(ActionText, "FilledTextButton", Model.RunActionCommand);
					Action.CommandParameter = Blocker;
					this.Add(Action);
				}
			}
		}

		/// <summary>
		/// Shows the reasons in the standard bottom sheet.
		/// </summary>
		/// <param name="Model">The reasons and available actions.</param>
		/// <returns>A task that completes when the sheet closes.</returns>
		internal static Task ShowAsync(SigningBlockersViewModel Model)
		{
			return ShowSheetAsync(new SigningBlockersPopup(Model));
		}
	}
}
