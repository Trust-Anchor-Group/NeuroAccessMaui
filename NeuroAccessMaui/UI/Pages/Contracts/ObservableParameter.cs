using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Converters;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;
using NeuroAccessMaui.UI.Popups.Files;
using NeuroAccessMaui.UI.Popups.Geo;
using Waher.Content;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Runtime.Geo;

namespace NeuroAccessMaui.UI.Pages.Contracts.ObjectModel
{
	/// <summary>
	/// An observable object that wraps a <see cref="Waher.Networking.XMPP.Contracts.Parameter"/> object.
	/// This allows for easier binding in the UI. Must be instantiated with <see cref="CreateAsync"/>.
	/// </summary>
	public partial class ObservableParameter : ObservableObject
	{
		#region Constructor
		protected ObservableParameter(Parameter parameter)
		{
			this.Parameter = parameter;
			this.value = parameter.ObjectValue;
		}
		#endregion

		#region Initialization
		/// <summary>
		/// Applies a non-null initial editor value while preserving protected parameter data.
		/// </summary>
		/// <param name="Value">The initial value or editor default.</param>
		protected void InitializeValue(object? Value)
		{
			if (Value is not null && this.Parameter.ProtectedValue is null)
				this.Value = Value;
		}

		/// <summary>
		/// Initializes the parameter in regards to a contract.
		/// </summary>
		private async Task InitializeAsync(Contract contract)
		{
			try
			{
				string UntrimmedDescription = await contract.ToPlainText(this.Parameter.Descriptions, contract.DeviceLanguage());
				this.Description = UntrimmedDescription.Trim();
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
			}
		}

		/// <summary>
		///  Creates a new instance of <see cref="ObservableParameter"/> based on the type of the parameter.
		/// </summary>
		/// <param name="parameter">The parameter object to wrap</param>
		/// <param name="contract">The contract of which the parameter is part of</param>
		/// <returns></returns>
		public static async Task<ObservableParameter> CreateAsync(Parameter parameter, Contract contract)
		{
			ObservableParameter ParameterInfo = Wrap(parameter);

			await ParameterInfo.InitializeAsync(contract);

			if(ParameterInfo.Parameter is RoleParameter RP)
			{
				if(RP.Value is not null && RP.Value is string RoleValue && string.IsNullOrEmpty(RoleValue))
				{
					RP.SetValue(null);
				}

				// A file from a signer's ID names its signer and the day they signed when it is opened.
				if (ParameterInfo is ObservableRoleParameter RoleInfo)
					RoleInfo.SourceContract = contract;
			}
			else if (ParameterInfo.Parameter is CalcParameter CP)
			{
				if (string.IsNullOrEmpty(CP.StringValue))
					CP.SetValue(null);
			}
			if (ParameterInfo is ObservableNumericalParameter Numerical)
				Numerical.FindUnit(contract);
			else if (ParameterInfo is ObservableCalcParameter Calc)
				Calc.FindUnit(contract);

			return ParameterInfo;
		}

		/// <summary>
		/// Creates a new instance of <see cref="ObservableParameter"/> for a parameter that isn't part of a contract, such
		/// as a parameter of a token's note command. The label is the parameter's description in the user's language,
		/// without the colon desktop clients put at the end. When it has none, the label is the parameter's guide, or its
		/// name.
		/// </summary>
		/// <param name="parameter">The parameter object to wrap</param>
		/// <returns>The wrapped parameter.</returns>
		public static async Task<ObservableParameter> CreateAsync(Parameter parameter)
		{
			ObservableParameter ParameterInfo = Wrap(parameter);

			if (parameter.Descriptions is not null && parameter.Descriptions.Length > 0)
			{
				try
				{
					// There is no contract, so the description is rendered with an empty one.
					string? UntrimmedDescription = await new Contract().ToPlainText(parameter.Descriptions,
						CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

					ParameterInfo.Description = (UntrimmedDescription ?? string.Empty).Trim().TrimEnd(':').TrimEnd();
				}
				catch (Exception E)
				{
					ServiceRef.LogService.LogException(E);
				}
			}

			return ParameterInfo;
		}

		/// <summary>
		/// Wraps a parameter in the observable type that matches its type.
		/// </summary>
		/// <param name="parameter">The parameter object to wrap</param>
		/// <returns>The wrapped parameter.</returns>
		private static ObservableParameter Wrap(Parameter parameter)
		{
			return parameter switch
			{
				BooleanParameter BooleanParameter => new ObservableBooleanParameter(BooleanParameter),
				DateParameter DateParameter => new ObservableDateParameter(DateParameter),
				DateTimeParameter DateTimeParameter => new ObservableDateTimeParameter(DateTimeParameter),
				NumericalParameter NumericalParameter => new ObservableNumericalParameter(NumericalParameter),
				StringParameter StringParameter => new ObservableStringParameter(StringParameter),
				TimeParameter TimeParameter => new ObservableTimeParameter(TimeParameter),
				DurationParameter DurationParameter => new ObservableDurationParameter(DurationParameter),
				RoleParameter RoleParameter => new ObservableRoleParameter(RoleParameter),
				CalcParameter CalcParameter => new ObservableCalcParameter(CalcParameter),
				ContractReferenceParameter ContractReferenceParameter => new ObservableContractReferenceParameter(ContractReferenceParameter),
				GeoParameter GeoParameter => new ObservableGeoParameter(GeoParameter),
				AttachmentParameter AttachmentParameter => new ObservableAttachmentParameter(AttachmentParameter),
				_ => new ObservableParameter(parameter)
			};
		}
		#endregion

		#region Properties
		/// <summary>
		/// The wrapped parameter object
		/// </summary>
		public Parameter Parameter { get; private set; }

		/// <summary>
		/// The name of the parameter
		/// </summary>
		public string Name => this.Parameter.Name;

		/// <summary>
		/// The Guide of the parameter
		/// </summary>
		public string Guide => string.IsNullOrEmpty(this.Parameter.Guide) ? this.Name : this.Parameter.Guide;

		/// <summary>
		/// The longest description used as a label. A longer one is replaced by the parameter's guide, when that reads like
		/// a label, and is shown behind an info mark instead.
		/// </summary>
		private const int maxLabelLength = 40;

		/// <summary>
		/// The text shown for the parameter: its description without the full stop, or its guide when the description is
		/// long, or its name in words.
		/// </summary>
		public string Label => LabelOf(this.Description, this.Parameter.Guide, this.Name);

		/// <summary>
		/// Gets the text shown for a parameter: its description without the full stop, or its guide when the description is
		/// long, or its name in words. Also used for a parameter of another contract, which has no field here.
		/// </summary>
		/// <param name="Description">The parameter's description, in the user's language, or null.</param>
		/// <param name="Guide">The parameter's guide, or null.</param>
		/// <param name="Name">The parameter's name.</param>
		/// <returns>The label.</returns>
		public static string LabelOf(string? Description, string? Guide, string Name)
		{
			string Text = TrimSentence(Description);
			string? ShortLabel = GetGuideLabel(Guide);

			if (Text.Length > maxLabelLength && ShortLabel is not null)
				return ShortLabel;

			if (Text.Length > 0)
				return Text;

			return ShortLabel ?? Services.Wallet.Tokens.TokenText.ToWords(Name);
		}

		/// <summary>
		/// If the description is longer than the label, so it is shown behind an info mark.
		/// </summary>
		public bool HasLongDescription => !string.IsNullOrEmpty(this.Description) && this.Label != TrimSentence(this.Description);

		/// <summary>
		/// Shows the parameter's whole description.
		/// </summary>
		[RelayCommand]
		private Task ShowDescriptionAsync()
		{
			return ServiceRef.AlertService.ShowNoticeAsync(this.Label, this.Description);
		}

		/// <summary>
		/// Removes the full stop and spaces at the end of a sentence, so it can be used as a label.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The text without the full stop.</returns>
		private static string TrimSentence(string? Text)
		{
			return (Text ?? string.Empty).Trim().TrimEnd('.', ':').TrimEnd();
		}

		/// <summary>
		/// Gets a guide that reads like a label, without a unit in brackets such as "(%)". Guides that show a format, such
		/// as "P[nY][nM][nD]", aren't labels.
		/// </summary>
		/// <param name="Guide">The parameter's guide.</param>
		/// <returns>The label, or null when the guide isn't one.</returns>
		private static string? GetGuideLabel(string? Guide)
		{
			if (string.IsNullOrWhiteSpace(Guide) || !char.IsLetter(Guide.Trim()[0]) || Guide.Length > maxLabelLength ||
				Guide.IndexOfAny(['[', ']', '{', '}', '\\', '|', '^', '$']) >= 0)
			{
				return null;
			}

			string Label = System.Text.RegularExpressions.Regex.Replace(Guide, @"\s*\([^)]*\)\s*$", string.Empty).Trim();
			return Label.Length > 0 ? Label : null;
		}

		/// <summary>
		/// The localized description of the parameter
		/// </summary>
		public string Description
		{
			get => this.description;
			private set
			{
				if (this.SetProperty(ref this.description, value))
				{
					this.OnPropertyChanged(nameof(this.Label));
					this.OnPropertyChanged(nameof(this.HasLongDescription));
					this.OnPropertyChanged(nameof(this.Placeholder));
				}
			}
		}
		private string description = string.Empty;

		/// <summary>
		/// The example shown in an empty input: the parameter's guide, when the label is its description. When the label is
		/// the guide itself, the input is left empty instead of repeating it.
		/// </summary>
		public string Placeholder => !string.IsNullOrEmpty(this.Description) && !string.IsNullOrEmpty(this.Parameter.Guide) &&
			GetGuideLabel(this.Parameter.Guide) != this.Label
			? this.Parameter.Guide
			: string.Empty;

		/// <summary>
		/// If the parameter is valid. It is not while the text in its field has a problem, see <see cref="InputProblem"/>,
		/// whatever the contract's validation found.
		/// </summary>
		public bool IsValid
		{
			get => this.isValid && this.InputProblem is null;
			set => this.SetProperty(ref this.isValid, value);
		}
		private bool isValid = true;

		/// <summary>
		/// Validation error text. A problem with the text in the field is shown first, see <see cref="InputProblem"/>.
		/// </summary>
		public string ValidationText
		{
			get => this.InputProblem ?? this.validationText;
			set
			{
				this.SetProperty(ref this.validationText, value);
				this.OnPropertyChanged(nameof(this.CanShowError));
			}
		}
		private string validationText = string.Empty;

		/// <summary>
		/// What is wrong with the text the user typed in the parameter's field, such as a number that doesn't read as one, or
		/// null when nothing is. The parameter then holds no value and is invalid, so the contract can't go on with it.
		/// </summary>
		protected virtual string? InputProblem => null;

		/// <summary>
		/// Tells the field, and the contract page that validates the parameters, that the problem with the field's text
		/// changed. The page validates again when the value changes, so that is announced too, also when the value stayed
		/// empty.
		/// </summary>
		protected void NotifyInputProblemChanged()
		{
			this.OnPropertyChanged(nameof(this.IsValid));
			this.OnPropertyChanged(nameof(this.ValidationText));
			this.OnPropertyChanged(nameof(this.CanShowError));
			this.OnPropertyChanged(nameof(this.Value));
		}

		private object? value;

		/// <summary>
		/// Gets or sets the parameter value, retaining its converted type after a successful assignment.
		/// </summary>
		public object? Value
		{
			get => this.value;
			set => this.TrySetValue(value);
		}

		/// <summary>
		/// Sets the parameter's value, as <see cref="Value"/> does, and tells if the parameter took it. A value of the wrong
		/// type is not taken, and leaves the value the parameter had. Text for a date, a time, a duration or a place that
		/// doesn't read as one clears the value, and is not taken either.
		/// </summary>
		/// <param name="NewValue">The value, or null to clear it.</param>
		/// <returns>If the parameter now holds the value, or holds none when null was given.</returns>
		public bool TrySetValue(object? NewValue)
		{
			object? Converted;

			try
			{
				if (NewValue is null)
					this.ClearValue();
				else if (NewValue is string Text && this.Parameter is
					DateParameter or DateTimeParameter or TimeParameter or DurationParameter or GeoParameter)
					this.Parameter.StringValue = Text;
				else if (this.Parameter is StringParameter && NewValue is IFormattable Formattable)
					this.Parameter.SetValue(Formattable.ToString(null, CultureInfo.InvariantCulture));
				else
					this.Parameter.SetValue(NewValue);

				Converted = this.Parameter.ObjectValue;
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
				return false;
			}

			this.SetProperty(ref this.value, Converted, nameof(this.Value));
			this.OnPropertyChanged(nameof(this.CanReadValue));
			this.OnPropertyChanged(nameof(this.IsValueMissing));

			return NewValue is null || Converted is not null;
		}

		/// <summary>
		/// If nobody has entered a value yet, and the template didn't provide one.
		/// </summary>
		public bool IsValueMissing => this.value is null;

		/// <summary>
		/// Shows the value the parameter holds now, after it was worked out somewhere else, such as a calculated value
		/// during validation.
		/// </summary>
		public void RefreshValue()
		{
			if (this.SetProperty(ref this.value, this.Parameter.ObjectValue, nameof(this.Value)))
			{
				this.OnPropertyChanged(nameof(this.CanReadValue));
				this.OnPropertyChanged(nameof(this.IsValueMissing));
			}
		}

		/// <summary>
		/// Clears values through nullable properties for parameter types whose SetValue rejects null.
		/// </summary>
		private void ClearValue()
		{
			switch (this.Parameter)
			{
				case BooleanParameter BooleanParameter:
					BooleanParameter.Value = null;
					break;
				case DateParameter DateParameter:
					DateParameter.Value = null;
					break;
				case DateTimeParameter DateTimeParameter:
					DateTimeParameter.Value = null;
					break;
				case NumericalParameter NumericalParameter:
					NumericalParameter.Value = null;
					break;
				case TimeParameter TimeParameter:
					TimeParameter.Value = null;
					break;
				case DurationParameter DurationParameter:
					DurationParameter.Value = null;
					break;
				case GeoParameter GeoParameter:
					GeoParameter.Value = null;
					break;
				case ContractReferenceParameter ContractReferenceParameter:
					ContractReferenceParameter.Value = null;
					break;
				default:
					this.Parameter.SetValue(null);
					break;
			}
		}

		/// <summary>
		/// If the parameter is transient
		/// </summary>
		public bool IsTransient => this.Parameter.Protection == ProtectionLevel.Transient;

		/// <summary>
		/// If the parameter is encrypted
		/// </summary>
		public bool IsEncrypted => this.Parameter.Protection == ProtectionLevel.Encrypted;

		/// <summary>
		/// If the parameter is protected, either encrypted or transient
		/// </summary>
		public bool IsProtected => this.IsTransient || this.IsEncrypted;

		/// <summary>
		/// If the parameter can be read, for example encrypted parameters cannot be read if you don't have the key.
		/// </summary>
		/// 
		public bool CanReadValue => this.IsProtected ? this.Parameter.ObjectValue is not null : this.Parameter.CanSerializeValue;

		/// <summary>
		/// If the value may still arrive, because the contract page is showing a saved copy while it reads the current one.
		/// </summary>
		public bool IsLoadingValue
		{
			get => this.isLoadingValue;
			set
			{
				if (this.SetProperty(ref this.isLoadingValue, value))
					this.OnPropertyChanged(nameof(this.EncryptedValueText));
			}
		}
		private bool isLoadingValue;

		/// <summary>
		/// What to show instead of an encrypted value that can't be read.
		/// </summary>
		public string EncryptedValueText => this.IsLoadingValue
			? ServiceRef.Localizer[nameof(AppResources.ParameterLoadingValue)]
			: ServiceRef.Localizer[nameof(AppResources.ParameterEncryptedNotAvailable)];
		#endregion

		/// <summary>
		/// If there is a text that says why the value isn't accepted.
		/// </summary>
		public bool CanShowError => !string.IsNullOrEmpty(this.ValidationText);

		/// <summary>
		/// A short hint about which values are allowed, such as "0 to 100", or an empty string.
		/// </summary>
		public string Hint => this.hint ??= ParameterMessages.GetHint(this.Parameter);
		private string? hint;

		/// <summary>
		/// If there is a hint about which values are allowed.
		/// </summary>
		public bool HasHint => !string.IsNullOrEmpty(this.Hint);

		#region Reading
		/// <summary>
		/// If the value can't be shown, because it is protected and this phone can't read it.
		/// </summary>
		public bool IsValueHidden => this.IsProtected && !this.CanReadValue;

		/// <summary>
		/// The value as one short line, for the list of a contract's details: the value itself, or a note such as "Not
		/// filled in" or "Hidden from you".
		/// </summary>
		public string RowValue
		{
			get
			{
				if (this.IsValueHidden)
				{
					return this.IsTransient
						? ServiceRef.Localizer[nameof(AppResources.ParameterNotStored)]
						: this.EncryptedValueText;
				}

				return this.IsRowValueMissing ? this.RowMissingText : this.FormatRowValue();
			}
		}

		/// <summary>
		/// If the row shows a note instead of a value, which is shown dimmed.
		/// </summary>
		public bool RowIsMuted => this.IsValueHidden || this.IsRowValueMissing;

		/// <summary>
		/// If the row shows a lock, because the value is hidden.
		/// </summary>
		public bool RowShowsLock => this.IsValueHidden;

		/// <summary>
		/// If tapping the row opens what the value points to, such as a contract or a place.
		/// </summary>
		public bool RowIsLink => !this.IsValueHidden && this.RowCommand is not null && !this.IsRowValueMissing;

		/// <summary>
		/// What tapping the row does, or null when the row only shows a value.
		/// </summary>
		public virtual System.Windows.Input.ICommand? RowCommand => null;

		/// <summary>
		/// The unit or currency of a number, such as "SEK" or "%", or an empty string.
		/// </summary>
		public virtual string UnitText => string.Empty;

		/// <summary>
		/// If there is no value to show yet.
		/// </summary>
		protected virtual bool IsRowValueMissing => this.Value is null;

		/// <summary>
		/// What the row shows while there is no value.
		/// </summary>
		protected virtual string RowMissingText => ServiceRef.Localizer[nameof(AppResources.ParameterNotSet)];

		/// <summary>
		/// Formats a value that is there, for the row.
		/// </summary>
		/// <returns>The value as short text.</returns>
		protected virtual string FormatRowValue()
		{
			return this.Parameter.StringValue ?? string.Empty;
		}

		/// <summary>
		/// The value as the contract's sentences show it, or an empty string while there is none. A number has no unit or
		/// currency here, since the contract's text writes that itself.
		/// </summary>
		public string SentenceValue => this.RowIsMuted ? string.Empty : this.FormatSentenceValue();

		/// <summary>
		/// Formats a value that is there, for a sentence of the contract.
		/// </summary>
		/// <returns>The value as short text.</returns>
		protected virtual string FormatSentenceValue()
		{
			return this.FormatRowValue();
		}

		/// <summary>
		/// The contract's own sentences that use the value, with the values filled in so far, shown under the field while
		/// the contract is created. Null when the contract's text doesn't use the value.
		/// </summary>
		[ObservableProperty]
		private ContractPassage? inContract;

		/// <summary>
		/// Finds how a value is marked in the contract's sentences under the field, by its parameter's name, such as an
		/// encrypted value or a value from a signer's ID. Null where values aren't marked. Set by the page that creates the
		/// contract.
		/// </summary>
		[ObservableProperty]
		private Func<string, ContractDetailMark?>? detailMarkOf;

		/// <summary>
		/// Chooses how the value is marked where the contract's text shows it.
		/// </summary>
		/// <param name="IsCreating">If the contract is being created.</param>
		/// <param name="Wording">The words of the marks, made once for many values, or null to make them here.</param>
		/// <returns>The mark, with its words.</returns>
		public ContractDetailMark GetDetailMark(bool IsCreating, ContractDetailWording? Wording = null)
		{
			return ContractDetailMarkRules.Choose(this.GetDetailFacts(IsCreating), Wording ?? ContractExtensions.DetailWording());
		}

		/// <summary>
		/// Gets what is known about the value where the contract's text shows it.
		/// </summary>
		/// <param name="IsCreating">If the contract is being created.</param>
		/// <returns>The facts.</returns>
		protected virtual ContractDetailFacts GetDetailFacts(bool IsCreating)
		{
			string Shown = this.SentenceValue;

			return new ContractDetailFacts
			{
				Name = this.Name,
				Label = this.Label,
				Protection = ContractExtensions.ProtectionOf(this.Parameter.Protection),
				Value = Shown.Length > 0 ? Shown : null,
				HasProtectedValue = this.Parameter.ProtectedValue is not null,
				IsCreating = IsCreating
			};
		}

		/// <summary>
		/// Tells the row that its value, or how it is shown, has changed.
		/// </summary>
		protected void NotifyRowChanged()
		{
			this.OnPropertyChanged(nameof(this.RowValue));
			this.OnPropertyChanged(nameof(this.RowIsMuted));
			this.OnPropertyChanged(nameof(this.RowShowsLock));
			this.OnPropertyChanged(nameof(this.RowIsLink));
		}
		#endregion

		#region Formatting
		/// <summary>
		/// Formats a number for the current culture, keeping every significant decimal and dropping trailing zeros.
		/// </summary>
		/// <param name="Value">The number to format.</param>
		/// <returns>The localized text.</returns>
		public static string FormatNumber(decimal Value)
		{
			decimal Normalized = Value / 1.000000000000000000000000000000000m;
			return Normalized.ToString("N" + Normalized.Scale.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Formats a time span for the current culture, keeping its days.
		/// </summary>
		/// <param name="Value">The time span to format.</param>
		/// <returns>The localized text.</returns>
		public static string FormatTimeSpan(TimeSpan Value)
		{
			CultureInfo Culture = CultureInfo.CurrentCulture;
			string Sign = Value < TimeSpan.Zero ? "-" : string.Empty;
			TimeSpan Length = Value.Duration();
			string Time = Length.ToString(@"hh\:mm\:ss", Culture);

			if (Length.Days == 0)
				return Sign + Time;

			string Unit = Length.Days == 1
				? ServiceRef.Localizer[nameof(AppResources.Day)]
				: ServiceRef.Localizer[nameof(AppResources.Days)];

			return Sign + Length.Days.ToString(Culture) + " " + Unit + ", " + Time;
		}
		#endregion

		#region Property Change Handling
		/// <summary>
		/// Keeps the row of a contract's details in step with the value.
		/// </summary>
		/// <param name="e">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.PropertyName is nameof(this.Value) or nameof(this.IsLoadingValue))
				this.NotifyRowChanged();
		}
		#endregion
	}

	#region ObservableParameter Subclasses
	public partial class ObservableBooleanParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.BooleanValue));
				this.OnPropertyChanged(nameof(this.BooleanText));
			}
		}

		public ObservableBooleanParameter(BooleanParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as bool?);
		}

		public bool BooleanValue
		{
			get => this.Value as bool? ?? false;
			set
			{
				// The switch reports "off" while nothing is chosen; that isn't a choice.
				if (this.Value is null && !value)
					return;

				this.Value = value;
			}
		}

		/// <summary>
		/// "Yes" or "No", or that nothing is chosen yet.
		/// </summary>
		public string BooleanText => this.Value switch
		{
			true => ServiceRef.Localizer[nameof(AppResources.Yes)],
			false => ServiceRef.Localizer[nameof(AppResources.No)],
			_ => ServiceRef.Localizer[nameof(AppResources.ParameterNotSet)]
		};

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.BooleanText;

		[RelayCommand]
		private void ToggleBooleanValue()
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.BooleanValue = !this.BooleanValue;
			});
		}
	}

	public class ObservableDateParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.DateValue));
				this.OnPropertyChanged(nameof(this.DateText));
			}
		}

		public ObservableDateParameter(DateParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as DateTime?);
		}

		public DateTime? DateValue
		{
			get => this.Value as DateTime?;
			set => this.Value = value;
		}

		/// <summary>
		/// The date in the user's short format, or "-".
		/// </summary>
		public string DateText => this.DateValue?.ToString("d", CultureInfo.CurrentCulture) ?? "-";

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.DateText;
	}

	/// <summary>
	/// Exposes a numerical contract parameter for binding to a numeric editor.
	/// </summary>
	public class ObservableNumericalParameter : ObservableParameter
	{
		/// <summary>
		/// Initializes the observable value from a numerical contract parameter.
		/// </summary>
		/// <param name="Parameter">The numerical parameter to wrap.</param>
		public ObservableNumericalParameter(NumericalParameter Parameter) : base(Parameter)
		{
			this.InitializeValue(Parameter.ObjectValue is decimal DecimalValue ? DecimalValue : null);
			this.entryText = NumberField.Write(this.DecimalValue, LocalizationManager.Current.CurrentCulture);
		}

		/// <summary>
		/// Gets or sets the decimal value displayed by the numeric editor.
		/// </summary>
		public decimal? DecimalValue
		{
			get => this.Value as decimal?;
			set => this.Value = value;
		}

		/// <summary>
		/// The number as the user writes it in the field, in the app's culture.
		/// </summary>
		/// <remarks>
		/// The text is read strictly, see <see cref="StrictNumber"/>, and what it reads as is the value: text that doesn't
		/// read as a number clears the value and makes the parameter invalid, with the reason shown on the field, rather
		/// than keeping the last number that did. A value set in another way, such as from a link, is written here.
		/// </remarks>
		public string EntryText
		{
			get => this.entryText;
			set
			{
				string Text = value ?? string.Empty;
				if (Text == this.entryText)
					return;

				this.entryText = Text;
				this.OnPropertyChanged(nameof(this.EntryText));
				this.ReadEntryText();
			}
		}
		private string entryText = string.Empty;

		/// <summary>
		/// What is wrong with the text in the field, or null.
		/// </summary>
		private string? entryProblem;

		/// <summary>
		/// If the value is being set from the field's text, so the text isn't written again from the value.
		/// </summary>
		private bool readingEntryText;

		/// <inheritdoc/>
		protected override string? InputProblem => this.entryProblem;

		/// <summary>
		/// Reads the field's text, sets the value it reads as, and says what is wrong with it.
		/// </summary>
		private void ReadEntryText()
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			NumberReading Reading = NumberField.Read(this.entryText, Culture);
			string? Problem = NumberField.IsRefused(Reading) ? RefusedText(Reading.Status, Culture) : null;

			// The problem is set first, so the validation the new value starts sees it. The field's text isn't written again
			// from the value meanwhile.
			bool ProblemChanged = Problem != this.entryProblem;
			this.entryProblem = Problem;
			this.readingEntryText = true;
			try
			{
				this.Value = NumberField.ValueOf(Reading);

				if (ProblemChanged)
					this.NotifyInputProblemChanged();
			}
			finally
			{
				this.readingEntryText = false;
			}
		}

		/// <summary>
		/// Says why the text in the field isn't a number, with a number written as the app's culture writes it.
		/// </summary>
		/// <param name="Status">What the text was read as.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>The text.</returns>
		private static string RefusedText(NumberReadingStatus Status, CultureInfo Culture)
		{
			string Example = 1250.50m.ToString("N2", Culture);
			string Separator = Culture.NumberFormat.NumberDecimalSeparator;
			string Key = Status switch
			{
				NumberReadingStatus.WrongSeparator when Separator == "," => nameof(AppResources.NumberUseComma),
				NumberReadingStatus.WrongSeparator when Separator == "." => nameof(AppResources.NumberUsePoint),
				NumberReadingStatus.Invalid => nameof(AppResources.NumberInvalid),
				_ => nameof(AppResources.NumberBadFormat)
			};

			return ServiceRef.Localizer[Key, Example].Value;
		}

		/// <summary>
		/// The value as localized text, with its full precision.
		/// </summary>
		public string DecimalText => this.DecimalValue is decimal Number ? FormatNumber(Number) : "-";

		/// <summary>
		/// The value with its unit or currency, such as "250 EUR" or "5 %".
		/// </summary>
		public string DecimalTextWithUnit => this.HasUnit && this.DecimalValue.HasValue
			? this.DecimalText + " " + this.Unit
			: this.DecimalText;

		/// <summary>
		/// The unit or currency of the number, or an empty string when it isn't known.
		/// </summary>
		public string Unit => this.unit?.Text ?? string.Empty;

		/// <summary>
		/// If the number has a known unit or currency.
		/// </summary>
		public bool HasUnit => !string.IsNullOrEmpty(this.Unit);

		/// <summary>
		/// The number's unit or currency, if it has one.
		/// </summary>
		private ParameterUnit? unit;

		/// <summary>
		/// Works out the number's unit or currency.
		/// </summary>
		/// <param name="Contract">The contract the parameter belongs to.</param>
		public void FindUnit(Contract Contract)
		{
			this.unit = ParameterUnit.Find(this.Parameter, Contract);
		}

		/// <summary>
		/// Shows the unit again, for example after the currency was changed.
		/// </summary>
		public void RefreshUnit()
		{
			this.OnPropertyChanged(nameof(this.Unit));
			this.OnPropertyChanged(nameof(this.HasUnit));
			this.OnPropertyChanged(nameof(this.DecimalTextWithUnit));
			this.NotifyRowChanged();
		}

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.DecimalTextWithUnit;

		/// <inheritdoc/>
		protected override string FormatSentenceValue() => this.DecimalText;

		/// <inheritdoc/>
		public override string UnitText => this.Unit;

		/// <summary>
		/// Notifies the numeric editor when the underlying observable value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.DecimalValue));
				this.OnPropertyChanged(nameof(this.DecimalText));
				this.OnPropertyChanged(nameof(this.DecimalTextWithUnit));

				if (!this.readingEntryText)
					this.WriteEntryText();
			}
		}

		/// <summary>
		/// Writes a value that was set in another way than from the field into the field, which then has no problem.
		/// </summary>
		private void WriteEntryText()
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;

			// The text is kept when it already reads as the value, so typing isn't disturbed.
			if (this.entryProblem is null && NumberField.ValueOf(NumberField.Read(this.entryText, Culture)) == this.DecimalValue)
				return;

			this.entryText = NumberField.Write(this.DecimalValue, Culture);
			this.OnPropertyChanged(nameof(this.EntryText));

			if (this.entryProblem is not null)
			{
				this.entryProblem = null;
				this.NotifyInputProblemChanged();
			}
		}
	}

	public class ObservableStringParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.StringValue));
				this.OnPropertyChanged(nameof(this.LengthCounter));
			}
		}

		public ObservableStringParameter(StringParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as string);
		}

		public string StringValue
		{
			get => this.Value as string ?? string.Empty;
			set => this.Value = value;
		}

		/// <summary>
		/// If the contract limits the length of the text, so a counter is shown.
		/// </summary>
		public bool HasLengthCounter => ((StringParameter)this.Parameter).MaxLength.HasValue;

		/// <summary>
		/// The longest text the input accepts.
		/// </summary>
		public int MaxLength => ((StringParameter)this.Parameter).MaxLength ?? int.MaxValue;

		/// <summary>
		/// How long the text is, out of the longest length allowed, such as "12/40".
		/// </summary>
		public string LengthCounter => this.HasLengthCounter
			? this.StringValue.Length.ToString(CultureInfo.CurrentCulture) + "/" +
				((StringParameter)this.Parameter).MaxLength!.Value.ToString(CultureInfo.CurrentCulture)
			: string.Empty;

		/// <summary>
		/// If there is a hint or a length counter to show under the input.
		/// </summary>
		public bool HasHintOrCounter => this.HasHint || this.HasLengthCounter;

		/// <inheritdoc/>
		protected override bool IsRowValueMissing => string.IsNullOrEmpty(this.StringValue);

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.StringValue;
	}

	public class ObservableTimeParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.TimeSpanValue));
				this.OnPropertyChanged(nameof(this.TimeText));
			}
		}

		public ObservableTimeParameter(TimeParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as TimeSpan?);
		}

		/// <summary>
		/// The time in the user's short format, without seconds, or "-".
		/// </summary>
		public string TimeText => this.TimeSpanValue is TimeSpan Time
			? DateTime.Today.Add(Time).ToString("t", CultureInfo.CurrentCulture)
			: "-";

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.TimeText;

		/// <summary>
		/// The time, or null while nobody has chosen one.
		/// </summary>
		public TimeSpan? TimeSpanValue
		{
			get => this.Value as TimeSpan?;
			set
			{
				if (value == this.TimeSpanValue)
					return;

				this.Value = value;
			}
		}
	}

	public class ObservableDurationParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.DurationValue));
				this.OnPropertyChanged(nameof(this.NullableDurationValue));
				this.OnPropertyChanged(nameof(this.StringValue));
			}
		}

		public ObservableDurationParameter(DurationParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue is Duration Duration ? Duration : null);
		}

		/// <summary>
		/// The duration, or null while nobody has entered one.
		/// </summary>
		public Duration? NullableDurationValue
		{
			get => this.Value as Duration?;
			set
			{
				if (Nullable.Equals(value, this.NullableDurationValue))
					return;

				this.Value = value;
			}
		}

		/// <summary>
		/// If the contract allows a duration that goes backwards in time.
		/// </summary>
		public bool AllowsNegative => ((DurationParameter)this.Parameter).Min is Duration Min && Min.Negation;

		/// <inheritdoc/>
		protected override string FormatRowValue()
		{
			return this.NullableDurationValue is Duration Value ? DurationToString.ToString(Value) : string.Empty;
		}

		public string StringValue
		{
			get => this.Value?.ToString() ?? string.Empty;
			set
			{
				if (Duration.TryParse(value, out Duration DurationValue))
					this.Value = DurationValue;
				else
					this.Value = null;
			}
		}

		/// <summary>
		/// The duration shown by the picker, which shows an unset duration as empty.
		/// </summary>
		public Duration DurationValue
		{
			get => this.Value as Duration? ?? Duration.Zero;
			set
			{
				// The picker reports an empty duration while nothing is set; that isn't a value someone chose.
				if (this.Value is null && value.Equals(Duration.Zero))
					return;

				if (Duration.TryParse(value.ToString(), out Duration DurationValue))
					this.Value = DurationValue;
				else
					this.Value = null;

			}
		}
	}

	public partial class ObservableRoleParameter : ObservableParameter
	{
		/// <summary>
		/// The file the parameter took from its signer's ID, made from the contract's bytes the first time it is asked for.
		/// </summary>
		private EmbeddedFile? file;

		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == nameof(this.Value))
				this.file = null;

			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.RoleValue));
				this.OnPropertyChanged(nameof(this.HasRoleValue));
				this.OnPropertyChanged(nameof(this.RoleDisplayText));
				this.OnPropertyChanged(nameof(this.IsFileValue));
				this.OnPropertyChanged(nameof(this.IsImageFile));
				this.OnPropertyChanged(nameof(this.IsOtherFile));
				this.OnPropertyChanged(nameof(this.FileThumbnail));
				this.OnPropertyChanged(nameof(this.FileTypeText));
				this.OnPropertyChanged(nameof(this.FileOpensText));
				this.OnPropertyChanged(nameof(this.FileSpokenText));
			}
		}

		public ObservableRoleParameter(RoleParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as string);
		}

		/// <summary>
		/// The value from the signer's ID, or what the file the parameter took is, such as "Photo of face", or an empty string
		/// before the role has signed.
		/// </summary>
		public string RoleValue
		{
			get => this.IsFileValue ? this.FileLabel : this.Value as string ?? string.Empty;
			set => this.Value = value;
		}

		/// <summary>
		/// The contract the parameter is part of, which says who signed and when. Set when the parameter is wrapped.
		/// </summary>
		internal Contract? SourceContract { get; set; }

		/// <summary>
		/// If the value is a file the role's signer's ID added when they signed, such as a photo.
		/// </summary>
		public bool IsFileValue => ((RoleParameter)this.Parameter).HasAttachmentValue;

		/// <summary>
		/// The file the parameter took from its signer's ID, from the bytes the contract holds, or null when it holds none.
		/// </summary>
		public EmbeddedFile? File => this.file ??= ((RoleParameter)this.Parameter).GetFile();

		/// <summary>
		/// If the value is a picture the app shows itself.
		/// </summary>
		public bool IsImageFile => this.File?.IsImage ?? false;

		/// <summary>
		/// If the value is a file that opens in another app.
		/// </summary>
		public bool IsOtherFile => this.IsFileValue && !this.IsImageFile;

		/// <summary>
		/// The small picture on the value's row, or null when the value isn't a picture.
		/// </summary>
		public ImageSource? FileThumbnail => this.File?.Image;

		/// <summary>
		/// The file's short type, such as "PDF", for the file tile on the value's row.
		/// </summary>
		public string FileTypeText => this.File?.TypeText ?? string.Empty;

		/// <summary>
		/// The line under a file that opens in another app, such as "PDF, opens in another app".
		/// </summary>
		public string FileOpensText => this.File?.OpensText ?? string.Empty;

		/// <summary>
		/// What screen readers say for the file's row, such as "Seller's photo of face, opens the photo".
		/// </summary>
		public string FileSpokenText => this.File?.SpokenText(this.ReferenceTitle) ?? this.ReferenceTitle;

		/// <summary>
		/// What the file is, such as "Photo of face", or its file name when the app has no name for it.
		/// </summary>
		private string FileLabel
		{
			get
			{
				RoleParameter Reference = (RoleParameter)this.Parameter;
				return ContractExtensions.FileLabel(Reference.Property, Reference.AttachmentFileName);
			}
		}

		/// <inheritdoc/>
		public override System.Windows.Input.ICommand? RowCommand => this.IsFileValue ? this.OpenFileCommand : null;

		/// <summary>
		/// Opens the file: a picture in a sheet that says whose ID it is from and when it was added, and any other file in
		/// another app.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenFileAsync()
		{
			if (this.File is not EmbeddedFile Current)
				return;

			string? Subtitle = null;

			if (this.SourceContract is Contract Source)
			{
				try
				{
					Subtitle = await Source.FileSourceTextAsync((RoleParameter)this.Parameter);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			await Current.OpenAsync(this.ReferenceTitle, Subtitle);
		}

		/// <summary>
		/// The role whose signer's ID the value is taken from.
		/// </summary>
		public string RoleName => ((RoleParameter)this.Parameter).Role ?? string.Empty;

		/// <summary>
		/// Where the value comes from, such as "From the Buyer's ID".
		/// </summary>
		public string SourceText => ServiceRef.Localizer[nameof(AppResources.ParameterFromId), this.RoleName];

		/// <summary>
		/// If the value is known, because someone has signed in the role.
		/// </summary>
		public bool HasRoleValue => !string.IsNullOrEmpty(this.RoleValue);

		/// <summary>
		/// The value, or when it will be known, such as "When the Buyer signs".
		/// </summary>
		public string RoleDisplayText => this.HasRoleValue
			? this.RoleValue
			: ServiceRef.Localizer[nameof(AppResources.ParameterAddedOnSigning), this.RoleName];

		/// <inheritdoc/>
		protected override bool IsRowValueMissing => !this.HasRoleValue;

		/// <inheritdoc/>
		protected override string RowMissingText => this.RoleDisplayText;

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.RoleValue;

		/// <inheritdoc/>
		protected override ContractDetailFacts GetDetailFacts(bool IsCreating)
		{
			return base.GetDetailFacts(IsCreating) with
			{
				Label = this.ReferenceTitle,
				Value = this.HasRoleValue ? this.RoleValue : null,
				Role = this.RoleName,
				IsFile = this.IsFileValue,
				IsImageFile = this.IsImageFile,
				FileType = this.IsFileValue ? this.FileTypeText : null
			};
		}

		/// <summary>
		/// What the value is, from the role and the property of the ID it is taken from, such as "Seller's name".
		/// </summary>
		public string ReferenceTitle => ContractExtensions.RoleDetailLabel(this.RoleName, ((RoleParameter)this.Parameter).Property,
			this.Label);

		/// <summary>
		/// If the value is taken from the user's own ID, because the user signs in the role, as its first signer. Set by the
		/// page that creates the contract.
		/// </summary>
		public bool IsFromMyId
		{
			get => this.isFromMyId;
			set
			{
				if (this.SetProperty(ref this.isFromMyId, value))
				{
					this.OnPropertyChanged(nameof(this.ReferenceSourceText));
					this.OnPropertyChanged(nameof(this.IsMissingFromMyId));
					this.OnPropertyChanged(nameof(this.MissingFromMyIdText));
					this.OnPropertyChanged(nameof(this.ReferenceSpokenText));
				}
			}
		}
		private bool isFromMyId;

		/// <summary>
		/// If a line is drawn above the value's row, as every row but the first in a card has. Set by the page that shows the
		/// rows.
		/// </summary>
		public bool ShowsReferenceDivider
		{
			get => this.showsReferenceDivider;
			set => this.SetProperty(ref this.showsReferenceDivider, value);
		}
		private bool showsReferenceDivider;

		/// <summary>
		/// Whose ID the value is taken from, and when, such as "From your ID, when you sign" or "From the Buyer's ID, when
		/// they sign".
		/// </summary>
		public string ReferenceSourceText => this.IsFromMyId
			? ServiceRef.Localizer[nameof(AppResources.ContractRoleReferenceFromYou)]
			: ServiceRef.Localizer[nameof(AppResources.ContractRoleReferenceFromRole), this.RoleName];

		/// <summary>
		/// If the user's own ID lacks the value, and the role requires it, so the user can't sign in the role.
		/// </summary>
		public bool IsMissingFromMyId
		{
			get
			{
				RoleParameter Reference = (RoleParameter)this.Parameter;
				LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
				bool IdHasDetail = Identity is null || ContractSigningGuard.GetShownValue(Identity, Reference) is not null;

				return ContractDetailMarkRules.WarnsMissing(this.IsFromMyId, Reference.Required, IdHasDetail);
			}
		}

		/// <summary>
		/// Says that the user's ID lacks the value the role requires, or an empty string when it doesn't.
		/// </summary>
		public string MissingFromMyIdText
		{
			get
			{
				if (!this.IsMissingFromMyId)
					return string.Empty;

				RoleParameter Reference = (RoleParameter)this.Parameter;
				if (Reference.RefersToAttachment)
					return ContractSigningGuard.MissingFileText(Reference);

				string Detail = ContractSigningGuard.DetailLabel(Reference.Property);

				return ServiceRef.Localizer[nameof(AppResources.ContractErrorMissingProperty), Detail];
			}
		}

		/// <summary>
		/// What screen readers read for the value's row: what it is, whose ID it comes from, and the warning, if any.
		/// </summary>
		public string ReferenceSpokenText
		{
			get
			{
				string Text = this.ReferenceTitle + ", " + this.ReferenceSourceText;
				string Warning = this.MissingFromMyIdText;

				return Warning.Length > 0 ? Text + ". " + Warning : Text;
			}
		}
	}

	public class ObservableCalcParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.CalcValue));
				this.OnPropertyChanged(nameof(this.CalcString));
				this.OnPropertyChanged(nameof(this.HasCalcValue));
				this.OnPropertyChanged(nameof(this.CalcDisplayText));
			}
		}

		/// <summary>
		/// If the value could be worked out from the values filled in so far.
		/// </summary>
		public bool HasCalcValue => this.Value is not null;

		/// <summary>
		/// The calculated value, or that it can't be worked out yet.
		/// </summary>
		public string CalcDisplayText => this.HasCalcValue
			? this.CalcString
			: ServiceRef.Localizer[nameof(AppResources.ParameterCantCalculate)];

		public ObservableCalcParameter(CalcParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue);
		}

		/// <summary>
		/// The unit or currency of a calculated number, if it has one.
		/// </summary>
		private ParameterUnit? unit;

		/// <summary>
		/// Works out the unit or currency of a calculated number.
		/// </summary>
		/// <param name="Contract">The contract the parameter belongs to.</param>
		public void FindUnit(Contract Contract)
		{
			this.unit = ParameterUnit.Find(this.Parameter, Contract);
		}

		/// <summary>
		/// Shows the value again with its unit, for example after the currency was changed.
		/// </summary>
		public void RefreshUnit()
		{
			this.OnPropertyChanged(nameof(this.CalcString));
			this.OnPropertyChanged(nameof(this.CalcDisplayText));
			this.NotifyRowChanged();
		}

		/// <inheritdoc/>
		protected override string RowMissingText => ServiceRef.Localizer[nameof(AppResources.ParameterCantCalculate)];

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.CalcString;

		/// <inheritdoc/>
		public override string UnitText => this.Value is decimal or double ? this.unit?.Text ?? string.Empty : string.Empty;

		/// <summary>
		/// Adds the unit, when known, after a calculated number.
		/// </summary>
		/// <param name="Number">The number as text.</param>
		/// <returns>The number with its unit.</returns>
		private string WithUnit(string Number)
		{
			string Unit = this.unit?.Text ?? string.Empty;
			return string.IsNullOrEmpty(Unit) ? Number : Number + " " + Unit;
		}

		public object? CalcValue
		{
			get => this.Value;
			set => this.Value = value;
		}

		/// <summary>
		/// The calculated value for the current culture, with its unit or currency after a number.
		/// </summary>
		public string CalcString => this.FormatCalcValue(true);

		/// <inheritdoc/>
		protected override string FormatSentenceValue() => this.FormatCalcValue(false);

		/// <summary>
		/// Formats the calculated value for the current culture.
		/// </summary>
		/// <param name="AddUnit">If a number gets its unit or currency after it.</param>
		/// <returns>The value as text.</returns>
		private string FormatCalcValue(bool AddUnit)
		{
			object? Value = this.Value ?? this.Parameter.StringValue;
			CultureInfo Culture = CultureInfo.CurrentCulture;

			string Number(string Text) => AddUnit ? this.WithUnit(Text) : Text;

			return Value switch
			{
				decimal DecimalValue => Number(FormatNumber(DecimalValue)),
				double DoubleValue => Number(Math.Abs(DoubleValue) < 7.9e28
					? FormatNumber((decimal)DoubleValue)
					: DoubleValue.ToString("G17", Culture)),
				DateTime DateTimeValue => (DateTimeValue.Kind == DateTimeKind.Utc ? DateTimeValue.ToLocalTime() : DateTimeValue).ToString("G", Culture),
				TimeSpan TimeSpanValue => FormatTimeSpan(TimeSpanValue),
				Duration DurationValue => DurationToString.ToString(DurationValue),
				bool BooleanValue => ServiceRef.Localizer[BooleanValue ? nameof(AppResources.Yes) : nameof(AppResources.No)].Value,
				string StringValue => string.IsNullOrEmpty(StringValue) ? "-" : StringValue,
				_ => Value?.ToString() ?? string.Empty
			};
		}
	}

	public class ObservableDateTimeParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.DateTimeValue));
				this.OnPropertyChanged(nameof(this.SelectedDate));
				this.OnPropertyChanged(nameof(this.SelectedTime));
				this.OnPropertyChanged(nameof(this.DateTimeText));
			}
		}

		/// <summary>
		/// The date and time in the user's short format, in local time and without seconds, or "-".
		/// </summary>
		public string DateTimeText => this.DateTimeValue is DateTime Value
			? (Value.Kind == DateTimeKind.Utc ? Value.ToLocalTime() : Value).ToString("g", CultureInfo.CurrentCulture)
			: "-";

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.DateTimeText;

		public ObservableDateTimeParameter(DateTimeParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue as DateTime?);
		}

		/// <summary>
		/// A time chosen before the date, kept until a date is chosen.
		/// </summary>
		private TimeSpan? pendingTime;

		/// <summary>
		/// The DateTime value of the parameter.
		/// When changed, updates the underlying parameter value.
		/// </summary>
		public DateTime? DateTimeValue
		{
			get => this.Value as DateTime?;
			set => this.Value = value;
		}

		/// <summary>
		/// Helper to get or set just the Date portion.
		/// </summary>
		public DateTime? SelectedDate
		{
			get => this.DateTimeValue?.Date;
			set
			{
				if (value == this.SelectedDate)
					return;

				if (value.HasValue)
				{
					TimeSpan Time = this.SelectedTime ?? TimeSpan.Zero;
					this.pendingTime = null;
					this.DateTimeValue = value.Value.Date + new TimeSpan(Time.Hours, Time.Minutes, Time.Seconds);
				}
				else
				{
					this.pendingTime = this.DateTimeValue?.TimeOfDay;
					this.DateTimeValue = null;
				}
			}
		}

		/// <summary>
		/// Helper to get or set just the Time portion. Without a date, the time waits for one.
		/// </summary>
		public TimeSpan? SelectedTime
		{
			get => this.DateTimeValue?.TimeOfDay ?? this.pendingTime;
			set
			{
				// Binding feedback must not create a date nobody chose.
				if (value == this.SelectedTime)
					return;

				if (this.DateTimeValue is DateTime Current && value.HasValue)
					this.DateTimeValue = Current.Date + value.Value;
				else
				{
					this.pendingTime = value;
					this.OnPropertyChanged(nameof(this.SelectedTime));
				}
			}
		}
	}

	public partial class ObservableContractReferenceParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.ContractReferenceValue));
				this.OnPropertyChanged(nameof(this.HasContract));
				this.OnPropertyChanged(nameof(this.CanPasteId));
				this.OnPropertyChanged(nameof(this.ContractTitle));
				this.OnPropertyChanged(nameof(this.ContractSubtitle));
				_ = this.LoadReferencedContractAsync();
			}
		}

		/// <summary>
		/// Loads the title of a contract already selected in the parameter.
		/// </summary>
		/// <param name="Parameter">The contract reference to display.</param>
		public ObservableContractReferenceParameter(ContractReferenceParameter Parameter) : base(Parameter)
		{
			// The base constructor sets the initial value without raising a change notification.
			if (this.HasContract && !this.IsValueHidden)
				_ = this.LoadReferencedContractAsync();
		}

		public string ContractReferenceValue
		{
			get => this.Value?.ToString() ?? string.Empty;
			set => this.Value = value;
		}

		/// <summary>
		/// The chosen contract, as the phone has it, or null when it isn't on the phone.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ContractTitle))]
		[NotifyPropertyChangedFor(nameof(ContractSubtitle))]
		[NotifyPropertyChangedFor(nameof(RowValue))]
		private ContractModel? referencedContract;

		/// <summary>
		/// If the user chose to type or paste the contract's ID instead of choosing it from a list.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanPasteId))]
		private bool isPastingId;

		/// <summary>
		/// If a contract has been chosen.
		/// </summary>
		public bool HasContract => !string.IsNullOrEmpty(this.ContractReferenceValue);

		/// <summary>
		/// If "Paste ID" is offered: nothing is chosen, and the ID field isn't shown yet.
		/// </summary>
		public bool CanPasteId => !this.HasContract && !this.IsPastingId;

		/// <summary>
		/// If the contract can be created without choosing a contract here.
		/// </summary>
		public bool IsOptional => !((ContractReferenceParameter)this.Parameter).Required;

		/// <inheritdoc/>
		public override System.Windows.Input.ICommand? RowCommand => this.OpenContractCommand;

		/// <inheritdoc/>
		protected override bool IsRowValueMissing => !this.HasContract;

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.ContractTitle;

		/// <summary>
		/// The chosen contract's name, or its ID when the phone doesn't have it.
		/// </summary>
		public string ContractTitle => this.ReferencedContract?.DisplayName ?? this.ContractReferenceValue;

		/// <summary>
		/// The chosen contract's state and when it last changed, such as "Signed, 12 Nov", when the phone has it.
		/// </summary>
		public string ContractSubtitle
		{
			get
			{
				if (this.ReferencedContract is not ContractModel Model)
					return string.Empty;

				string[] Parts = [Model.StateText, Model.LastChangedText];
				return string.Join(", ", Parts.Where(Text => !string.IsNullOrEmpty(Text)));
			}
		}

		/// <summary>
		/// Looks up the chosen contract on the phone, so it can be shown by its name and state.
		/// </summary>
		private async Task LoadReferencedContractAsync()
		{
			string Id = this.ContractReferenceValue;
			ContractModel? Model = null;

			if (!string.IsNullOrEmpty(Id))
			{
				try
				{
					ContractReference? Row = await ServiceRef.ContractStore.GetAsync(Id);
					if (Row is not null)
						Model = new ContractModel(Row);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			MainThread.BeginInvokeOnMainThread(() =>
			{
				// A newer choice wins over a lookup that finished late.
				if (Id == this.ContractReferenceValue)
					this.ReferencedContract = Model;
			});
		}

		/// <summary>
		/// Shows the field where the user types or pastes the contract's ID.
		/// </summary>
		[RelayCommand]
		private void PasteId()
		{
			this.IsPastingId = true;
		}

		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenContract()
		{
			if (string.IsNullOrEmpty(this.ContractReferenceValue))
			{
				return;
			}
			try
			{
				await ServiceRef.ContractOrchestratorService.OpenContractAsync(this.ContractReferenceValue, null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task PickContractReferenceAsync()
		{
			try
			{
				TaskCompletionSource<Contract?> TaskCompletionSource = new();
				ContractPickerFilter Filter = new ContractPickerFilter((ContractReferenceParameter)this.Parameter);
				MyContractsNavigationArgs Args = new MyContractsNavigationArgs(ContractsListMode.Contracts, TaskCompletionSource, Filter);
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContractsPage), Args);
				Contract? Contract = await TaskCompletionSource.Task;

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Contract is null)
						return;
					this.ContractReferenceValue = Contract?.ContractId ?? string.Empty;
				});
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
			}
		}
	}

	// Class for ObservableGeoParameter
	public partial class ObservableGeoParameter : ObservableParameter
	{
		/// <summary>
		/// Notifies editor bindings when the underlying parameter value changes.
		/// </summary>
		/// <param name="Args">The property change notification.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.Value))
			{
				this.OnPropertyChanged(nameof(this.GeoValue));
				this.OnPropertyChanged(nameof(this.GeoString));
				this.OnPropertyChanged(nameof(this.GeoText));
				this.OnPropertyChanged(nameof(this.HasGeoValue));
				this.OnPropertyChanged(nameof(this.HasMap));
				this.OpenMapCommand.NotifyCanExecuteChanged();
			}

			if (Args.PropertyName is nameof(this.Value) or nameof(this.IsLoadingValue) or nameof(this.Description))
				this.OnPropertyChanged(nameof(this.GeoRowSpokenText));
		}

		/// <summary>
		/// If a place has been chosen.
		/// </summary>
		public bool HasGeoValue => this.GeoValue is not null;

		/// <summary>
		/// The place as degrees north or south and east or west, such as "59.3293° N, 18.0686° E", or that it isn't
		/// filled in.
		/// </summary>
		public string GeoText
		{
			get
			{
				if (this.GeoValue is not GeoPosition Position)
					return ServiceRef.Localizer[nameof(AppResources.ParameterNotSet)];

				CultureInfo Culture = CultureInfo.CurrentCulture;
				string Latitude = Math.Abs(Position.Latitude).ToString("0.0000", Culture) + "° " + (Position.Latitude < 0 ? "S" : "N");
				string Longitude = Math.Abs(Position.Longitude).ToString("0.0000", Culture) + "° " + (Position.Longitude < 0 ? "W" : "E");

				return Latitude + ", " + Longitude;
			}
		}

		/// <summary>
		/// If the place is where the contract applies.
		/// </summary>
		public bool IsContractLocation => ((GeoParameter)this.Parameter).ContractLocation;

		/// <summary>
		/// One corner of the area the place must be in, or null when the contract doesn't limit it.
		/// </summary>
		public GeoPosition? AreaMin => ((GeoParameter)this.Parameter).Min;

		/// <summary>
		/// The opposite corner of the area the place must be in, or null when the contract doesn't limit it.
		/// </summary>
		public GeoPosition? AreaMax => ((GeoParameter)this.Parameter).Max;

		/// <summary>
		/// If there is a map to show: a place has been chosen, or the contract limits it to an area.
		/// </summary>
		public bool HasMap => this.HasGeoValue || (this.AreaMin is not null && this.AreaMax is not null);

		/// <inheritdoc/>
		public override System.Windows.Input.ICommand? RowCommand => this.OpenMapCommand;

		/// <inheritdoc/>
		protected override string FormatRowValue() => this.GeoText;

		/// <summary>
		/// Opens a map where the user picks the place by moving the map under a pin.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task PickOnMapAsync()
		{
			try
			{
				GeoMapViewModel ViewModel = new(this.GeoValue, this.AreaMin, this.AreaMax);
				await ServiceRef.PopupService.PushAsync(new GeoMapPopup(ViewModel));

				GeoPosition? Picked = await ViewModel.Result;
				if (Picked is not null)
					MainThread.BeginInvokeOnMainThread(() => this.GeoValue = Picked);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// What screen readers say for the place's row in a list of the contract's values: what it is and the place, and that
		/// a tap opens the map, such as "Pick-up place, 59.3326° N, 18.0649° E, open map".
		/// </summary>
		public string GeoRowSpokenText => this.RowIsLink
			? ServiceRef.Localizer[nameof(AppResources.ContractDetailGeoSpoken), this.Label, this.RowValue]
			: this.Label + ", " + this.RowValue;

		/// <summary>
		/// Shows the place on the app's OpenStreetMap map, in a sheet that can copy and share it.
		/// </summary>
		[RelayCommand(CanExecute = nameof(HasGeoValue))]
		private Task OpenMapAsync()
		{
			if (this.GeoValue is not GeoPosition Position)
				return Task.CompletedTask;

			return ContractGeoSheet.ShowAsync(this.Label, Position, this.AreaMin, this.AreaMax);
		}

		/// <inheritdoc/>
		protected override ContractDetailFacts GetDetailFacts(bool IsCreating)
		{
			ContractDetailFacts Facts = base.GetDetailFacts(IsCreating);

			if (this.GeoValue is GeoPosition Position)
				Facts = Facts with { Place = (Position.Latitude, Position.Longitude) };

			return Facts;
		}

		public ObservableGeoParameter(GeoParameter parameter) : base(parameter)
		{
			this.InitializeValue(parameter.ObjectValue);
		}

		public GeoPosition? GeoValue
		{
			get => this.Value as GeoPosition;
			set => this.Value = value;
		}

		public string GeoString
		{
			get => this.GeoValue?.ToString() ?? string.Empty;
			set
			{
				if (GeoPosition.TryParse(value, out GeoPosition? GeoValue))
					this.Value = GeoValue;
				else
					this.Value = null;
			}
		}

		[ObservableProperty]
		bool isCheckinglocation;

		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SetCurrentLocationAsync()
		{
			try
			{
				MainThread.BeginInvokeOnMainThread(() => this.IsCheckinglocation = true);

				GeolocationRequest Request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10));
				Location? Location = await Geolocation.Default.GetLocationAsync(Request);

				if (Location is not null)
				{
					MainThread.BeginInvokeOnMainThread(() =>
					{
						this.GeoValue = new GeoPosition(Location.Latitude, Location.Longitude);
					});
				}
			}
			catch
			{
				// Ignore this case
				// Display an alert requesting permission
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertContractLocationNotFoundTitle)],
					ServiceRef.Localizer[nameof(AppResources.LocationError)]);
			}
			finally
			{
				MainThread.BeginInvokeOnMainThread(() => this.IsCheckinglocation = false);
			}
		}
	}
}
#endregion
