using System.Globalization;
using System.Text.Json;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// A question the server asks the owner of a thing: may someone connect to it, read it or control it. It is kept in the
	/// extras of the request's notification, so Needs you, the notification list and the access request page all read the
	/// same request.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The extras keys <see cref="QuestionKey"/>, <see cref="ThingKey"/>,
	/// <see cref="RemoteKey"/> and <see cref="RuleKey"/> are the ones the app's push rules put on a pushed request, so a push
	/// can be read too, with fewer details.
	/// </remarks>
	public sealed class ThingAccessRequest
	{
		/// <summary>
		/// The extra that holds the question: <see cref="ConnectQuestion"/>, <see cref="ReadQuestion"/> or
		/// <see cref="ControlQuestion"/>.
		/// </summary>
		public const string QuestionKey = "q";

		/// <summary>
		/// The extra that holds the thing's address.
		/// </summary>
		public const string ThingKey = "jid";

		/// <summary>
		/// The extra that holds the address of the one who asks.
		/// </summary>
		public const string RemoteKey = "remoteJid";

		/// <summary>
		/// The extra that holds the key the server gave the question. The answer must carry it.
		/// </summary>
		public const string RuleKey = "key";

		/// <summary>
		/// The extra that holds the address of the server that asked.
		/// </summary>
		public const string ServiceKey = "service";

		/// <summary>
		/// The extra that holds the node, for a thing behind another thing.
		/// </summary>
		public const string NodeIdKey = "nodeId";

		/// <summary>
		/// The extra that holds the node's source, for a thing behind another thing.
		/// </summary>
		public const string SourceIdKey = "sourceId";

		/// <summary>
		/// The extra that holds the node's partition, for a thing behind another thing.
		/// </summary>
		public const string PartitionKey = "partition";

		/// <summary>
		/// The extra that holds the kinds of values asked for, as a number: see <see cref="ThingReadingTypes"/>.
		/// </summary>
		public const string TypesKey = "types";

		/// <summary>
		/// The extra that holds the names of the values asked for, as a JSON array. Missing means all values.
		/// </summary>
		public const string FieldsKey = "fields";

		/// <summary>
		/// The extra that holds the names of the settings asked for, as a JSON array. Missing means all settings.
		/// </summary>
		public const string ParametersKey = "parameters";

		/// <summary>
		/// The extra that holds the address a pushed request says it came from, which the push rules take from the message.
		/// </summary>
		public const string SenderKey = "sender";

		/// <summary>
		/// The extra that holds the user tokens the one who asks showed, as a JSON array.
		/// </summary>
		public const string UserTokensKey = "userTokens";

		/// <summary>
		/// The extra that holds the service tokens the one who asks showed, as a JSON array.
		/// </summary>
		public const string ServiceTokensKey = "serviceTokens";

		/// <summary>
		/// The extra that holds the device tokens the one who asks showed, as a JSON array.
		/// </summary>
		public const string DeviceTokensKey = "deviceTokens";

		/// <summary>
		/// The question when someone asks to connect.
		/// </summary>
		public const string ConnectQuestion = "isFriend";

		/// <summary>
		/// The question when someone asks to read.
		/// </summary>
		public const string ReadQuestion = "canRead";

		/// <summary>
		/// The question when someone asks to control.
		/// </summary>
		public const string ControlQuestion = "canControl";

		/// <summary>
		/// Creates a request.
		/// </summary>
		/// <param name="Kind">What the one who asks wants to do.</param>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="RemoteJid">The address of the one who asks.</param>
		/// <param name="Key">The key the server gave the question.</param>
		public ThingAccessRequest(ThingAccessKind Kind, string ThingJid, string RemoteJid, string Key)
		{
			this.Kind = Kind;
			this.ThingJid = ThingJid;
			this.RemoteJid = RemoteJid;
			this.Key = Key;
		}

		/// <summary>
		/// What the one who asks wants to do.
		/// </summary>
		public ThingAccessKind Kind { get; }

		/// <summary>
		/// The thing's address.
		/// </summary>
		public string ThingJid { get; }

		/// <summary>
		/// The address of the one who asks.
		/// </summary>
		public string RemoteJid { get; }

		/// <summary>
		/// The key the server gave the question. The answer must carry it.
		/// </summary>
		public string Key { get; }

		/// <summary>
		/// The address of the server that asked, if known. The app keeps it with every question that came as a message; a
		/// pushed request does not say, so a request without it is a push copy.
		/// </summary>
		public string? ProvisioningService { get; init; }

		/// <summary>
		/// The address a pushed request says it came from, if it says. Only a push from the account's own provisioning service
		/// counts.
		/// </summary>
		public string? Sender { get; init; }

		/// <summary>
		/// If the request is a push copy: the push that told about the question while the phone was offline. It names only the
		/// question, the thing, the one who asks and the key, not the node, the kinds of values or the names asked for, so a
		/// request to read or control can only be answered from the message copy.
		/// </summary>
		public bool IsPushCopy => string.IsNullOrEmpty(this.ProvisioningService);

		/// <summary>
		/// If the request holds what an answer needs: every message copy, and the push copy of a request to connect, which has
		/// nothing more to tell.
		/// </summary>
		public bool CanBeAnswered => !this.IsPushCopy || this.Kind == ThingAccessKind.Connect;

		/// <summary>
		/// The node, for a thing behind another thing, or empty.
		/// </summary>
		public string NodeId { get; init; } = string.Empty;

		/// <summary>
		/// The node's source, for a thing behind another thing, or empty.
		/// </summary>
		public string SourceId { get; init; } = string.Empty;

		/// <summary>
		/// The node's partition, for a thing behind another thing, or empty.
		/// </summary>
		public string Partition { get; init; } = string.Empty;

		/// <summary>
		/// The kinds of values asked for, when someone asks to read.
		/// </summary>
		public ThingReadingTypes ReadingTypes { get; init; } = ThingReadingTypes.All;

		/// <summary>
		/// The names of the values asked for, when someone asks to read, or null for all values.
		/// </summary>
		public string[]? Fields { get; init; }

		/// <summary>
		/// The names of the settings asked for, when someone asks to control, or null for all settings.
		/// </summary>
		public string[]? Parameters { get; init; }

		/// <summary>
		/// The user tokens the one who asks showed, when they ask to read or control, or null.
		/// </summary>
		public string[]? UserTokens { get; init; }

		/// <summary>
		/// The service tokens the one who asks showed, when they ask to read or control, or null.
		/// </summary>
		public string[]? ServiceTokens { get; init; }

		/// <summary>
		/// The device tokens the one who asks showed, when they ask to read or control, or null.
		/// </summary>
		public string[]? DeviceTokens { get; init; }

		/// <summary>
		/// If the thing is a node behind another thing, rather than a thing of its own.
		/// </summary>
		public bool IsNode => this.NodeId.Length > 0 || this.SourceId.Length > 0 || this.Partition.Length > 0;

		/// <summary>
		/// The question, as the server and the push rules name it.
		/// </summary>
		public string Question => QuestionOf(this.Kind);

		/// <summary>
		/// The correlation ID of the request's notification: the question, the key and the one who asks. The key alone is
		/// not enough, because the server gives every request to read or control one thing the same key.
		/// </summary>
		public string CorrelationId => this.Question + "|" + this.Key + "|" + this.RemoteJid;

		/// <summary>
		/// Gets the question for a kind of request.
		/// </summary>
		/// <param name="Kind">The kind of request.</param>
		/// <returns>The question, as the server and the push rules name it.</returns>
		public static string QuestionOf(ThingAccessKind Kind)
		{
			return Kind switch
			{
				ThingAccessKind.Read => ReadQuestion,
				ThingAccessKind.Control => ControlQuestion,
				_ => ConnectQuestion
			};
		}

		/// <summary>
		/// Reads the kind of request from a question.
		/// </summary>
		/// <param name="Question">The question.</param>
		/// <param name="Kind">The kind of request, if the question is known.</param>
		/// <returns>If the question is known.</returns>
		public static bool TryParseQuestion(string? Question, out ThingAccessKind Kind)
		{
			switch (Question?.Trim())
			{
				case ConnectQuestion:
					Kind = ThingAccessKind.Connect;
					return true;

				case ReadQuestion:
					Kind = ThingAccessKind.Read;
					return true;

				case ControlQuestion:
					Kind = ThingAccessKind.Control;
					return true;

				default:
					Kind = ThingAccessKind.Connect;
					return false;
			}
		}

		/// <summary>
		/// Writes the request as notification extras, which <see cref="FromExtras"/> reads back.
		/// </summary>
		/// <returns>The extras.</returns>
		public Dictionary<string, string> ToExtras()
		{
			Dictionary<string, string> Extras = new()
			{
				[QuestionKey] = this.Question,
				[ThingKey] = this.ThingJid,
				[RemoteKey] = this.RemoteJid,
				[RuleKey] = this.Key
			};

			if (!string.IsNullOrEmpty(this.ProvisioningService))
				Extras[ServiceKey] = this.ProvisioningService;

			if (this.NodeId.Length > 0)
				Extras[NodeIdKey] = this.NodeId;

			if (this.SourceId.Length > 0)
				Extras[SourceIdKey] = this.SourceId;

			if (this.Partition.Length > 0)
				Extras[PartitionKey] = this.Partition;

			if (this.Kind == ThingAccessKind.Read)
			{
				Extras[TypesKey] = ((int)this.ReadingTypes).ToString(CultureInfo.InvariantCulture);

				if (this.Fields is not null)
					Extras[FieldsKey] = JsonSerializer.Serialize(this.Fields);
			}
			else if (this.Kind == ThingAccessKind.Control && this.Parameters is not null)
				Extras[ParametersKey] = JsonSerializer.Serialize(this.Parameters);

			if (this.Kind != ThingAccessKind.Connect)
			{
				AddNames(Extras, UserTokensKey, this.UserTokens);
				AddNames(Extras, ServiceTokensKey, this.ServiceTokens);
				AddNames(Extras, DeviceTokensKey, this.DeviceTokens);
			}

			return Extras;
		}

		/// <summary>
		/// Reads a request from a notification: from its extras, with the notification's entity as the one who asks when the
		/// extras do not say, as on a push.
		/// </summary>
		/// <param name="EntityId">The notification's entity. Someone who asks may be a service, whose address has no @.</param>
		/// <param name="Extras">The notification's extras, with keys compared ignoring case.</param>
		/// <returns>The request, or null if the notification does not hold one that can be answered: an access request stored
		/// before the app kept its details, or another kind of notification.</returns>
		public static ThingAccessRequest? FromExtras(string? EntityId, IReadOnlyDictionary<string, string> Extras)
		{
			if (!TryParseQuestion(ValueOf(Extras, QuestionKey), out ThingAccessKind Kind))
				return null;

			string? ThingJid = ValueOf(Extras, ThingKey);
			string? RemoteJid = ValueOf(Extras, RemoteKey) ?? NonEmpty(EntityId);
			string? Key = ValueOf(Extras, RuleKey);

			if (ThingJid is null || RemoteJid is null || Key is null)
				return null;

			ThingReadingTypes Types = ThingReadingTypes.All;
			if (int.TryParse(ValueOf(Extras, TypesKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out int Mask))
			{
				Types = (ThingReadingTypes)Mask & ThingReadingTypes.All;
				if (Types == ThingReadingTypes.None)
					Types = ThingReadingTypes.All;
			}

			return new ThingAccessRequest(Kind, ThingJid, RemoteJid, Key)
			{
				ProvisioningService = ValueOf(Extras, ServiceKey),
				Sender = ValueOf(Extras, SenderKey),
				NodeId = ValueOf(Extras, NodeIdKey) ?? string.Empty,
				SourceId = ValueOf(Extras, SourceIdKey) ?? string.Empty,
				Partition = ValueOf(Extras, PartitionKey) ?? string.Empty,
				ReadingTypes = Types,
				Fields = Kind == ThingAccessKind.Read ? NamesOf(ValueOf(Extras, FieldsKey)) : null,
				Parameters = Kind == ThingAccessKind.Control ? NamesOf(ValueOf(Extras, ParametersKey)) : null,
				UserTokens = Kind == ThingAccessKind.Connect ? null : NamesOf(ValueOf(Extras, UserTokensKey)),
				ServiceTokens = Kind == ThingAccessKind.Connect ? null : NamesOf(ValueOf(Extras, ServiceTokensKey)),
				DeviceTokens = Kind == ThingAccessKind.Connect ? null : NamesOf(ValueOf(Extras, DeviceTokensKey))
			};
		}

		/// <summary>
		/// Gets if an answer to this request, given to whom it applies, also answers another waiting request. A request always
		/// answers itself and its copies, such as its push, which does not say which node it is about. A request to connect
		/// answers no other: the server keeps a waiting rule for each one who asked to connect, which a wider answer does not
		/// change. An answer to read or control answers the requests about the same rule of everyone at the domain, when it
		/// applies to the domain, because the server checks the answers in order before it asks again. The server gives every
		/// request about one thing, or one node, the same key, so the key tells the rule.
		/// </summary>
		/// <param name="Other">The other request.</param>
		/// <param name="Scope">To whom the answer applies.</param>
		/// <returns>If the answer also answers the other request.</returns>
		public bool Answers(ThingAccessRequest Other, ThingAccessScope Scope)
		{
			return this.Answers(Other, Scope, null);
		}

		/// <summary>
		/// Gets if an answer to this request also answers another waiting request, as
		/// <see cref="Answers(ThingAccessRequest, ThingAccessScope)"/> does. An answer for a token also answers the requests about
		/// the same rule of everyone who shows that token.
		/// </summary>
		/// <param name="Other">The other request.</param>
		/// <param name="Scope">To whom the answer applies.</param>
		/// <param name="Token">The token the answer names, for a token scope, or null.</param>
		/// <returns>If the answer also answers the other request.</returns>
		public bool Answers(ThingAccessRequest Other, ThingAccessScope Scope, string? Token)
		{
			if (!this.IsAboutSameRule(Other))
				return false;

			bool SameCaller = string.Equals(BareJidOf(Other.RemoteJid), BareJidOf(this.RemoteJid), StringComparison.OrdinalIgnoreCase);

			if (SameCaller || this.Kind == ThingAccessKind.Connect)
				return SameCaller;

			return ThingAccessRules.Covers(Scope, Token, this.RemoteJid, Other);
		}

		/// <summary>
		/// Gets if another request is the same request, such as its push and its message: the same question with the same key,
		/// about the same thing, from the same one, from the same server when both say.
		/// </summary>
		/// <param name="Other">The other request.</param>
		/// <returns>If they are the same request.</returns>
		public bool IsSameAs(ThingAccessRequest Other)
		{
			return this.IsAboutSameRule(Other) &&
				string.Equals(BareJidOf(Other.RemoteJid), BareJidOf(this.RemoteJid), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if the server forgot this request when the owner reset a thing's access or released it, so the request no
		/// longer waits. See <see cref="ThingAccessRules.IsCleared"/>.
		/// </summary>
		/// <param name="Clearing">What the owner did.</param>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty for the whole thing.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <returns>If the request no longer waits.</returns>
		public bool IsClearedBy(ThingAccessClearing Clearing, string ThingJid, string NodeId, string SourceId, string Partition)
		{
			if (!string.Equals(BareJidOf(ThingJid), BareJidOf(this.ThingJid), StringComparison.OrdinalIgnoreCase))
				return false;

			bool WholeThing = string.IsNullOrEmpty(NodeId) && string.IsNullOrEmpty(SourceId) && string.IsNullOrEmpty(Partition);
			bool SameNode = string.Equals(this.NodeId, NodeId ?? string.Empty, StringComparison.Ordinal) &&
				string.Equals(this.SourceId, SourceId ?? string.Empty, StringComparison.Ordinal) &&
				string.Equals(this.Partition, Partition ?? string.Empty, StringComparison.Ordinal);

			return ThingAccessRules.IsCleared(Clearing, WholeThing, this.Kind, this.IsNode, SameNode, this.IsPushCopy);
		}

		/// <summary>
		/// Gets if another request is about the same rule on the server: the same question with the same key, about the same
		/// thing, from the same server when both say, and about the same node when both say which.
		/// </summary>
		/// <param name="Other">The other request.</param>
		/// <returns>If they are about the same rule.</returns>
		private bool IsAboutSameRule(ThingAccessRequest Other)
		{
			if (Other.Kind != this.Kind ||
				!string.Equals(Other.Key, this.Key, StringComparison.Ordinal) ||
				!string.Equals(BareJidOf(Other.ThingJid), BareJidOf(this.ThingJid), StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (!string.IsNullOrEmpty(Other.ProvisioningService) && !string.IsNullOrEmpty(this.ProvisioningService) &&
				!string.Equals(Other.ProvisioningService, this.ProvisioningService, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (Other.IsNode && this.IsNode &&
				(!string.Equals(Other.NodeId, this.NodeId, StringComparison.Ordinal) ||
				!string.Equals(Other.SourceId, this.SourceId, StringComparison.Ordinal) ||
				!string.Equals(Other.Partition, this.Partition, StringComparison.Ordinal)))
			{
				return false;
			}

			return true;
		}

		/// <summary>
		/// Gets the domain of an address: what follows the @, without a resource.
		/// </summary>
		/// <param name="Jid">The address.</param>
		/// <returns>The domain, or the whole address without a resource when it has no @.</returns>
		public static string DomainOf(string Jid)
		{
			string Bare = BareJidOf(Jid);
			int i = Bare.IndexOf('@');

			return i < 0 ? Bare : Bare[(i + 1)..];
		}

		/// <summary>
		/// Gets an address without its resource: the part before the first /.
		/// </summary>
		/// <param name="Jid">The address.</param>
		/// <returns>The address without a resource.</returns>
		public static string BareJidOf(string Jid)
		{
			int i = Jid.IndexOf('/');

			return i < 0 ? Jid.Trim() : Jid[..i].Trim();
		}

		/// <summary>
		/// Adds a list of names to the extras, as a JSON array, when there is one.
		/// </summary>
		/// <param name="Extras">The extras.</param>
		/// <param name="Key">The extra's key.</param>
		/// <param name="Names">The names, or null.</param>
		private static void AddNames(Dictionary<string, string> Extras, string Key, string[]? Names)
		{
			if (Names is not null && Names.Length > 0)
				Extras[Key] = JsonSerializer.Serialize(Names);
		}

		/// <summary>
		/// Reads a list of names, written as a JSON array of strings.
		/// </summary>
		/// <param name="Json">The list, or null.</param>
		/// <returns>The names, or null if there is no list or it can't be read.</returns>
		private static string[]? NamesOf(string? Json)
		{
			if (Json is null)
				return null;

			try
			{
				return JsonSerializer.Deserialize<string[]>(Json);
			}
			catch (JsonException)
			{
				return null;
			}
		}

		/// <summary>
		/// Gets a value from the extras.
		/// </summary>
		/// <param name="Extras">The extras.</param>
		/// <param name="Key">The value's key.</param>
		/// <returns>The value, trimmed, or null if it is missing or blank.</returns>
		private static string? ValueOf(IReadOnlyDictionary<string, string> Extras, string Key)
		{
			return Extras.TryGetValue(Key, out string? Value) ? NonEmpty(Value) : null;
		}

		/// <summary>
		/// Gets a text, trimmed, unless it is blank.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The trimmed text, or null if it is missing or blank.</returns>
		private static string? NonEmpty(string? Text)
		{
			return string.IsNullOrWhiteSpace(Text) ? null : Text.Trim();
		}
	}
}
