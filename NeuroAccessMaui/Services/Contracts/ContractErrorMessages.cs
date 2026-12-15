using System.Globalization;
using System.Reflection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Script.Model;

namespace NeuroAccessMaui.Services.Contracts
{
	/// <summary>
	/// Turns exceptions from contract actions into one localized message for the user.
	/// </summary>
	/// <remarks>
	/// Server refusals are matched on the stable English texts the Neuron sends, by prefix.
	/// Unrecognized responses stay in the log and support details.
	/// </remarks>
	public static class ContractErrorMessages
	{
		private const string NotOpenYetPrefix = "Contract will be open for signatures after ";
		private const string SigningClosedPrefix = "Contract closed for signatures as of ";
		private const string UtcSuffix = "(UTC)";

		/// <summary>
		/// Server and client texts that map directly to a resource key, matched by prefix.
		/// </summary>
		private static readonly (string Prefix, string Key)[] fixedTexts =
		[
			("No more signatures of specified role allowed.", nameof(AppResources.ContractErrorRoleFull)),
			("No such role defined in contract.", nameof(AppResources.ContractErrorNoSuchRole)),
			("Legal identity not in explicitly defined list of parts in contract.", nameof(AppResources.ContractErrorNotAPart)),
			("Not a part in the contract.", nameof(AppResources.ContractErrorNotAPart)),
			("No approved legal identity available on this device", nameof(AppResources.ContractErrorNoKeysOnDevice)),
			("Private keys are not available on this device", nameof(AppResources.ContractErrorNoKeysOnDevice)),
			("Only the creator can", nameof(AppResources.ContractErrorCreatorOnly)),
			("Contract cannot be deleted before its required archivation period expires.", nameof(AppResources.ContractErrorArchivePeriod)),
			("Contract is legally binding and cannot be", nameof(AppResources.ContractErrorBinding)),
			("Your role cannot revoke signature/consent.", nameof(AppResources.ContractErrorCannotRevoke)),
			("Contract is a template only, and cannot be signed.", nameof(AppResources.ContractErrorTemplateOnly)),
			("Contract is obsoleted.", nameof(AppResources.ContractErrorObsoleted)),
			("Contract is deleted.", nameof(AppResources.ContractErrorDeleted)),
			("Contract proposal has failed.", nameof(AppResources.ContractErrorFailed)),
			("Contract proposal has been rejected.", nameof(AppResources.ContractErrorRejected)),
			("Contract is not yet approved to be signed.", nameof(AppResources.ContractErrorNotApproved)),
			("Contract not found.", nameof(AppResources.ContractErrorNotFound))
		];

		/// <summary>
		/// Gets a localized message for an exception raised by a contract action.
		/// </summary>
		/// <param name="Error">The exception that was raised.</param>
		/// <returns>A localized message to show to the user.</returns>
		public static string GetMessage(Exception Error)
		{
			return GetMessage(Error, null);
		}

		/// <summary>
		/// Gets a localized message for an exception raised by a contract action.
		/// </summary>
		/// <param name="Error">The exception that was raised.</param>
		/// <param name="Contract">The contract the action was performed on, if known. Its signing window is shown in local time.</param>
		/// <param name="SigningRole">The role being signed, if this was a signing request.</param>
		/// <returns>A localized message to show to the user.</returns>
		public static string GetMessage(Exception Error, Contract? Contract, string? SigningRole = null)
		{
			Exception Inner = Unwrap(Error);

			if (Inner is TimeoutException or RemoteServerTimeoutException)
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorNoReply)];

			string Text = Inner.Message?.Trim() ?? string.Empty;

			// The server turned the account off while the session stayed open. The app shows that everywhere.
			if (ServerRefusalText.IsAccountDisabled(Text))
			{
				_ = ServiceRef.XmppService.NoteAccountTurnedOffAsync(Text);
				return ServiceRef.Localizer[nameof(AppResources.ServerTurnedOffBar)];
			}

			if (Text.StartsWith(NotOpenYetPrefix, StringComparison.Ordinal))
			{
				string When = FormatWindowTime(Contract?.SignAfter, Text, NotOpenYetPrefix);
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorNotOpenYet), When];
			}

			if (Text.StartsWith(SigningClosedPrefix, StringComparison.Ordinal))
			{
				string When = FormatWindowTime(Contract?.SignBefore, Text, SigningClosedPrefix);
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorSigningClosed), When];
			}

			if (ServerRefusalText.MissingIdProperty(Text) is string Property)
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorMissingProperty), ContractSigningGuard.DetailLabel(Property)];

			if (ServerRefusalText.InvalidContractParameter(Text) is string Name)
			{
				Parameter? Field = Contract?.Parameters?.FirstOrDefault(Item => Item.Name == Name);
				if (Contract is null || Field is null)
					return ServiceRef.Localizer[nameof(AppResources.ContractErrorTryLater)];

				if (Field is CalcParameter or RoleParameter)
					return DescribeIdOrCalculationError(Contract, Field, SigningRole);

				string Label = ObservableParameter.LabelOf(null, Field.Guide, Field.Name);
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorInvalidParameter), Label];
			}

			foreach ((string Prefix, string Key) in fixedTexts)
			{
				if (Text.StartsWith(Prefix, StringComparison.Ordinal))
					return ServiceRef.Localizer[Key];
			}

			if (Inner is ItemNotFoundException)
				return ServiceRef.Localizer[nameof(AppResources.ContractErrorNotFound)];

			if (Inner is not StanzaExceptionException && !ServiceRef.NetworkService.IsOnline)
				return ServiceRef.Localizer[nameof(AppResources.AlertContractOfflineBody)];

			return ServiceRef.Localizer[nameof(AppResources.ContractErrorTryLater)];
		}

		// An optional ID detail may be used in a calculation with a fallback. Only check it if that calculation failed.
		private static string DescribeIdOrCalculationError(Contract Contract, Parameter Field, string? SigningRole)
		{
			string Retry = ServiceRef.Localizer[nameof(AppResources.ContractErrorTryLater)];
			if (SigningRole is null || ServiceRef.TagProfile.LegalIdentity is not LegalIdentity Identity)
				return Retry;

			int Index = (Contract.ClientSignatures?.Count(Signature => Signature.Role == SigningRole) ?? 0) + 1;
			HashSet<string> Inputs = new(StringComparer.Ordinal);
			if (Field is CalcParameter Calculation)
			{
				try
				{
					// Inspect variable references without evaluating contract code or matching quoted text.
					Calculation.Parsed.ForAll((ScriptNode Node, out ScriptNode? Replacement, object State) =>
					{
						Replacement = null;
						if (Node is VariableReference Reference)
							Inputs.Add(Reference.VariableName);

						return true;
					}, null, SearchMethod.TreeOrder);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					return Retry;
				}
			}

			foreach (RoleParameter Detail in Contract.Parameters.OfType<RoleParameter>())
			{
				if (Detail.Role != SigningRole || Detail.Index != Index || (Detail != Field && !Inputs.Contains(Detail.Name)))
					continue;

				string Label = ContractSigningGuard.DetailLabel(Detail.Property);
				if (ContractSigningGuard.GetShownValue(Identity, Detail) is null)
					return ServiceRef.Localizer[nameof(AppResources.ContractErrorMissingProperty), Label];

				if (Detail == Field)
					return ServiceRef.Localizer[nameof(AppResources.ContractErrorInvalidIdDetail), Label];
			}

			return Retry;
		}

		/// <summary>
		/// Gets the exception that carries the actual error, skipping wrappers added by tasks and reflection.
		/// </summary>
		/// <param name="Error">The exception that was raised.</param>
		/// <returns>The innermost relevant exception.</returns>
		private static Exception Unwrap(Exception Error)
		{
			Exception Result = Error;

			while (true)
			{
				if (Result is AggregateException Aggregate && Aggregate.InnerExceptions.Count > 0)
					Result = Aggregate.InnerExceptions[0];
				else if (Result is TargetInvocationException Invocation && Invocation.InnerException is not null)
					Result = Invocation.InnerException;
				else
					return Result;
			}
		}

		/// <summary>
		/// Formats a signing window time for the user. Uses the contract's own time in local time when known,
		/// and otherwise the UTC time from the server's text.
		/// </summary>
		/// <param name="Time">The time from the contract, if known.</param>
		/// <param name="Text">The server's error text.</param>
		/// <param name="Prefix">The prefix that precedes the time in the server's text.</param>
		/// <returns>The time as text.</returns>
		private static string FormatWindowTime(DateTime? Time, string Text, string Prefix)
		{
			if (Time.HasValue)
				return Time.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

			string ServerTime = Text[Prefix.Length..];
			if (ServerTime.EndsWith(UtcSuffix, StringComparison.Ordinal))
				ServerTime = ServerTime[..^UtcSuffix.Length].Trim() + " UTC";

			return ServerTime.Trim();
		}
	}
}
