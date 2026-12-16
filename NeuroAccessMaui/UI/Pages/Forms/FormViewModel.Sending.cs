using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Forms.Fields;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.FieldTypes;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// Sending the form, and what the page does with the result.
	/// </summary>
	public sealed partial class FormViewModel
	{
		private const int maxCheckWaits = 5;

		/// <summary>
		/// Sends the form. When an answer has a problem the user hasn't seen yet, its error shows instead and nothing is sent.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSend), AllowConcurrentExecutions = false)]
		private async Task SendAsync()
		{
			await this.SendNowAsync();
		}

		/// <summary>
		/// Sends the form again, as it is now. The changes it carries are worked out from the answers again, exactly as for a
		/// first send, and like the send button it can't be tapped while nothing would be sent.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSend), AllowConcurrentExecutions = false)]
		private async Task RetryAsync()
		{
			await this.SendNowAsync();
		}

		/// <summary>
		/// Waits for checks of answers still running, shows the error of every answer with a problem the user hasn't seen yet,
		/// and, when there is none, sends the form with the changes the answers have now.
		/// </summary>
		private async Task SendNowAsync()
		{
			if (!await this.WaitForChecksAsync())
				return;

			if (this.ShowProblems())
				return;

			IReadOnlyList<string> ChangedVars = FormChangeRules.ChangedVars(
				this.fields.Select(Answer => (Answer.Var, FormFieldRole.Editable, Answer.IsReadOnly, Answer.IsChanged)));

			await this.SendCoreAsync(ChangedVars);
		}

		/// <summary>
		/// Waits for the checks of answers that run off the main thread, so the send sees their results.
		/// </summary>
		/// <returns>If no check runs any more; false when the page closed, or the user kept changing answers meanwhile.</returns>
		private async Task<bool> WaitForChecksAsync()
		{
			for (int i = 0; i < maxCheckWaits; i++)
			{
				List<Task> Running = [];

				foreach (FormFieldItem Field in this.fields)
				{
					if (Field.IsChecking)
						Running.Add(Field.PendingCheck);
				}

				if (Running.Count == 0)
					return true;

				await Task.WhenAll(Running);

				if (this.closed)
					return false;
			}

			return !this.fields.Any(Field => Field.IsChecking);
		}

		/// <summary>
		/// Shows the error of every answer with a problem the user hasn't seen yet.
		/// </summary>
		/// <returns>If an answer has a problem, or is still being checked, so nothing may be sent.</returns>
		private bool ShowProblems()
		{
			bool Any = false;

			foreach (FormFieldItem Field in this.fields)
			{
				if (Field.BlocksSubmit)
				{
					Field.Touch();
					Any = true;
				}
			}

			if (Any)
				this.Recount();

			return Any;
		}

		private async Task SendCoreAsync(IReadOnlyList<string> ChangedVars)
		{
			FormNavigationArgs? Args = this.args;
			DataForm? Form = this.form;

			if (Args is null || Form is null || this.closed || this.IsSending)
				return;

			this.ClearResult();
			this.IsSending = true;
			this.Recount();

			CancellationTokenSource Cancellation = new();
			this.sendCancellation = Cancellation;

			List<Field> Excluded = [];
			FormResult? Result;

			try
			{
				await this.PrepareAsync(Form, Excluded);
				Result = await Args.SubmitAsync(new FormSubmission(Form, ChangedVars, Cancellation.Token));
			}
			catch (Exception Ex)
			{
				if (!this.closed)
					ServiceRef.LogService.LogException(Ex);

				Result = null;
			}
			finally
			{
				foreach (Field Field in Excluded)
					Field.Exclude = false;

				this.sendCancellation = null;
				Cancellation.Dispose();
			}

			if (this.closed)
				return;

			// A sender that failed, or gave nothing back, leaves the answers as they are, with a way to try again.
			Result ??= FormResult.Stay(null, FormTexts.Get(nameof(AppResources.SomethingWentWrong)), FormBannerTone.Error, true);

			try
			{
				await this.HandleResultAsync(Args, Result);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, FormTexts.Get(nameof(AppResources.AlertFormResultFailedTitle)));
			}
			finally
			{
				if (!this.closed)
				{
					this.IsSending = false;
					this.Recount();
					this.ShowPendingUpdate();
				}
			}
		}

		/// <summary>
		/// Gets the form ready to send: changed answers get the user's values, unchanged ones go back as they came or are
		/// excluded, and hidden fields the serializer would drop are replaced by plain copies with the values they came with.
		/// When only changes are sent, every field that isn't hidden or a changed answer is excluded, also the ones the form's
		/// layout doesn't show.
		/// </summary>
		/// <remarks>
		/// Each answer's field is looked up in the form by its name, since the form's sender may have replaced the fields since
		/// the page showed them. Values are set off the main thread, since setting a value runs the form's own checks, a pattern
		/// among them, without a time limit. Values the page's own check couldn't check in time are never set; that field is
		/// excluded instead.
		/// </remarks>
		/// <param name="Form">The form.</param>
		/// <param name="Excluded">Gets the fields excluded for this send, so they can be put back afterwards.</param>
		private async Task PrepareAsync(DataForm Form, List<Field> Excluded)
		{
			List<(FormFieldItem Answer, Field Target, string[] Values)> ToSet = [];
			HashSet<Field> Sent = new(ReferenceEqualityComparer.Instance);

			foreach (FormFieldItem Answer in this.fields)
			{
				Field? Target = Answer.Var.Length > 0 ? Form[Answer.Var] : Answer.Field;
				if (Target is null)
					continue;

				FormFieldAction Action = FormSubmitRules.ActionFor(FormFieldRole.Editable, Answer.IsReadOnly, Target.NotSame,
					Answer.OriginallyNotSame, Answer.IsChanged, this.SendMode);

				switch (Action)
				{
					case FormFieldAction.Send:
						Sent.Add(Target);

						string[] Values = Answer.ValuesToSend();
						if (!Target.Edited || !SameValues(Target.ValueStrings, Values))
							ToSet.Add((Answer, Target, Values));
						break;

					case FormFieldAction.Exclude:
					case FormFieldAction.Leave:
						if (Answer.IsReadOnly)
							break;

						// An answer set by an earlier send, and changed back since, goes back with the values it came with.
						string[] Original = Answer.OriginalRaw ?? [];
						if (Target.Edited && !SameValues(Target.ValueStrings, Original))
							ToSet.Add((Answer, Target, Original));

						if (Action == FormFieldAction.Exclude)
							Exclude(Target, Excluded);
						break;
				}
			}

			foreach (Field Other in Form.Fields ?? [])
			{
				if (FormSubmitRules.IsLeftOut(this.SendMode, Other is HiddenField, Sent.Contains(Other)))
					Exclude(Other, Excluded);
			}

			this.RestoreHiddenFields(Form);

			if (ToSet.Count == 0)
				return;

			List<Field> Refused = await Task.Run(async () =>
			{
				List<Field> NotSet = [];

				foreach ((FormFieldItem Answer, Field Target, string[] Values) in ToSet)
				{
					if (!Answer.CanHandToForm(Values))
					{
						NotSet.Add(Target);
						continue;
					}

					try
					{
						await Target.SetValue(Values);
					}
					catch (NullReferenceException) when (Target.PostBack && Target.Form?.Client is null)
					{
						// The value is set before a post-back field tries to tell the form's sender, which a form without a
						// client can't do. The field then counts as a normal one.
					}
				}

				return NotSet;
			});

			foreach (Field Target in Refused)
				Exclude(Target, Excluded);
		}

		/// <summary>
		/// Leaves a field out of this send, and remembers it so it can be put back afterwards.
		/// </summary>
		/// <param name="Target">The field.</param>
		/// <param name="Excluded">The fields excluded for this send.</param>
		private static void Exclude(Field Target, List<Field> Excluded)
		{
			if (Target.Exclude)
				return;

			Target.Exclude = true;
			Excluded.Add(Target);
		}

		/// <summary>
		/// Replaces each hidden field the serializer would drop, because its sender marked it read-only or uncertain, by a plain
		/// copy with the values it came with, so every hidden field goes back unchanged.
		/// </summary>
		/// <param name="Form">The form.</param>
		private void RestoreHiddenFields(DataForm Form)
		{
			Field[] All = Form.Fields ?? [];
			Field[] Copy = [.. All];
			bool Replaced = false;

			for (int i = 0; i < All.Length; i++)
			{
				if (All[i] is not HiddenField Hidden)
					continue;

				Hidden.Exclude = false;

				FormFieldAction Action = FormSubmitRules.ActionFor(FormFieldRole.Hidden, Hidden.ReadOnly, Hidden.NotSame, Hidden.NotSame,
					false, this.SendMode);

				if (Action != FormFieldAction.RestoreHidden)
					continue;

				string[]? Values = !string.IsNullOrEmpty(Hidden.Var) && this.hiddenOriginals.TryGetValue(Hidden.Var, out string[]? Original)
					? FormSubmitRules.HiddenValues(Original)
					: FormSubmitRules.HiddenValues(Hidden.ValueStrings);

				Copy[i] = new HiddenField(Form, Hidden.Var, Hidden.Label, Hidden.Required, Values, Hidden.Options, Hidden.Description,
					Hidden.DataType, Hidden.ValidationMethod, string.Empty, Hidden.PostBack, false, false);
				Replaced = true;
			}

			if (Replaced)
				Form.Fields = Copy;
		}

		private async Task HandleResultAsync(FormNavigationArgs Args, FormResult Result)
		{
			switch (Result.Kind)
			{
				case FormResultKind.Done:
					await this.CloseAsync(Result.Toast ?? this.header.DoneToast);
					break;

				case FormResultKind.DoneAndReload:
					await this.ShowAppliedAsync(Args, Result);
					break;

				case FormResultKind.NextForm:
					if (Result.NextForm is null)
					{
						await this.CloseAsync(Result.Toast ?? this.header.DoneToast);
						break;
					}

					this.step++;
					if (this.step > Math.Max(Args.MaxSteps, 1))
					{
						await this.CloseAsync(FormTexts.Get(nameof(AppResources.FormTooManySteps)));
						break;
					}

					this.ShowForm(Result.NextForm, null, 0);
					this.ShowResult(Result.BannerTitle, Result.BannerText, Result.BannerTone, Result.OffersRetry, Result.FallbackText,
						Result.FallbackAsync);
					this.ScrollToTopRequested?.Invoke(this, EventArgs.Empty);
					break;

				case FormResultKind.Stay:
				default:
					foreach (FormFieldItem Field in this.fields)
					{
						string? Message = null;
						Result.FieldErrors?.TryGetValue(Field.Var, out Message);
						Field.SetServerError(Message);
					}

					this.ShowResult(Result.BannerTitle, Result.BannerText, Result.BannerTone, Result.OffersRetry, Result.FallbackText,
						Result.FallbackAsync);
					break;
			}
		}

		/// <summary>
		/// After the changes were applied: reads the form again and shows it, or, when it can't be read, keeps the values shown
		/// and clears the changed marks. The banner says the changes were applied, in the result's own words when it has them.
		/// </summary>
		/// <param name="Args">What the page shows and how it sends.</param>
		/// <param name="Result">What came back.</param>
		private async Task ShowAppliedAsync(FormNavigationArgs Args, FormResult Result)
		{
			DataForm? Fresh = null;

			if (Args.ReloadAsync is not null)
			{
				try
				{
					Fresh = await Args.ReloadAsync();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			if (this.closed)
				return;

			if (Fresh is not null)
				this.ShowForm(Fresh, null, this.SelectedTabIndex());
			else
			{
				foreach (FormFieldItem Field in this.fields)
					Field.CommitValues();
			}

			string? Title = Result.BannerTitle;
			string? Text = Result.BannerText;
			FormBannerTone Tone = Result.BannerTone;

			if (string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Text))
			{
				Title = FormTexts.Get(nameof(AppResources.FormAppliedTitle));
				Text = Fresh is not null ? FormTexts.Format(nameof(AppResources.FormAppliedReadBack), this.HeaderTitle) : null;
				Tone = FormBannerTone.Success;
			}

			this.ShowResult(Title, Text, Tone, Result.OffersRetry, Result.FallbackText, Result.FallbackAsync);
		}

		private async Task CloseAsync(string? Toast)
		{
			if (this.closed)
				return;

			this.closed = true;
			await ServiceRef.NavigationService.GoBackAsync();

			if (!string.IsNullOrWhiteSpace(Toast))
				await ServiceRef.ToastService.ShowTextAsync(Toast);
		}

		private static bool SameValues(string[]? First, string[]? Second)
		{
			return !FormChangeRules.IsChanged(First, Second, false);
		}
	}
}
