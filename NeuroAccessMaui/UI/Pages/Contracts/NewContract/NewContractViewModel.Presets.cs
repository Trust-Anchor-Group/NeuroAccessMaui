using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.UI.Pages.Contracts.NewContract.ObjectModel;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using Waher.Content;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// The values a new contract is given before the user sees it: values from a link or from the part of the app that
	/// opened it, and the terms of the payment service the contract is made for.
	/// </summary>
	/// <remarks>
	/// A value that can't be filled in closes the contract with a message that names the field, so the user never reaches
	/// signing with values other than those given, unless they changed a field themselves. Values for parameters that are
	/// worked out, and names the contract doesn't have, are left out and logged.
	/// <para>
	/// One key in the values a contract is opened with is the app's own, unless the contract has a parameter or role of
	/// that name: <c>Role</c> names the role the user signs in. The payment service's terms can't set it, so a service
	/// never chooses who signs. The contract's own settings, such as who can see it and how long it lasts, come from
	/// the template and are changed under Options.
	/// </para>
	/// </remarks>
	public partial class NewContractViewModel
	{
		/// <summary>
		/// The key for the role the user signs in, given by the role's name, such as <c>Role=Buyer</c>.
		/// </summary>
		private const string ownRoleKey = "Role";

		/// <summary>
		/// Puts back the values and limits the parameters had before an offer from the service was filled in.
		/// </summary>
		private readonly List<Action> serviceOfferRestore = [];

		/// <summary>
		/// The offer whose values are filled in now.
		/// </summary>
		private ContractOption? appliedServiceOffer;

		/// <summary>
		/// If the page has closed, so nothing more is shown for it.
		/// </summary>
		private bool hasClosed;

		/// <summary>
		/// Stops waiting for the payment service's terms when the page closes.
		/// </summary>
		private readonly CancellationTokenSource closing = new();

		/// <summary>
		/// If the contract stopped while another page was over it, so it closes when it is shown again.
		/// </summary>
		private bool closeWhenShown;

		/// <summary>
		/// If the contract stopped because a value couldn't be filled in, so it can't be created even before its page has
		/// closed.
		/// </summary>
		private bool isStopped;

		/// <summary>
		/// The service's offers, when it gave more than one to choose from.
		/// </summary>
		public ObservableCollection<ContractOption> ServiceOffers { get; } = [];

		/// <summary>
		/// The offer the user chose, or null before they have chosen one.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsServiceOfferMissing))]
		private ContractOption? selectedServiceOffer;

		/// <summary>
		/// If the contract waits for the payment service's terms.
		/// </summary>
		[ObservableProperty]
		private bool isWaitingForServiceTerms;

		/// <summary>
		/// If the service gave more than one offer, so the user chooses one at the top of the form.
		/// </summary>
		public bool HasServiceOffers => this.ServiceOffers.Count > 1;

		/// <summary>
		/// If the user still has to choose one of the service's offers before going on.
		/// </summary>
		public bool IsServiceOfferMissing => this.HasServiceOffers && this.SelectedServiceOffer is null;

		/// <summary>
		/// Checks that every parameter is filled in and accepted, and that an offer is chosen when the service gave more
		/// than one.
		/// </summary>
		/// <returns>If the parameters let the user go on.</returns>
		private bool AreParametersComplete()
		{
			return !this.isStopped && this.EditableParameters.All(IsParameterComplete) && !this.IsServiceOfferMissing;
		}

		/// <summary>
		/// Fills in the values the contract was opened with. Called on the main thread.
		/// </summary>
		/// <param name="Values">The values by parameter name.</param>
		/// <returns>The labels of the parameters whose value couldn't be filled in.</returns>
		private List<string> ApplyParameterPresets(Dictionary<CaseInsensitiveString, object> Values)
		{
			List<string> Failed = [];

			if (this.Contract is null)
				return Failed;

			foreach (ObservableParameter Parameter in this.Contract.Parameters)
			{
				if (!Values.TryGetValue(Parameter.Parameter.Name, out object? Value))
					continue;

				if (IsReadOnlyParameter(Parameter))
					LogLeftOut(Parameter.Name, "WorkedOut");
				else if (!TryApplyPreset(Parameter, Value))
					Failed.Add(Parameter.Label);
			}

			foreach (CaseInsensitiveString Name in Values.Keys)
			{
				if (this.FindParameter(Name.Value) is null && !this.HasRole(Name.Value) && Name != ownRoleKey)
					LogLeftOut(Name.Value, "Unknown");
			}

			return Failed;
		}

		/// <summary>
		/// Adds the people the contract was opened with to their roles. A link that names a role more than once gives a
		/// person for each, but never more than the role allows. An empty value leaves the role for the user to fill.
		/// Then adds the user to the role named for them, if any.
		/// </summary>
		/// <param name="Values">The values by role name: a legal ID, or several.</param>
		/// <returns>The labels of the roles whose people couldn't be added.</returns>
		private async Task<List<string>> ApplyRolePresetsAsync(Dictionary<CaseInsensitiveString, object> Values)
		{
			List<string> Failed = [];

			if (this.Contract is null)
				return Failed;

			foreach (ObservableRole Role in this.Contract.Roles)
			{
				if (!Values.TryGetValue(Role.Role.Name, out object? Value))
					continue;

				object? Given = ReadGivenValue(Value);
				if (Given is null || Given is string Blank && string.IsNullOrWhiteSpace(Blank))
					continue;

				string[]? Ids = Given switch
				{
					string Id => [Id],
					string[] Several => Several,
					_ => null
				};

				if (Ids is null || Ids.Any(string.IsNullOrWhiteSpace) || Role.Parts.Count + Ids.Length > Role.MaxCount)
				{
					Failed.Add(Role.Label);
					continue;
				}

				foreach (string Id in Ids)
					await Role.AddPart(Id, PresetFromArgs: true);
			}

			if (!await this.TryApplyOwnRolePresetAsync(Values))
				Failed.Add(ServiceRef.Localizer[nameof(AppResources.YourRole)]);

			return Failed;
		}

		/// <summary>
		/// Adds the user to the role the values the contract was opened with name for them, such as the buyer's role when
		/// the user buys credits. The user can't take themselves out of it. An empty value leaves the choice to the user.
		/// </summary>
		/// <param name="Values">The values the contract was opened with.</param>
		/// <returns>If no role was named for the user, or the user is in it.</returns>
		private async Task<bool> TryApplyOwnRolePresetAsync(Dictionary<CaseInsensitiveString, object> Values)
		{
			if (!this.TryGetOwnKeyValue(Values, ownRoleKey, out object? Value) || IsBlank(Value))
				return true;

			string? MyId = ServiceRef.TagProfile.LegalIdentity?.Id;
			ObservableRole? Role = Value is string Name ? this.FindRole(Name) : null;

			if (string.IsNullOrEmpty(MyId) || Role is null)
				return false;

			// Compared exactly, as signing finds the user's roles.
			bool IsIn = Role.Parts.Any(Part => Part.LegalId == MyId);
			if (!IsIn && Role.Parts.Count >= Role.MaxCount)
				return false;

			await Role.AddPart(MyId, PresetFromArgs: true);
			return true;
		}

		/// <summary>
		/// Gets the value given for one of the app's own keys, such as <see cref="ownRoleKey"/>. A parameter or role of the
		/// same name takes the value instead, so the key is then not the app's.
		/// </summary>
		/// <param name="Values">The values the contract was opened with.</param>
		/// <param name="Key">The key.</param>
		/// <param name="Value">The value given, read as a plain value.</param>
		/// <returns>If a value is given for the key, and the key is the app's.</returns>
		private bool TryGetOwnKeyValue(Dictionary<CaseInsensitiveString, object> Values, string Key, out object? Value)
		{
			Value = null;

			if (this.FindParameter(Key) is not null || this.HasRole(Key) || !Values.TryGetValue(Key, out object? Given))
				return false;

			Value = ReadGivenValue(Given);
			return true;
		}

		/// <summary>
		/// Checks if a value is empty, which leaves the choice to the user.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If it is empty.</returns>
		private static bool IsBlank(object? Value)
		{
			return Value is null || Value is string Text && string.IsNullOrWhiteSpace(Text);
		}

		/// <summary>
		/// Fills in one value the contract was opened with.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Value">The value.</param>
		/// <returns>If the parameter holds the value.</returns>
		private static bool TryApplyPreset(ObservableParameter Parameter, object? Value)
		{
			return TryReadGivenValue(Parameter.Parameter, Value, out object? Given) && Parameter.TrySetValue(Given);
		}

		/// <summary>
		/// Asks the payment service for its terms and fills them in, before the steps are shown. One offer is filled in at
		/// once. With more, the user chooses one at the top of the form, and can't go on before they have.
		/// </summary>
		/// <param name="GetTerms">Gets the service's terms.</param>
		/// <returns>If the contract can go on. When it can't, the user has been told why.</returns>
		private async Task<bool> ReceiveServiceTermsAsync(
			Func<CancellationToken, Task<IDictionary<CaseInsensitiveString, object>[]>> GetTerms)
		{
			IDictionary<CaseInsensitiveString, object>[]? Terms;

			await MainThread.InvokeOnMainThreadAsync(() => this.IsWaitingForServiceTerms = true);
			try
			{
				Terms = await GetTerms(this.closing.Token);
			}
			catch (OperationCanceledException) when (this.hasClosed)
			{
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				if (!this.hasClosed)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertContractTermsNotReceivedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertContractTermsNotReceivedBody)],
						SupportDetails: AlertRules.SupportText(Ex));
				}

				return false;
			}
			finally
			{
				await MainThread.InvokeOnMainThreadAsync(() => this.IsWaitingForServiceTerms = false);
			}

			if (this.hasClosed)
				return false;

			IReadOnlyList<IReadOnlyDictionary<string, object?>> Offers =
				ContractPresetRules.RemoveRepeats([.. (Terms ?? []).Select(ToOffer)]);

			if (Offers.Count == 0)
				return true;

			if (Offers.Count == 1)
			{
				List<string> Failed = await MainThread.InvokeOnMainThreadAsync(() => this.ApplyServiceOffer(Offers[0]));
				if (Failed.Count == 0)
					return true;

				await ShowTermsNotFitAsync(Failed);
				return false;
			}

			await MainThread.InvokeOnMainThreadAsync(() => this.OfferServiceChoices(Offers));
			return true;
		}

		/// <summary>
		/// Lists the service's offers for the user to choose from, and keeps what the offers change, so choosing another
		/// offer starts from the same values. Called on the main thread.
		/// </summary>
		/// <param name="Offers">The offers, without repeats.</param>
		private void OfferServiceChoices(IReadOnlyList<IReadOnlyDictionary<string, object?>> Offers)
		{
			HashSet<ObservableParameter> Kept = [];

			foreach (IReadOnlyDictionary<string, object?> Offer in Offers)
			{
				foreach (string Key in Offer.Keys)
				{
					ContractPresetRules.ParseKey(Key, out string Name);
					ObservableParameter? Parameter = this.FindParameter(Name);

					if (Parameter is not null && !IsReadOnlyParameter(Parameter) && Kept.Add(Parameter))
						this.serviceOfferRestore.Add(KeepParameter(Parameter));
				}
			}

			string[] Texts = ContractPresetRules.GetChoiceTexts(Offers, this.IsShownParameter,
				LocalizationManager.Current.CurrentCulture,
				Number => ServiceRef.Localizer[nameof(AppResources.ContractServiceOfferNumbered), Number]);

			for (int i = 0; i < Offers.Count; i++)
				this.ServiceOffers.Add(new ContractOption(Texts[i], Offers[i]));

			this.OnPropertyChanged(nameof(this.HasServiceOffers));
			this.OnPropertyChanged(nameof(this.IsServiceOfferMissing));
		}

		/// <summary>
		/// Fills in the offer the user chose, after putting back what an offer chosen before changed.
		/// </summary>
		/// <param name="value">The offer.</param>
		partial void OnSelectedServiceOfferChanged(ContractOption? value)
		{
			if (value is null || ReferenceEquals(value, this.appliedServiceOffer))
				return;

			_ = this.ChooseServiceOfferAsync(value);
		}

		/// <summary>
		/// Fills in an offer the user chose, and checks the values again. An offer that doesn't fit the contract closes it.
		/// Called on the main thread.
		/// </summary>
		/// <param name="Offer">The offer.</param>
		private async Task ChooseServiceOfferAsync(ContractOption Offer)
		{
			try
			{
				foreach (Action Restore in this.serviceOfferRestore)
					Restore();

				this.appliedServiceOffer = Offer;
				List<string> Failed = this.ApplyServiceOffer(Offer.Option);

				if (Failed.Count > 0)
				{
					await ShowTermsNotFitAsync(Failed);
					await this.CloseAsync();
					return;
				}

				await this.ValidateParametersAsync();
				await this.UpdateCurrentStepValidityAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await this.StopAfterOfferFailedAsync(Ex);
			}
		}

		/// <summary>
		/// Stops the contract when filling in a chosen offer failed part way, so it is never created with part of an offer.
		/// The user is told, and the page closes.
		/// </summary>
		/// <param name="Failure">What went wrong.</param>
		private async Task StopAfterOfferFailedAsync(Exception Failure)
		{
			this.isStopped = true;

			try
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertContractOfferNotFilledTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertContractOfferNotFilledBody)],
					SupportDetails: AlertRules.SupportText(Failure));

				await this.CloseAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Fills in the values and limits of an offer from the service. Called on the main thread. A value or limit given
		/// twice for the same parameter, under names written differently, has no single value and isn't filled in.
		/// </summary>
		/// <param name="Offer">The offer.</param>
		/// <returns>The labels of the parameters a value or limit couldn't be filled in for.</returns>
		private List<string> ApplyServiceOffer(IReadOnlyDictionary<string, object?> Offer)
		{
			List<string> Failed = [];
			HashSet<(ContractOptionKeyKind, ObservableParameter)> Given = [];

			foreach (KeyValuePair<string, object?> Term in Offer)
			{
				ContractOptionKeyKind Kind = ContractPresetRules.ParseKey(Term.Key, out string Name);
				ObservableParameter? Parameter = this.FindParameter(Name);

				if (Parameter is null)
					LogLeftOut(Term.Key, "Unknown");
				else if (IsReadOnlyParameter(Parameter))
					LogLeftOut(Term.Key, "WorkedOut");
				else if (!Given.Add((Kind, Parameter)) || !TryApplyTerm(Parameter, Kind, Term.Value))
				{
					if (!Failed.Contains(Parameter.Label))
						Failed.Add(Parameter.Label);
				}
			}

			return Failed;
		}

		/// <summary>
		/// Fills in one value or limit from the service's terms.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Kind">What the term sets.</param>
		/// <param name="Value">The value.</param>
		/// <returns>If the parameter took the value or limit.</returns>
		private static bool TryApplyTerm(ObservableParameter Parameter, ContractOptionKeyKind Kind, object? Value)
		{
			if (!TryReadGivenValue(Parameter.Parameter, Value, out object? Given))
				return false;

			if (Kind == ContractOptionKeyKind.Value)
				return Parameter.TrySetValue(Given);

			// An empty limit has no meaning.
			if (Given is null)
				return false;

			try
			{
				if (Kind == ContractOptionKeyKind.Minimum)
					Parameter.Parameter.SetMinValue(Given, true);
				else
					Parameter.Parameter.SetMaxValue(Given, true);

				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Reads a value given for the contract as a plain value: text that is compared without regard to letter case,
		/// such as a currency, is given as its text.
		/// </summary>
		/// <param name="Value">The value as given.</param>
		/// <returns>The value to fill in.</returns>
		private static object? ReadGivenValue(object? Value)
		{
			return Value is CaseInsensitiveString Text ? Text.Value : Value;
		}

		/// <summary>
		/// Checks that a value given for the contract is a single value a parameter can take: a plain value, or a period
		/// as the payment service gives it.
		/// </summary>
		/// <param name="Value">The value, read with <see cref="ReadGivenValue"/>.</param>
		/// <returns>If the value can be filled in.</returns>
		private static bool IsUsableValue(object? Value)
		{
			return Value is Duration || ContractPresetRules.IsPlainValue(Value);
		}

		/// <summary>
		/// Reads a value or limit given for the contract as one the parameter takes. Empty text leaves the field empty. A
		/// file can't be given this way, and a name given more than once has no single value.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Value">The value as given.</param>
		/// <param name="Given">The value to fill in, or null for none.</param>
		/// <returns>If the value can be filled in.</returns>
		private static bool TryReadGivenValue(Parameter Parameter, object? Value, out object? Given)
		{
			Given = ReadGivenValue(Value);

			if (Parameter is AttachmentParameter || !IsUsableValue(Given))
				return false;

			if (Given is not string Text)
				return true;

			if (Text.Length == 0)
			{
				Given = null;
				return true;
			}

			Given = ReadText(Parameter, Text);
			return Given is not null;
		}

		/// <summary>
		/// Reads text given for a parameter as the parameter's own type. Numbers, dates and times must be written the same
		/// way in every region, with a point for decimals, so the same link or terms never give different values on
		/// different phones. Text that doesn't read as a whole is refused, never cut short.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Text">The text, not empty.</param>
		/// <returns>The value, or null if the text doesn't read as one.</returns>
		private static object? ReadText(Parameter Parameter, string Text)
		{
			return Parameter switch
			{
				NumericalParameter => ContractPresetRules.TryParseLinkNumber(Text, out decimal Number) ? (object)Number : null,
				DateParameter => ContractPresetRules.TryParseMoment(Text, true, out DateTime Date) ? (object)Date : null,
				DateTimeParameter => ContractPresetRules.TryParseMoment(Text, false, out DateTime Moment) ? (object)Moment : null,
				TimeParameter => ContractPresetRules.TryParseTime(Text, out TimeSpan Time) ? (object)Time : null,
				DurationParameter => Duration.TryParse(Text, out Duration Length) ? (object)Length : null,
				_ => Text
			};
		}

		/// <summary>
		/// Keeps a parameter's value and limits, to put them back when the user chooses another offer.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>Puts the value and limits back.</returns>
		private static Action KeepParameter(ObservableParameter Parameter)
		{
			object? Value = Parameter.Value;
			Action RestoreLimits = KeepLimits(Parameter.Parameter);

			return () =>
			{
				RestoreLimits();

				if (!Parameter.TrySetValue(Value))
					LogLeftOut(Parameter.Name, "NotRestored");
			};
		}

		/// <summary>
		/// Keeps the lowest and highest value a parameter allows.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>Puts the limits back.</returns>
		private static Action KeepLimits(Parameter Parameter)
		{
			switch (Parameter)
			{
				case NumericalParameter Numerical:
					return KeepRange(Numerical);
				case DateParameter Date:
					return KeepRange(Date);
				case DateTimeParameter Moment:
					return KeepRange(Moment);
				case TimeParameter Time:
					return KeepRange(Time);
				case DurationParameter Length:
					return KeepRange(Length);
				case StringParameter Text:
					string Min = Text.Min;
					string Max = Text.Max;
					bool MinIncluded = Text.MinIncluded;
					bool MaxIncluded = Text.MaxIncluded;
					return () =>
					{
						Text.Min = Min;
						Text.Max = Max;
						Text.MinIncluded = MinIncluded;
						Text.MaxIncluded = MaxIncluded;
					};
				default:
					return () => { };
			}
		}

		/// <summary>
		/// Keeps the lowest and highest value a parameter with a range allows.
		/// </summary>
		/// <typeparam name="T">The type of the parameter's value.</typeparam>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>Puts the limits back.</returns>
		private static Action KeepRange<T>(RangeParameter<T> Parameter)
			where T : struct, IComparable<T>
		{
			T? Min = Parameter.Min;
			T? Max = Parameter.Max;
			bool MinIncluded = Parameter.MinIncluded;
			bool MaxIncluded = Parameter.MaxIncluded;

			return () =>
			{
				Parameter.Min = Min;
				Parameter.Max = Max;
				Parameter.MinIncluded = MinIncluded;
				Parameter.MaxIncluded = MaxIncluded;
			};
		}

		/// <summary>
		/// Closes the contract page after the contract stopped. When another page has opened over it meanwhile, that page
		/// is left alone, and the contract page closes when it is shown again.
		/// </summary>
		private async Task CloseAsync()
		{
			this.isStopped = true;

			if (this.hasClosed)
				return;

			if (this.IsOnTop())
				await base.GoBack();
			else
				this.closeWhenShown = true;
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.closeWhenShown && !this.hasClosed && this.IsOnTop())
			{
				this.closeWhenShown = false;
				await base.GoBack();
			}
		}

		/// <summary>
		/// Checks that the contract page is the page shown on top.
		/// </summary>
		/// <returns>If it is.</returns>
		private bool IsOnTop()
		{
			return ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this);
		}

		/// <summary>
		/// Finds a parameter of the contract by name, without regard to letter case, compared the way the contract compares
		/// names, as for the values from a link.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>The parameter, or null if the contract has none by that name.</returns>
		private ObservableParameter? FindParameter(string Name)
		{
			CaseInsensitiveString Key = new(Name);
			return this.Contract?.Parameters.FirstOrDefault(Parameter => Key == Parameter.Parameter.Name);
		}

		/// <summary>
		/// Finds a role of the contract by name, compared the way the contract compares names. A name two roles share
		/// isn't found, since it doesn't say which of them is meant.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>The role, or null if the contract has no single role by that name.</returns>
		private ObservableRole? FindRole(string Name)
		{
			CaseInsensitiveString Key = new(Name);
			ObservableRole[] Found = this.Contract?.Roles.Where(Role => Key == Role.Role.Name).ToArray() ?? [];
			return Found.Length == 1 ? Found[0] : null;
		}

		/// <summary>
		/// Checks if the contract has a role by a name, compared the way the contract compares names.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>If it has.</returns>
		private bool HasRole(string Name)
		{
			CaseInsensitiveString Key = new(Name);
			return this.Contract?.Roles.Any(Role => Key == Role.Role.Name) ?? false;
		}

		/// <summary>
		/// Checks if a parameter, by name, is one the user sees in the form.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>If the user sees it.</returns>
		private bool IsShownParameter(string Name)
		{
			CaseInsensitiveString Key = new(Name);
			return this.InputParameters.Any(Parameter => Key == Parameter.Name);
		}

		/// <summary>
		/// Tells the user that values given for the contract couldn't be filled in, and that it was closed.
		/// </summary>
		/// <param name="Labels">The labels of the fields.</param>
		private static Task ShowValuesNotFitAsync(List<string> Labels)
		{
			return ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertContractValuesNotFitTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContractValuesNotFitBody), string.Join(", ", Labels.Distinct())]);
		}

		/// <summary>
		/// Tells the user that the service's terms couldn't be filled in, and that the contract was closed.
		/// </summary>
		/// <param name="Labels">The labels of the fields.</param>
		private static Task ShowTermsNotFitAsync(List<string> Labels)
		{
			return ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertContractTermsNotFitTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContractTermsNotFitBody), string.Join(", ", Labels.Distinct())]);
		}

		/// <summary>
		/// Tells the user to choose one of the service's offers before going on.
		/// </summary>
		private static Task ShowServiceOfferMissingAsync()
		{
			return ServiceRef.AlertService.ShowNoticeAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertContractOfferMissingTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContractOfferMissingBody)]);
		}

		/// <summary>
		/// Reads an offer from the service's terms, with keys compared without regard to letter case.
		/// </summary>
		/// <param name="Option">The offer.</param>
		/// <returns>The offer's values by key.</returns>
		private static IReadOnlyDictionary<string, object?> ToOffer(IDictionary<CaseInsensitiveString, object> Option)
		{
			Dictionary<string, object?> Result = new(StringComparer.OrdinalIgnoreCase);

			// Keys the contract tells apart but this comparison doesn't have no single value: both are kept, and refused.
			foreach (KeyValuePair<CaseInsensitiveString, object> Term in Option)
			{
				if (Term.Key?.Value is not string Key)
					continue;

				Result[Key] = Result.TryGetValue(Key, out object? Earlier)
					? new[] { ContractPresetRules.InvariantText(Earlier), ContractPresetRules.InvariantText(Term.Value) }
					: Term.Value;
			}

			return Result;
		}

		/// <summary>
		/// Logs a value given for the contract that was left out, by name only, since the value may be personal.
		/// </summary>
		/// <param name="Name">The name or key of the value.</param>
		/// <param name="Reason">Why it was left out.</param>
		private static void LogLeftOut(string Name, string Reason)
		{
			ServiceRef.LogService.LogWarning("Contract value left out.",
				new KeyValuePair<string, object?>("Name", Name),
				new KeyValuePair<string, object?>("Reason", Reason));
		}
	}
}
