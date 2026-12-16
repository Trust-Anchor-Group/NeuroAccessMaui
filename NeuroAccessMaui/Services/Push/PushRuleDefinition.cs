using System.Security.Cryptography;
using System.Text;
using EDaler;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Notification;
using NeuroFeatures;
using Waher.Content;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Provisioning;
using Waher.Networking.XMPP.Push;

namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Describes a push notification rule to provision in the XMPP broker.
	/// </summary>
	public sealed class PushRuleDefinition
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="PushRuleDefinition"/> class.
		/// </summary>
		public PushRuleDefinition(MessageType messageType, string localName, string @namespace, string channel, string messageVariable, string patternScript, string contentScript)
		{
			this.MessageType = messageType;
			this.LocalName = localName;
			this.Namespace = @namespace;
			this.Channel = channel;
			this.MessageVariable = messageVariable;
			this.PatternScript = patternScript;
			this.ContentScript = contentScript;
		}

		/// <summary>
		/// XMPP message type the rule applies to.
		/// </summary>
		public MessageType MessageType { get; }

		/// <summary>
		/// Local name of the stanza element.
		/// </summary>
		public string LocalName { get; }

		/// <summary>
		/// Namespace of the stanza element.
		/// </summary>
		public string Namespace { get; }

		/// <summary>
		/// Push channel identifier.
		/// </summary>
		public string Channel { get; }

		/// <summary>
		/// Variable name for the stanza passed into the rule.
		/// </summary>
		public string MessageVariable { get; }

		/// <summary>
		/// Optional pattern script to filter matching stanzas.
		/// </summary>
		public string PatternScript { get; }

		/// <summary>
		/// Script that produces the transport-agnostic push payload forwarded to the broker.
		/// </summary>
		public string ContentScript { get; }
	}

	/// <summary>
	/// Provides the set of push rules to provision.
	/// </summary>
	/// <remarks>
	/// Every rule puts its title and body in the payload's <c>data</c> as <c>title</c> and <c>body</c>, besides <c>visual</c>.
	/// The broker sends <c>visual</c> as the notification part of the push, which a tap on a notification the phone showed
	/// does not carry, and which Android does not hand to the app while it runs in the background. Keys of <c>context</c>
	/// and <c>data</c> become keys of the push's own data, so none of them may be a name Firebase reserves: <c>from</c>,
	/// <c>notification</c>, <c>message_type</c>, or a name starting with <c>google</c> or <c>gcm</c>. Firebase rejects a
	/// push that uses one.
	/// </remarks>
	public static class PushRuleDefinitions
	{
		/// <summary>
		/// Builds the rules, with their texts in the app's current language.
		/// </summary>
		/// <returns>The rules.</returns>
		public static IReadOnlyList<PushRuleDefinition> Build()
		{
			List<PushRuleDefinition> Definitions = new();

			string NotificationChatTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationChatTitle)]);
			string NotificationChatBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationChatBody)]);
			string NotificationPetitionIdentityTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionIdentityTitle)]);
			string NotificationPetitionIdentityBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionIdentityBody)]);
			string NotificationPetitionContractTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionContractTitle)]);
			string NotificationPetitionContractBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionContractBody)]);
			string NotificationPetitionSignatureTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionSignatureTitle)]);
			string NotificationPetitionSignatureBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPetitionSignatureBody)]);
			string NotificationIdentityApprovedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityApprovedTitle)]);
			string NotificationIdentityApprovedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityApprovedBody)]);
			string NotificationIdentityObsoletedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityObsoletedTitle)]);
			string NotificationIdentityObsoletedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityObsoletedBody)]);
			string NotificationIdentityRejectedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityRejectedTitle)]);
			string NotificationIdentityRejectedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityRejectedBody)]);
			string NotificationIdentityCompromisedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityCompromisedTitle)]);
			string NotificationIdentityCompromisedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationIdentityCompromisedBody)]);
			string NotificationContractCreatedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractCreatedTitle)]);
			string NotificationContractCreatedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractCreatedBody)]);
			string NotificationContractSignedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractSignedTitle)]);
			string NotificationContractSignedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractSignedBody)]);
			string NotificationContractUpdatedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractUpdatedTitle)]);
			string NotificationContractUpdatedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractUpdatedBody)]);
			string NotificationContractDeletedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractDeletedTitle)]);
			string NotificationContractDeletedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractDeletedBody)]);
			string NotificationContractProposalTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractProposalTitle)]);
			string NotificationContractProposalBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationContractProposalBody)]);
			string NotificationBalanceUpdatedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationBalanceUpdatedTitle)]);
			string NotificationBalanceUpdatedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationBalanceUpdatedBody)]);
			string NotificationTokenAddedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationTokenAddedTitle)]);
			string NotificationTokenAddedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationTokenAddedBody)]);
			string NotificationTokenRemovedTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationTokenRemovedTitle)]);
			string NotificationTokenRemovedBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationTokenRemovedBody)]);
			string NotificationPresenceAccessTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPresenceAccessTitle)]);
			string NotificationPresenceAccessBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationPresenceAccessBody)]);
			string NotificationReadAccessTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationReadAccessTitle)]);
			string NotificationReadAccessBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationReadAccessBody)]);
			string NotificationControlAccessTitle = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationControlAccessTitle)]);
			string NotificationControlAccessBody = JSON.Encode(ServiceRef.Localizer[nameof(AppResources.NotificationControlAccessBody)]);

			Definitions.Add(new PushRuleDefinition(
				MessageType.Chat,
				string.Empty,
				string.Empty,
				Constants.PushChannels.Messages,
				"Stanza",
				string.Empty,
				Script(
					"FromJid:=GetAttribute(Stanza,'from');",
					"ToJid:=GetAttribute(Stanza,'to');",
					"FriendlyName:=RosterName(ToJid,FromJid);",
					"Content:=GetElement(Stanza,'content');",
					$"TitleText:='{NotificationChatTitle}';",
					$"BodyText:='{NotificationChatBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenChat}', 'entityId': FromJid, 'correlationId': FromJid }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Messages}' }},",
					"'delivery': { 'priority': 'High', 'silent': false },",
					"'context': { 'fromJid': FromJid, 'toJid': ToJid, 'rosterName': FriendlyName },",
					"'data': { 'title': TitleText, 'body': BodyText, 'isObject': exists(Content) and !empty(Markdown:= InnerText(Content)) and (Left(Markdown,2)='![' or (Left(Markdown,3)='```' and Right(Markdown,3)='```')) }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"petitionIdentityMsg",
				ContractsClient.NamespaceLegalIdentitiesCurrent,
				Constants.PushChannels.Petitions,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'petitionIdentityMsg');",
					"ToJid:=GetAttribute(Stanza,'to');",
					"FromJid:=GetAttribute(E,'from');",
					"PetitionId:=GetAttribute(E,'pid');",
					"FriendlyName:=RosterName(ToJid,FromJid);",
					$"TitleText:='{NotificationPetitionIdentityTitle}';",
					$"BodyText:='{NotificationPetitionIdentityBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenPetition}', 'entityId': FromJid, 'correlationId': PetitionId }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Petitions}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'fromJid': FromJid, 'toJid': ToJid, 'rosterName': FriendlyName },",
					"'data': { 'title': TitleText, 'body': BodyText, 'petitionId': PetitionId, 'requestedIdentityId': GetAttribute(E,'id'), 'purpose': GetAttribute(E,'purpose') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"petitionContractMsg",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Petitions,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'petitionContractMsg');",
					"ToJid:=GetAttribute(Stanza,'to');",
					"FromJid:=GetAttribute(E,'from');",
					"PetitionId:=GetAttribute(E,'pid');",
					"FriendlyName:=RosterName(ToJid,FromJid);",
					$"TitleText:='{NotificationPetitionContractTitle}';",
					$"BodyText:='{NotificationPetitionContractBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenPetition}', 'entityId': FromJid, 'correlationId': PetitionId }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Petitions}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'fromJid': FromJid, 'toJid': ToJid, 'rosterName': FriendlyName },",
					"'data': { 'title': TitleText, 'body': BodyText, 'petitionId': PetitionId, 'contractId': GetAttribute(E,'id'), 'purpose': GetAttribute(E,'purpose') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"petitionSignatureMsg",
				ContractsClient.NamespaceLegalIdentitiesCurrent,
				Constants.PushChannels.Petitions,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'petitionSignatureMsg');",
					"ToJid:=GetAttribute(Stanza,'to');",
					"FromJid:=GetAttribute(E,'from');",
					"FriendlyName:=RosterName(ToJid,FromJid);",
					$"TitleText:='{NotificationPetitionSignatureTitle}';",
					$"BodyText:='{NotificationPetitionSignatureBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenProfile}', 'entityId': FromJid, 'correlationId': GetAttribute(E,'petitionId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Petitions}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'fromJid': FromJid, 'toJid': ToJid, 'rosterName': FriendlyName },",
					"'data': { 'title': TitleText, 'body': BodyText, 'petitionId': GetAttribute(E,'petitionId') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"identity",
				ContractsClient.NamespaceLegalIdentitiesCurrent,
				Constants.PushChannels.Identities,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'identity');",
					"Status:=GetElement(E,'status');",
					"State:=GetAttribute(Status,'state');",
					"if (State='Approved') then",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationIdentityApprovedTitle}', 'body': '{NotificationIdentityApprovedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenIdentity}', navigationTarget: '{NotificationAction.OpenIdentity}', 'entityId': GetAttribute(E,'id'), 'correlationId': GetAttribute(E,'id') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Identities}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'provider': GetAttribute(Status,'provider') },",
					$"'data': {{ 'title': '{NotificationIdentityApprovedTitle}', 'body': '{NotificationIdentityApprovedBody}', 'legalId': GetAttribute(E,'id'), 'state': State, 'validFrom': GetAttribute(Status,'from'), 'validTo': GetAttribute(Status,'to') }}",
					"}",
					"else if (State='Obsoleted') then",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationIdentityObsoletedTitle}', 'body': '{NotificationIdentityObsoletedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenIdentity}', navigationTarget: '{NotificationAction.OpenIdentity}', 'entityId': GetAttribute(E,'id'), 'correlationId': GetAttribute(E,'id') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Identities}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'provider': GetAttribute(Status,'provider') },",
					$"'data': {{ 'title': '{NotificationIdentityObsoletedTitle}', 'body': '{NotificationIdentityObsoletedBody}', 'legalId': GetAttribute(E,'id'), 'state': State, 'validFrom': GetAttribute(Status,'from'), 'validTo': GetAttribute(Status,'to') }}",
					"}",
					"else if (State='Rejected') then",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationIdentityRejectedTitle}', 'body': '{NotificationIdentityRejectedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenIdentity}', navigationTarget: '{NotificationAction.OpenIdentity}', 'entityId': GetAttribute(E,'id'), 'correlationId': GetAttribute(E,'id') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Identities}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'provider': GetAttribute(Status,'provider') },",
					$"'data': {{ 'title': '{NotificationIdentityRejectedTitle}', 'body': '{NotificationIdentityRejectedBody}', 'legalId': GetAttribute(E,'id'), 'state': State, 'validFrom': GetAttribute(Status,'from'), 'validTo': GetAttribute(Status,'to') }}",
					"}",
					"else if (State='Compromised') then",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationIdentityCompromisedTitle}', 'body': '{NotificationIdentityCompromisedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenIdentity}', navigationTarget: '{NotificationAction.OpenIdentity}', 'entityId': GetAttribute(E,'id'), 'correlationId': GetAttribute(E,'id') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Identities}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'provider': GetAttribute(Status,'provider') },",
					$"'data': {{ 'title': '{NotificationIdentityCompromisedTitle}', 'body': '{NotificationIdentityCompromisedBody}', 'legalId': GetAttribute(E,'id'), 'state': State, 'validFrom': GetAttribute(Status,'from'), 'validTo': GetAttribute(Status,'to') }}",
					"}",
					"else",
					"null")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"contractCreated",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Contracts,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'contractCreated');",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationContractCreatedTitle}', 'body': '{NotificationContractCreatedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenContract}', 'entityId': GetAttribute(E,'contractId'), 'correlationId': GetAttribute(E,'contractId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Contracts}' }},",
					"'delivery': { 'priority': 'High' },",
					$"'data': {{ 'title': '{NotificationContractCreatedTitle}', 'body': '{NotificationContractCreatedBody}', 'contractId': GetAttribute(E,'contractId') }}",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"contractSigned",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Contracts,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'contractSigned');",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationContractSignedTitle}', 'body': '{NotificationContractSignedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenContract}', 'entityId': GetAttribute(E,'contractId'), 'correlationId': GetAttribute(E,'contractId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Contracts}' }},",
					"'delivery': { 'priority': 'High' },",
					$"'data': {{ 'title': '{NotificationContractSignedTitle}', 'body': '{NotificationContractSignedBody}', 'contractId': GetAttribute(E,'contractId'), 'legalId': GetAttribute(E,'legalId') }}",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"contractUpdated",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Contracts,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'contractUpdated');",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationContractUpdatedTitle}', 'body': '{NotificationContractUpdatedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenContract}', 'entityId': GetAttribute(E,'contractId'), 'correlationId': GetAttribute(E,'contractId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Contracts}' }},",
					"'delivery': { 'priority': 'High' },",
					$"'data': {{ 'title': '{NotificationContractUpdatedTitle}', 'body': '{NotificationContractUpdatedBody}', 'contractId': GetAttribute(E,'contractId') }}",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"contractDeleted",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Contracts,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'contractDeleted');",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					$"'visual': {{ 'title': '{NotificationContractDeletedTitle}', 'body': '{NotificationContractDeletedBody}' }},",
					$"'action': {{ 'type': '{NotificationAction.OpenContract}', 'entityId': GetAttribute(E,'contractId'), 'correlationId': GetAttribute(E,'contractId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Contracts}' }},",
					"'delivery': { 'priority': 'High' },",
					$"'data': {{ 'title': '{NotificationContractDeletedTitle}', 'body': '{NotificationContractDeletedBody}', 'contractId': GetAttribute(E,'contractId') }}",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"contractProposal",
				ContractsClient.NamespaceSmartContractsCurrent,
				Constants.PushChannels.Contracts,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'contractProposal');",
					$"TitleText:='{NotificationContractProposalTitle}';",
					$"BodyText:='{NotificationContractProposalBody}';",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenContract}', 'entityId': GetAttribute(E,'contractId'), 'correlationId': GetAttribute(E,'contractId') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Contracts}' }},",
					"'delivery': { 'priority': 'High' },",
					"'data': { 'title': TitleText, 'body': BodyText, 'contractId': GetAttribute(E,'contractId'), 'role': GetAttribute(E,'role'), 'message': GetAttribute(E,'message'), 'fromJid': GetAttribute(Stanza,'from'), 'kind': 'invitation' }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"balance",
				EDalerClient.NamespaceEDaler,
				Constants.PushChannels.EDaler,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'balance');",
					$"TitleText:='{NotificationBalanceUpdatedTitle}';",
					$"BodyText:='{NotificationBalanceUpdatedBody}';",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenBalance}', 'entityId': GetAttribute(E,'currency'), 'correlationId': GetAttribute(E,'currency') }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.EDaler}' }},",
					"'delivery': { 'priority': 'High' },",
					"'data': { 'title': TitleText, 'body': BodyText, 'amount': Num(GetAttribute(E,'amount')), 'currency': GetAttribute(E,'currency'), 'timestamp': DateTime(GetAttribute(E,'timestamp')) }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"tokenAdded",
				NeuroFeaturesClient.NamespaceNeuroFeatures,
				Constants.PushChannels.Tokens,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'tokenAdded');",
					"E2:=GetElement(E,'token');",
					"TokenId:=GetAttribute(E2,'id');",
					"TokenName:=GetAttribute(E2,'friendlyName');",
					$"TitleText:='{NotificationTokenAddedTitle}';",
					$"BodyText:=(if empty(TokenName) then '{NotificationTokenAddedBody}' else TokenName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenToken}', 'entityId': TokenId, 'correlationId': TokenId }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Tokens}' }},",
					"'delivery': { 'priority': 'High' },",
					"'data': { 'title': TitleText, 'body': BodyText, 'tokenId': TokenId, 'value': Num(GetAttribute(E2,'value')), 'currency': GetAttribute(E2,'currency') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"tokenRemoved",
				NeuroFeaturesClient.NamespaceNeuroFeatures,
				Constants.PushChannels.Tokens,
				"Stanza",
				string.Empty,
				Script(
					"E:=GetElement(Stanza,'tokenRemoved');",
					"E2:=GetElement(E,'token');",
					"TokenId:=GetAttribute(E2,'id');",
					"TokenName:=GetAttribute(E2,'friendlyName');",
					$"TitleText:='{NotificationTokenRemovedTitle}';",
					$"BodyText:=(if empty(TokenName) then '{NotificationTokenRemovedBody}' else TokenName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenToken}', 'entityId': TokenId, 'correlationId': TokenId }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Tokens}' }},",
					"'delivery': { 'priority': 'High' },",
					"'data': { 'title': TitleText, 'body': BodyText, 'tokenId': TokenId, 'value': Num(GetAttribute(E2,'value')), 'currency': GetAttribute(E2,'currency') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"isFriend",
				ProvisioningClient.NamespaceProvisioningOwnerCurrent,
				Constants.PushChannels.Provisioning,
				"Stanza",
				string.Empty,
				Script(
					"ToJid:=GetAttribute(Stanza,'to');",
					"E:=GetElement(Stanza,'isFriend');",
					"RemoteJid:=GetAttribute(E,'remoteJid');",
					"FriendlyName:=RosterName(ToJid,RemoteJid);",
					$"TitleText:='{NotificationPresenceAccessTitle}';",
					$"BodyText:='{NotificationPresenceAccessBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenPresenceRequest}', 'entityId': RemoteJid }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Provisioning}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'toJid': ToJid, 'remoteJid': RemoteJid },",
					"'data': { 'title': TitleText, 'body': BodyText, 'remoteJid': RemoteJid, 'jid': GetAttribute(E,'jid'), 'key': GetAttribute(E,'key'), 'q': 'isFriend', 'sender': GetAttribute(Stanza,'from') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"canRead",
				ProvisioningClient.NamespaceProvisioningOwnerCurrent,
				Constants.PushChannels.Provisioning,
				"Stanza",
				string.Empty,
				Script(
					"ToJid:=GetAttribute(Stanza,'to');",
					"E:=GetElement(Stanza,'canRead');",
					"RemoteJid:=GetAttribute(E,'remoteJid');",
					"FriendlyName:=RosterName(ToJid,RemoteJid);",
					$"TitleText:='{NotificationReadAccessTitle}';",
					$"BodyText:='{NotificationReadAccessBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenPresenceRequest}', 'entityId': RemoteJid }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Provisioning}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'toJid': ToJid, 'remoteJid': RemoteJid },",
					"'data': { 'title': TitleText, 'body': BodyText, 'remoteJid': RemoteJid, 'jid': GetAttribute(E,'jid'), 'key': GetAttribute(E,'key'), 'q': 'canRead', 'sender': GetAttribute(Stanza,'from') }",
					"}")));

			Definitions.Add(new PushRuleDefinition(
				MessageType.Normal,
				"canControl",
				ProvisioningClient.NamespaceProvisioningOwnerCurrent,
				Constants.PushChannels.Provisioning,
				"Stanza",
				string.Empty,
				Script(
					"ToJid:=GetAttribute(Stanza,'to');",
					"E:=GetElement(Stanza,'canControl');",
					"RemoteJid:=GetAttribute(E,'remoteJid');",
					"FriendlyName:=RosterName(ToJid,RemoteJid);",
					$"TitleText:='{NotificationControlAccessTitle}';",
					$"BodyText:='{NotificationControlAccessBody}';",
					"TitleText:=Replace(TitleText,'{0}',FriendlyName);",
					"{",
					"'payloadKind': 'PushNotificationPayload',",
					"'payloadVersion': 1,",
					"'visual': { 'title': TitleText, 'body': BodyText },",
					$"'action': {{ 'type': '{NotificationAction.OpenPresenceRequest}', 'entityId': RemoteJid }},",
					$"'channel': {{ 'channelId': '{Constants.PushChannels.Provisioning}' }},",
					"'delivery': { 'priority': 'High' },",
					"'context': { 'toJid': ToJid, 'remoteJid': RemoteJid },",
					"'data': { 'title': TitleText, 'body': BodyText, 'remoteJid': RemoteJid, 'jid': GetAttribute(E,'jid'), 'key': GetAttribute(E,'key'), 'q': 'canControl', 'sender': GetAttribute(Stanza,'from') }",
					"}")));

			return Definitions;
		}

		/// <summary>
		/// Computes a hash of a set of rules, which changes whenever a rule or one of its texts does.
		/// </summary>
		/// <param name="Rules">The rules.</param>
		/// <returns>The hash, in hexadecimal.</returns>
		public static string ComputeHash(IEnumerable<PushRuleDefinition> Rules)
		{
			StringBuilder Builder = new();

			foreach (PushRuleDefinition Rule in Rules)
			{
				Builder.Append(Rule.MessageType.ToString());
				Builder.Append('|');
				Builder.Append(Rule.LocalName);
				Builder.Append('|');
				Builder.Append(Rule.Namespace);
				Builder.Append('|');
				Builder.Append(Rule.Channel);
				Builder.Append('|');
				Builder.Append(Rule.MessageVariable);
				Builder.Append('|');
				Builder.Append(Rule.PatternScript);
				Builder.Append('|');
				Builder.Append(Rule.ContentScript);
				Builder.AppendLine();
			}

			byte[] Bytes = Encoding.UTF8.GetBytes(Builder.ToString());
			byte[] Hash = SHA256.HashData(Bytes);
			return Convert.ToHexString(Hash);
		}

		private static string Script(params string[] lines) => string.Join('\n', lines);
	}
}
