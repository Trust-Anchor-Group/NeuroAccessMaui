using System.Diagnostics;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Wallet.Tokens;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.HumanReadable;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// Reading the contract while it is created: its text with the values filled in so far, opened over the step the user
	/// is on, and the template's own sentences under each value on the Fill in step.
	/// </summary>
	public partial class NewContractViewModel
	{
		/// <summary>
		/// How long <see cref="WaitForStepShownAsync"/> waits for the step at most.
		/// </summary>
		private static readonly TimeSpan stepShownTimeout = TimeSpan.FromSeconds(2);

		/// <summary>
		/// Completes when the step <see cref="WaitForStepShownAsync"/> waits for is shown and done moving in, or null when
		/// nothing waits.
		/// </summary>
		private TaskCompletionSource<bool>? stepShown;

		/// <summary>
		/// The key of the step <see cref="stepShown"/> waits for.
		/// </summary>
		private string? stepShownKey;

		/// <summary>
		/// The sentences of the template's text that use parameters, found once when the page opens.
		/// </summary>
		private ContractSentenceIndex sentenceIndex = ContractSentenceIndex.Empty;

		/// <summary>
		/// The label a blank shows for each parameter, by the parameter's name.
		/// </summary>
		private Dictionary<string, string> blankLabels = new(StringComparer.Ordinal);

		/// <summary>
		/// The labels of values the text takes from contracts this one refers to, such as "Ref.Price", by the name the text
		/// uses, with the ID of the contract the label was read from. Found once that contract is loaded.
		/// </summary>
		private readonly Dictionary<string, (string ContractId, string Label)> referenceLabels = new(StringComparer.Ordinal);

		/// <summary>
		/// If the contract's text is shown over the step it was opened from.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsWizardBar))]
		[NotifyPropertyChangedFor(nameof(CanReadContract))]
		private bool isReading;

		/// <summary>
		/// If the contract's text is being made, so a spinner shows in its place.
		/// </summary>
		[ObservableProperty]
		private bool isMakingReading;

		/// <summary>
		/// How many of the values the contract's text uses have nothing filled in yet, each counted once.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasBlanksLeft))]
		[NotifyPropertyChangedFor(nameof(BlanksLeftText))]
		[NotifyPropertyChangedFor(nameof(ReadingSubtitle))]
		private int blanksLeft;

		/// <summary>
		/// If the contract's text still has blanks, so the row that leads back to them on Fill in is shown.
		/// </summary>
		public bool HasBlanksLeft => this.BlanksLeft > 0;

		/// <summary>
		/// How many details the contract's text still lacks, such as "2 details not filled in yet".
		/// </summary>
		public string BlanksLeftText => this.BlanksLeft == 1
			? ServiceRef.Localizer[nameof(AppResources.ContractDetailNotFilled)]
			: ServiceRef.Localizer[nameof(AppResources.ContractDetailsNotFilled), this.BlanksLeft];

		/// <summary>
		/// What the contract's text is shown with, under the template's name: what is filled in so far, or everything.
		/// </summary>
		public string ReadingSubtitle => this.HasBlanksLeft
			? ServiceRef.Localizer[nameof(AppResources.ContractReadSoFar)]
			: ServiceRef.Localizer[nameof(AppResources.ContractReadAllFilled)];

		/// <summary>
		/// The button that closes the contract's text, named after the step it goes back to, such as "Back to fill in".
		/// </summary>
		public string ReadingBackText => this.CurrentState switch
		{
			nameof(NewContractStep.Parameters) => ServiceRef.Localizer[nameof(AppResources.ContractBackToFill)],
			nameof(NewContractStep.Roles) => ServiceRef.Localizer[nameof(AppResources.ContractBackToWhoSigns)],
			_ => ServiceRef.Localizer[nameof(AppResources.ContractBackToCheck)]
		};

		/// <summary>
		/// If the template has a text to read.
		/// </summary>
		public bool HasContractText => this.Contract?.Contract.ForHumans is { Length: > 0 };

		/// <summary>
		/// If "Read the contract" is offered: on each step, when the template has a text.
		/// </summary>
		public bool CanReadContract => this.ShowsWizardBar && this.HasContractText;

		/// <summary>
		/// Opens the contract's text with the values filled in so far, over the step the user is on. The step stays as it is
		/// underneath, so closing the text shows it again as the user left it.
		/// </summary>
		[RelayCommand]
		private async Task GoToPreviewAsync()
		{
			if (this.Contract is null || this.IsReading)
				return;

			try
			{
				ServiceRef.PlatformSpecific.HideKeyboard();

				this.HumanReadableText = null;
				this.BlanksLeft = this.CountBlanksLeft();
				this.IsMakingReading = true;
				this.IsReading = true;
				this.OnPropertyChanged(nameof(this.ReadingBackText));
				this.OnPropertyChanged(nameof(this.TemplateName));

				// What was typed last is checked first, so calculated values are worked out before the text is made.
				await this.FlushValidationAsync();

				MarkdownModel? Text = await this.MakeReadingTextAsync();

				this.BlanksLeft = this.CountBlanksLeft();
				this.HumanReadableText = Text;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.IsMakingReading = false;
			}
		}

		/// <summary>
		/// Closes the contract's text and shows the step it was opened from, as the user left it.
		/// </summary>
		[RelayCommand]
		private void CloseReading()
		{
			this.IsReading = false;
		}

		/// <summary>
		/// Closes the contract's text and goes back to the Fill in step, scrolled to the first field the text shows as not
		/// filled in yet, picked by <see cref="ContractFillRules.FindFirstMissing"/>.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task FillInMissingAsync()
		{
			StepDescriptor? FillStep = this.Steps.FirstOrDefault(Step => Step.Key == nameof(NewContractStep.Parameters));

			this.CloseReading();

			if (FillStep is null)
				return;

			try
			{
				if (this.CurrentStep != FillStep)
				{
					this.CurrentStep = FillStep;
					await this.WaitForStepShownAsync(NewContractStep.Parameters);
				}

				HashSet<string> TextNames = new(this.sentenceIndex.ReferencedNames, StringComparer.Ordinal);
				int Target = ContractFillRules.FindFirstMissing(GetFieldStates(this.InputParameters), TextNames);

				if (Target >= 0)
					this.ShowParameter(this.InputParameters[Target]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Waits until a step is shown and done moving in, for a couple of seconds at most. Called on the main thread, after
		/// the step was chosen.
		/// </summary>
		/// <param name="Step">The step.</param>
		private async Task WaitForStepShownAsync(NewContractStep Step)
		{
			string Key = Step.ToString();

			if (this.CurrentState == Key && this.CanStateChange)
				return;

			TaskCompletionSource<bool> Shown = new(TaskCreationOptions.RunContinuationsAsynchronously);
			this.stepShownKey = Key;
			this.stepShown = Shown;

			try
			{
				await Task.WhenAny(Shown.Task, Task.Delay(stepShownTimeout));
			}
			finally
			{
				if (this.stepShown == Shown)
				{
					this.stepShown = null;
					this.stepShownKey = null;
				}
			}
		}

		/// <summary>
		/// Completes the wait for a step once the step container shows it and its animation is done.
		/// </summary>
		private void CompleteStepShown()
		{
			if (this.stepShown is not null && this.CurrentState == this.stepShownKey && this.CanStateChange)
				this.stepShown.TrySetResult(true);
		}

		/// <summary>
		/// Checks if the step a wait is for is shown now.
		/// </summary>
		partial void OnCurrentStateChanged(string? oldValue, string newValue)
		{
			this.CompleteStepShown();
		}

		/// <summary>
		/// Checks if the step a wait is for is done moving in now.
		/// </summary>
		partial void OnCanStateChangeChanged(bool value)
		{
			this.CompleteStepShown();
		}

		/// <summary>
		/// Makes the contract's text with the values filled in so far, in the phone's language. Called on the main thread.
		/// </summary>
		/// <returns>The text, or null when the contract has none.</returns>
		private async Task<MarkdownModel?> MakeReadingTextAsync()
		{
			if (this.Contract is null)
				return null;

			Contract Template = this.Contract.Contract;
			HumanReadableText? Text = Template.Select(Template.ForHumans, Template.DeviceLanguage());
			if (Text is null)
				return null;

			// Encrypted and transient values, and values from signers' IDs, get their own marks in the text.
			(HumanReadableText Marked, MarkdownBuildOptions Options) = await Template.MarkDetailsAsync(Text, true);
			string Markdown = await WriteMarkdownAsync(Template, Marked);

			// The values are in the Markdown now, so the rest doesn't read the form.
			Waher.Content.Markdown.MarkdownDocument Doc = await Waher.Content.Markdown.MarkdownDocument.CreateAsync(Markdown);
			return await MarkdownModel.FromDocumentAsync(Doc, Options);
		}

		/// <summary>
		/// Writes the contract's text as Markdown with the values filled in so far. A text the user has emptied shows as a
		/// blank, as a value nobody has entered does: it is taken out only while the values are read into the text, and put
		/// back right after, on the same thread, where nothing was typed meanwhile. So the form keeps what it holds.
		/// </summary>
		/// <param name="Template">The contract being created.</param>
		/// <param name="Text">Its text in the phone's language.</param>
		/// <returns>The text as Markdown.</returns>
		private static async Task<string> WriteMarkdownAsync(Contract Template, HumanReadableText Text)
		{
			List<Parameter> Emptied = [];

			foreach (Parameter Param in Template.Parameters ?? Array.Empty<Parameter>())
			{
				// A value from a signer's ID is left alone: setting it also clears what protects it.
				if (Param is not RoleParameter && Param.ObjectValue is not null && string.IsNullOrEmpty(Param.StringValue))
				{
					Param.StringValue = null;
					Emptied.Add(Param);
				}
			}

			try
			{
				return await Text.GenerateMarkdown(Template);
			}
			finally
			{
				foreach (Parameter Param in Emptied)
				{
					// A value typed meanwhile is kept.
					if (Param.ObjectValue is null)
						Param.StringValue = string.Empty;
				}
			}
		}

		/// <summary>
		/// Finds the sentences of the template's text that use parameters, in the language the text is read in, and the
		/// label each parameter shows as a blank. Done once, when the page opens.
		/// </summary>
		private void BuildSentenceIndex()
		{
			if (this.Contract is null)
				return;

			Stopwatch Watch = Stopwatch.StartNew();
			Contract Template = this.Contract.Contract;

			try
			{
				HumanReadableText? Text = Template.Select(Template.ForHumans, Template.DeviceLanguage());
				string? Xml = null;

				if (Text is not null)
				{
					StringBuilder Output = new();
					Text.Serialize(Output);
					Xml = Output.ToString();
				}

				this.sentenceIndex = ContractSentenceIndex.Parse(Xml);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.sentenceIndex = ContractSentenceIndex.Empty;
			}

			Dictionary<string, string> Labels = new(StringComparer.Ordinal);
			foreach (ObservableParameter Parameter in this.Contract.Parameters)
				Labels[Parameter.Name] = Parameter.Label;

			this.blankLabels = Labels;

			Watch.Stop();
			ServiceRef.LogService.LogDebug("ContractSentencesFound",
				new KeyValuePair<string, object?>("Sentences", this.sentenceIndex.SentenceCount),
				new KeyValuePair<string, object?>("Milliseconds", Watch.Elapsed.TotalMilliseconds));
		}

		/// <summary>
		/// Fills in the sentences under each value on the Fill in step with the values entered so far. The sentences were
		/// found when the page opened, so this only puts in the values, and a block that shows the same as before is left as
		/// it is. Called on the main thread after each check of the values.
		/// </summary>
		private void RefillContractPassages()
		{
			if (!this.sentenceIndex.HasSentences)
				return;

			try
			{
				Stopwatch Watch = Stopwatch.StartNew();
				Dictionary<string, string> Values = this.GetSentenceValues();
				string OnePlace = ServiceRef.Localizer[nameof(AppResources.ContractInTheContract)];
				int Changed = 0;

				foreach (ObservableParameter Parameter in this.InputParameters)
				{
					IReadOnlyList<ContractSentence> Sentences = this.sentenceIndex.GetSentences(Parameter.Name);
					if (Sentences.Count == 0)
						continue;

					string Heading = Sentences.Count == 1
						? OnePlace
						: ServiceRef.Localizer[nameof(AppResources.ContractInTheContractPlaces), Sentences.Count];

					ContractPassage Passage = ContractPassage.Fill(Heading, Sentences, Name => Values.GetValueOrDefault(Name),
						this.GetBlankLabel, SpeakBlank);

					if (!Passage.Equals(Parameter.InContract))
					{
						Parameter.InContract = Passage;
						Changed++;
					}
				}

				Watch.Stop();
				ServiceRef.LogService.LogDebug("ContractSentencesFilled",
					new KeyValuePair<string, object?>("Parameters", this.InputParameters.Count),
					new KeyValuePair<string, object?>("Changed", Changed),
					new KeyValuePair<string, object?>("Milliseconds", Watch.Elapsed.TotalMilliseconds));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Counts the values the contract's text uses that the user can still fill in on these steps. Values from signers'
		/// IDs, files and values from other contracts aren't counted, since nothing the user does here fills them in.
		/// </summary>
		/// <returns>How many blanks are left for the user.</returns>
		private int CountBlanksLeft()
		{
			if (this.Contract is null)
				return 0;

			Dictionary<string, ObservableParameter> ByName = new(StringComparer.Ordinal);
			foreach (ObservableParameter Parameter in this.Contract.Parameters)
				ByName[Parameter.Name] = Parameter;

			// A name that isn't one of this contract's values, such as "Ref.Price", is a value from another contract.
			return this.sentenceIndex.CountBlanks(Name => ByName.TryGetValue(Name, out ObservableParameter? Parameter) &&
				IsBlankToFill(Parameter));
		}

		/// <summary>
		/// Checks if a value is a blank the user can still fill in on these steps, counted as the contract's text shows it,
		/// by <see cref="ContractFillRules.IsBlankToFill"/>.
		/// </summary>
		/// <param name="Parameter">The value.</param>
		/// <returns>If it is a blank the user can fill in.</returns>
		private static bool IsBlankToFill(ObservableParameter Parameter)
		{
			return ContractFillRules.IsBlankToFill(Parameter.Parameter is RoleParameter,
				Parameter.Parameter is ContractReferenceParameter { Labels.Length: > 0 }, Parameter.SentenceValue);
		}

		/// <summary>
		/// Finds the labels of the values the text takes from contracts this one refers to, such as "Ref.Price", once those
		/// contracts are loaded, which happens when the values are checked. The label is the value's own, as its contract
		/// describes it. A label already found in the same contract isn't looked up again.
		/// </summary>
		/// <returns>The labels found, by the name the text uses, with the ID of the contract they come from.</returns>
		private async Task<List<(string Name, string ContractId, string Label)>> FindReferenceLabelsAsync()
		{
			List<(string Name, string ContractId, string Label)> Found = [];

			if (this.Contract is null)
				return Found;

			Contract Template = this.Contract.Contract;

			foreach (string Name in this.sentenceIndex.ReferencedNames)
			{
				if (this.blankLabels.ContainsKey(Name) ||
					!ContractSentenceIndex.TrySplitReference(Name, out string ReferenceName, out string InnerName) ||
					!Template.TryGetParameter(ReferenceName, out Parameter Outer) ||
					Outer is not ContractReferenceParameter { Reference: Contract Referenced } ||
					!Referenced.TryGetParameter(InnerName, out Parameter Inner))
				{
					continue;
				}

				if (this.referenceLabels.TryGetValue(Name, out (string ContractId, string Label) Known) &&
					Known.ContractId == Referenced.ContractId)
				{
					continue;
				}

				try
				{
					string? Description = await Referenced.ToPlainText(Inner.Descriptions, Referenced.DeviceLanguage());
					Found.Add((Name, Referenced.ContractId, ObservableParameter.LabelOf(Description, Inner.Guide, Inner.Name)));
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			return Found;
		}

		/// <summary>
		/// Keeps the labels found for values from other contracts, for the blanks that show them. Called on the main thread.
		/// </summary>
		/// <param name="Found">The labels found.</param>
		private void KeepReferenceLabels(List<(string Name, string ContractId, string Label)> Found)
		{
			foreach ((string Name, string ContractId, string Label) Item in Found)
				this.referenceLabels[Item.Name] = (Item.ContractId, Item.Label);
		}

		/// <summary>
		/// Gets each parameter's value as the contract's sentences show it, by the parameter's name. A parameter without a
		/// value has an empty string.
		/// </summary>
		/// <returns>The values.</returns>
		private Dictionary<string, string> GetSentenceValues()
		{
			Dictionary<string, string> Values = new(StringComparer.Ordinal);

			if (this.Contract is not null)
			{
				Parameter? Currency = ParameterUnit.FindCurrency(this.Contract.Contract);
				foreach (ObservableParameter Parameter in this.Contract.Parameters)
				{
					string Text = Parameter.SentenceValue;
					if (Text.Length > 0 && Parameter is ObservableCalcParameter { Value: decimal Amount } &&
						Currency?.StringValue is { Length: 3 })
					{
						Text = ContractPassage.ShortAmount(Amount, Parameter.Name, Currency.Name,
							this.sentenceIndex.GetSentences(Parameter.Name), CultureInfo.CurrentCulture) ?? Text;
					}

					Values[Parameter.Name] = Text;
				}
			}

			return Values;
		}

		/// <summary>
		/// Gets the label a blank shows for a parameter: the label its field has. A value from another contract, such as
		/// "Ref.Price", shows that value's own label once its contract is loaded, and until then its last name in words, such
		/// as "Price", never the name with points.
		/// </summary>
		/// <param name="Name">The parameter's name, as the text uses it.</param>
		/// <returns>The label.</returns>
		private string GetBlankLabel(string Name)
		{
			if (this.blankLabels.TryGetValue(Name, out string? Label))
				return Label;

			if (this.referenceLabels.TryGetValue(Name, out (string ContractId, string Label) Found))
				return Found.Label;

			return TokenText.ToWords(ContractSentenceIndex.LastNamePart(Name));
		}

		/// <summary>
		/// Gets what screen readers say for a blank.
		/// </summary>
		/// <param name="Label">The blank's label.</param>
		/// <returns>The spoken text, such as "(Price, not filled in)".</returns>
		private static string SpeakBlank(string Label)
		{
			return ServiceRef.Localizer[nameof(AppResources.ContractBlankSpoken), Label];
		}
	}
}
