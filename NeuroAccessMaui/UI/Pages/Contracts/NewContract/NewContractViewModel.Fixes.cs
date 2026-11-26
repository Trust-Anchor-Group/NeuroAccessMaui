using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// Leading the user to the fields on the Fill in step that need them: from the "needs a fix" banner, and from the row of
	/// details not filled in yet on the contract's text.
	/// </summary>
	public partial class NewContractViewModel
	{
		/// <summary>
		/// Asks the Fill in step to scroll a field into view. The field is one of <see cref="InputParameters"/>.
		/// </summary>
		public event EventHandler<ObservableParameter>? ParameterToShowRequested;

		/// <summary>
		/// Scrolls to the field the "needs a fix" banner names.
		/// </summary>
		[RelayCommand]
		private void ShowFirstFix()
		{
			if (this.FirstParameterToFix is ObservableParameter Parameter)
				this.ShowParameter(Parameter);
		}

		/// <summary>
		/// Asks the Fill in step to scroll a field into view.
		/// </summary>
		/// <param name="Parameter">The field, one of <see cref="InputParameters"/>.</param>
		private void ShowParameter(ObservableParameter Parameter)
		{
			this.ParameterToShowRequested?.Invoke(this, Parameter);
		}

		/// <summary>
		/// Describes values for <see cref="ContractFillRules"/>.
		/// </summary>
		/// <param name="Parameters">The values, in the order they are shown.</param>
		/// <returns>What the rules need to know about each value, in the same order.</returns>
		private static ContractFieldState[] GetFieldStates(IReadOnlyList<ObservableParameter> Parameters)
		{
			ContractFieldState[] States = new ContractFieldState[Parameters.Count];

			for (int i = 0; i < Parameters.Count; i++)
			{
				ObservableParameter Parameter = Parameters[i];
				States[i] = new ContractFieldState(Parameter.Name, !IsParameterComplete(Parameter), IsMissingRequiredFile(Parameter),
					IsBlankToFill(Parameter));
			}

			return States;
		}
	}
}
