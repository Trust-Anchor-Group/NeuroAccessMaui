namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Passes automation ids that a page gives a shared control on to the part of the control they name, such as the Back
	/// button of a <see cref="PageHeader"/>.
	/// </summary>
	/// <remarks>
	/// The page declares the id from <c>AutomationIds</c> on a property that ends in <c>AutomationId</c>, such as
	/// <c>BackAutomationId</c>, and the automation contract check counts that as the id's declaration. The id is set with
	/// <see cref="BindableObject.SetValue(BindableProperty, object)"/>, because the <see cref="Element.AutomationId"/>
	/// setter refuses a second value, and a control in a recycled list row gets a new one.
	/// </remarks>
	public static class KitAutomation
	{
		/// <summary>
		/// Gives a part of a control an automation id, or takes it away.
		/// </summary>
		/// <param name="Target">The part, such as a button inside the control.</param>
		/// <param name="Id">The id, or null or empty to take it away.</param>
		public static void Forward(Element Target, string? Id)
		{
			if (string.IsNullOrEmpty(Id))
				Target.ClearValue(Element.AutomationIdProperty);
			else
				Target.SetValue(Element.AutomationIdProperty, Id);
		}
	}
}
