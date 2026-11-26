namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// Decides what the "needs a fix" banner on the Fill in step of a new contract says and which field it shows, and which
	/// field "Read the contract" leads back to from its row of details not filled in yet. The rules read only plain facts
	/// about the values, so they need nothing but .NET.
	/// </summary>
	public static class ContractFillRules
	{
		/// <summary>
		/// Counts the values that need a fix.
		/// </summary>
		/// <param name="Fields">The values, in the order the contract lists them.</param>
		/// <returns>How many need a fix.</returns>
		public static int CountFixes(IReadOnlyList<ContractFieldState> Fields)
		{
			int Count = 0;

			foreach (ContractFieldState Field in Fields)
			{
				if (Field.NeedsFix)
					Count++;
			}

			return Count;
		}

		/// <summary>
		/// Picks the title of the "needs a fix" banner. A missing file comes first, since nothing the user fixes here lets the
		/// contract be created in the app.
		/// </summary>
		/// <param name="Fields">The values, in the order the contract lists them.</param>
		/// <returns>The title, or <see cref="ContractFixTitle.None"/> when nothing needs a fix.</returns>
		public static ContractFixTitle GetFixTitle(IReadOnlyList<ContractFieldState> Fields)
		{
			int Count = CountFixes(Fields);

			if (Count == 0)
				return ContractFixTitle.None;

			if (FindFirst(Fields, Field => Field.IsMissingFile) >= 0)
				return ContractFixTitle.NeedsFile;

			return Count == 1 ? ContractFixTitle.OneField : ContractFixTitle.SeveralFields;
		}

		/// <summary>
		/// Finds the value the "needs a fix" banner names under its title, and that its Show button scrolls to: the first
		/// missing file when the title says a file is missing, and otherwise the first value that needs a fix.
		/// </summary>
		/// <param name="Fields">The values, in the order the contract lists them.</param>
		/// <returns>The value's position in <paramref name="Fields"/>, or -1 when nothing needs a fix.</returns>
		public static int FindFixTarget(IReadOnlyList<ContractFieldState> Fields)
		{
			int MissingFile = FindFirst(Fields, Field => Field.IsMissingFile);
			return MissingFile >= 0 ? MissingFile : FindFirst(Fields, Field => Field.NeedsFix);
		}

		/// <summary>
		/// Finds the field that a tap on "Read the contract"'s row of details not filled in yet leads to on the Fill in step:
		/// the first field, in the form's order, that the text shows as a blank. When the blanks the text shows are only
		/// values the user doesn't type in, such as a calculated total, it is the first empty field, and else the first that
		/// needs a fix.
		/// </summary>
		/// <param name="Fields">The fields of the Fill in step, in the form's order.</param>
		/// <param name="TextNames">The names of the values the contract's text uses.</param>
		/// <returns>The field's position in <paramref name="Fields"/>, or -1 when no field is empty or needs a fix.</returns>
		public static int FindFirstMissing(IReadOnlyList<ContractFieldState> Fields, IReadOnlyCollection<string> TextNames)
		{
			int InText = FindFirst(Fields, Field => Field.IsBlank && TextNames.Contains(Field.Name));
			if (InText >= 0)
				return InText;

			int Blank = FindFirst(Fields, Field => Field.IsBlank);
			return Blank >= 0 ? Blank : FindFirst(Fields, Field => Field.NeedsFix);
		}

		/// <summary>
		/// Checks if a value is a blank the user can still fill in on the steps of a new contract, counted as the contract's
		/// text shows it. Values from signers' IDs are added when they sign, files can't be added in the app, and a reference
		/// to another contract that has labels shows its labels whether a contract is chosen or not, so none of them counts.
		/// </summary>
		/// <param name="IsFromSignerId">If the value is taken from a signer's ID when they sign.</param>
		/// <param name="IsFile">If the value is an attached file.</param>
		/// <param name="ShowsLabels">If the value is a reference to another contract that shows its labels in the text.</param>
		/// <param name="SentenceValue">The value as the contract's sentences show it, empty when nothing is filled in.</param>
		/// <returns>If it is a blank the user can fill in.</returns>
		public static bool IsBlankToFill(bool IsFromSignerId, bool IsFile, bool ShowsLabels, string? SentenceValue)
		{
			if (IsFromSignerId || IsFile || ShowsLabels)
				return false;

			return string.IsNullOrWhiteSpace(SentenceValue);
		}

		/// <summary>
		/// Finds the first value that matches a condition.
		/// </summary>
		/// <param name="Fields">The values.</param>
		/// <param name="Condition">The condition.</param>
		/// <returns>The value's position, or -1 when none matches.</returns>
		private static int FindFirst(IReadOnlyList<ContractFieldState> Fields, Func<ContractFieldState, bool> Condition)
		{
			for (int i = 0; i < Fields.Count; i++)
			{
				if (Condition(Fields[i]))
					return i;
			}

			return -1;
		}
	}
}
