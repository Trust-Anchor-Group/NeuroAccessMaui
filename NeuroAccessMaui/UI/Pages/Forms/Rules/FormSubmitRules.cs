namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides what happens to each field just before a form is sent.
	/// </summary>
	/// <remarks>
	/// The form serializer sends every field except those marked read-only or uncertain (notSame), and those excluded. A field
	/// gets the user's values with its SetValue method, which also clears the uncertain mark.
	/// <list type="bullet">
	/// <item><description>Hidden fields always go back as they came. One the serializer would drop, because the sender marked it
	/// read-only or uncertain, is replaced by a plain copy with the same values.</description></item>
	/// <item><description>A changed answer is set and sent.</description></item>
	/// <item><description>When only changes are sent, every unchanged answer is excluded, and so is every other field that isn't
	/// hidden, shown or not. When the whole form is sent, an unchanged answer goes back as it came; one that came marked
	/// uncertain stays out, as the serializer would leave it.</description></item>
	/// <item><description>Read-only answers, fixed text and images are left to the serializer, which doesn't send them as
	/// answers.</description></item>
	/// </list>
	/// </remarks>
	public static class FormSubmitRules
	{
		/// <summary>
		/// Decides what happens to a field before the form is sent.
		/// </summary>
		/// <param name="Role">The part the field plays.</param>
		/// <param name="ReadOnly">If the field is marked read-only.</param>
		/// <param name="NotSame">If the field is marked uncertain now.</param>
		/// <param name="OriginallyNotSame">If the field came marked uncertain.</param>
		/// <param name="Changed">If the user changed the answer.</param>
		/// <param name="Mode">How the form is sent.</param>
		/// <returns>What the page does with the field.</returns>
		public static FormFieldAction ActionFor(FormFieldRole Role, bool ReadOnly, bool NotSame, bool OriginallyNotSame, bool Changed,
			FormSendMode Mode)
		{
			switch (Role)
			{
				case FormFieldRole.Hidden:
					return IsSerialized(ReadOnly, NotSame) ? FormFieldAction.Leave : FormFieldAction.RestoreHidden;

				case FormFieldRole.Fixed:
				case FormFieldRole.Media:
					return FormFieldAction.Leave;
			}

			if (ReadOnly)
				return FormFieldAction.Leave;

			if (Changed)
				return FormFieldAction.Send;

			if (Mode == FormSendMode.ChangedOnly || OriginallyNotSame)
				return FormFieldAction.Exclude;

			return FormFieldAction.Leave;
		}

		/// <summary>
		/// Tells if a field of the form is left out of a send, whether the page shows it or not. When only changes are sent,
		/// every field but the hidden ones and the changed answers is left out, so a field the form's layout doesn't show isn't
		/// sent either.
		/// </summary>
		/// <param name="Mode">How the form is sent.</param>
		/// <param name="Hidden">If the field is hidden, which always goes back as it came.</param>
		/// <param name="SentAnswer">If the field is a changed answer the page sends.</param>
		/// <returns>If the field is excluded from the send.</returns>
		public static bool IsLeftOut(FormSendMode Mode, bool Hidden, bool SentAnswer)
		{
			return Mode == FormSendMode.ChangedOnly && !Hidden && !SentAnswer;
		}

		/// <summary>
		/// Tells if the form serializer sends a field's values, as it does for every field not marked read-only or uncertain.
		/// </summary>
		/// <param name="ReadOnly">If the field is marked read-only.</param>
		/// <param name="NotSame">If the field is marked uncertain.</param>
		/// <returns>If the serializer sends the field.</returns>
		public static bool IsSerialized(bool ReadOnly, bool NotSame)
		{
			return !ReadOnly && !NotSame;
		}

		/// <summary>
		/// The values a hidden field goes back with: exactly the values it came with, none included.
		/// </summary>
		/// <param name="Original">The values the field came with, or null when it came with none.</param>
		/// <returns>A copy of the values, or null when it came with none.</returns>
		public static string[]? HiddenValues(IReadOnlyList<string>? Original)
		{
			return Original is null ? null : [.. Original];
		}
	}
}
