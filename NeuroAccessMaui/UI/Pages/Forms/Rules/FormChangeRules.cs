namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides when an answer counts as changed, when the page marks it as changed, and how many changes a send carries.
	/// </summary>
	public static class FormChangeRules
	{
		/// <summary>
		/// Puts values in the form the page compares them in: no values for none, and no values for a single empty value.
		/// </summary>
		/// <param name="Values">The values, or null.</param>
		/// <returns>The values to compare.</returns>
		public static IReadOnlyList<string> Normalize(IReadOnlyList<string>? Values)
		{
			if (Values is null || Values.Count == 0)
				return [];

			if (Values.Count == 1 && string.IsNullOrEmpty(Values[0]))
				return [];

			return [.. Values];
		}

		/// <summary>
		/// Tells if the current values differ from the values the form came with.
		/// </summary>
		/// <param name="Original">The values the form came with.</param>
		/// <param name="Current">The values the user has now.</param>
		/// <param name="Unordered">If the order of the values doesn't matter, as for several choices.</param>
		/// <returns>If the answer is changed.</returns>
		public static bool IsChanged(IReadOnlyList<string>? Original, IReadOnlyList<string>? Current, bool Unordered)
		{
			IReadOnlyList<string> Before = Normalize(Original);
			IReadOnlyList<string> After = Normalize(Current);

			if (Before.Count != After.Count)
				return true;

			if (Unordered)
			{
				List<string> SortedBefore = [.. Before];
				List<string> SortedAfter = [.. After];
				SortedBefore.Sort(StringComparer.Ordinal);
				SortedAfter.Sort(StringComparer.Ordinal);
				return !SortedBefore.SequenceEqual(SortedAfter, StringComparer.Ordinal);
			}

			return !Before.SequenceEqual(After, StringComparer.Ordinal);
		}

		/// <summary>
		/// Tells if the page marks an answer as changed, with a dot beside its label. When only changes are sent, every change
		/// is marked. When the whole form is sent, only a changed answer that came with a value is marked, since filling in an
		/// empty question is not a change to anything.
		/// </summary>
		/// <param name="Mode">How the form is sent.</param>
		/// <param name="Changed">If the answer is changed.</param>
		/// <param name="Original">The values the form came with.</param>
		/// <returns>If the answer is marked as changed.</returns>
		public static bool IsMarked(FormSendMode Mode, bool Changed, IReadOnlyList<string>? Original)
		{
			if (!Changed)
				return false;

			return Mode == FormSendMode.ChangedOnly || Normalize(Original).Count > 0;
		}

		/// <summary>
		/// Counts the changes a send carries: the editable answers that are changed. Read-only, hidden and fixed fields never
		/// count.
		/// </summary>
		/// <param name="Fields">For each field: its role, if it is read-only, and if it is changed.</param>
		/// <returns>The number of changes.</returns>
		public static int CountChanges(IEnumerable<(FormFieldRole Role, bool ReadOnly, bool Changed)> Fields)
		{
			int Count = 0;

			foreach ((FormFieldRole Role, bool ReadOnly, bool Changed) in Fields)
			{
				if (Role == FormFieldRole.Editable && !ReadOnly && Changed)
					Count++;
			}

			return Count;
		}

		/// <summary>
		/// Lists the fields a send carries as changes: the editable answers that are changed and have a variable name, in
		/// order. A send and a send tried again both work it out from the answers as they are at that moment.
		/// </summary>
		/// <param name="Fields">For each field: its variable name, its role, if it is read-only, and if it is changed.</param>
		/// <returns>The variable names of the changed fields.</returns>
		public static IReadOnlyList<string> ChangedVars(IEnumerable<(string Var, FormFieldRole Role, bool ReadOnly, bool Changed)> Fields)
		{
			List<string> Vars = [];

			foreach ((string Var, FormFieldRole Role, bool ReadOnly, bool Changed) in Fields)
			{
				if (Role == FormFieldRole.Editable && !ReadOnly && Changed && !string.IsNullOrEmpty(Var))
					Vars.Add(Var);
			}

			return Vars;
		}

		/// <summary>
		/// Writes the line under the label of an answer marked as changed: the field's description followed by the word that
		/// marks it, without doubling the description's own full stop. A description that ends in a question or an
		/// exclamation keeps its mark and gets the word after a space.
		/// </summary>
		/// <param name="Description">The field's description; may be empty.</param>
		/// <param name="Mark">The word that marks the answer as changed, in the user's language.</param>
		/// <param name="WithMark">Joins a description that doesn't end a sentence with the mark, such as "{0}. Changed".</param>
		/// <returns>The line under the label.</returns>
		public static string MarkedDescription(string Description, string Mark, Func<string, string> WithMark)
		{
			string Text = Description.Trim();

			if (Text.Length > 0 && (Text[^1] == '?' || Text[^1] == '!' || Text[^1] == '…'))
				return Text + " " + Mark;

			Text = Text.TrimEnd('.').TrimEnd();

			return Text.Length == 0 ? Mark : WithMark(Text);
		}
	}
}
