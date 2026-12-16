using System.Xml;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Pages.Forms;

namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// Decides what the user is told after the app sent the changes made in a thing's control form: that they were applied,
	/// that the owner allowed only some, that the thing refused a value, that the user may not change the thing, that the form
	/// is out of date, or that the thing could not be reached. Also reads the thing's answer: the nodes and parameters the
	/// owner allowed, the error condition and the refused parameters.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or Waher types, so unit tests can link it. The thing applies the parameters one by one and stops
	/// at the first it can't set, without undoing those before it, so a refused value means some changes may already be
	/// applied. A parameter or node the thing no longer has gives item-not-found: the form is out of date, and sending it again
	/// can't help. The element names are those of the control protocol, as the library and the server write them.
	/// </remarks>
	public static class ThingControlRules
	{
		/// <summary>
		/// The namespace of the error conditions of XMPP stanzas.
		/// </summary>
		private const string stanzaNamespace = "urn:ietf:params:xml:ns:xmpp-stanzas";

		/// <summary>
		/// The error condition that means the thing no longer has the node or a parameter of the form.
		/// </summary>
		private const string outOfDateCondition = "item-not-found";

		/// <summary>
		/// The namespaces of the control protocol, in which the thing names a refused parameter.
		/// </summary>
		private static readonly string[] controlNamespaces = ["urn:nf:iot:ctr:1.0", "urn:ieee:iot:ctr:1.0"];

		/// <summary>
		/// The error conditions that mean the user may not change the thing.
		/// </summary>
		private static readonly string[] forbiddenConditions = ["forbidden", "not-authorized"];

		/// <summary>
		/// The error conditions that mean the thing could not be reached.
		/// </summary>
		private static readonly string[] unreachableConditions = ["recipient-unavailable", "service-unavailable",
			"remote-server-not-found", "remote-server-timeout", "gone"];

		/// <summary>
		/// Decides what the user is told about the changes sent.
		/// </summary>
		/// <param name="Reply">What came back.</param>
		/// <param name="SentVars">The variables of the fields the user changed, which were sent.</param>
		/// <returns>What the user is told.</returns>
		public static ThingControlOutcome Decide(ThingControlReply Reply, IReadOnlyList<string> SentVars)
		{
			if (Reply.NoAnswer)
				return Unreachable(SentVars.Count);

			if (Reply.Ok)
				return Accepted(Reply, SentVars);

			if (IsForbidden(Reply.ErrorCondition))
			{
				return new ThingControlOutcome
				{
					Kind = ThingControlOutcomeKind.Forbidden,
					TitleKey = nameof(AppResources.ThingControlForbidden),
					SentCount = SentVars.Count
				};
			}

			if (IsOutOfDate(Reply.ErrorCondition))
			{
				return new ThingControlOutcome
				{
					Kind = ThingControlOutcomeKind.OutOfDate,
					TextKey = nameof(AppResources.ThingControlOutOfDate),
					SentCount = SentVars.Count
				};
			}

			if (IsUnreachable(Reply.ErrorCondition))
				return Unreachable(SentVars.Count);

			if (Reply.ParamErrors.Count > 0)
			{
				return new ThingControlOutcome
				{
					Kind = ThingControlOutcomeKind.NotAccepted,
					TextKey = nameof(AppResources.ThingControlMayBeApplied),
					FieldErrorKey = nameof(AppResources.ThingControlValueRefused),
					FieldErrorVars = RefusedFields(Reply.ParamErrors, SentVars),
					SentCount = SentVars.Count
				};
			}

			return new ThingControlOutcome
			{
				Kind = ThingControlOutcomeKind.Failed,
				TitleKey = nameof(AppResources.ThingControlFailed),
				TextKey = nameof(AppResources.ThingControlMayBeApplied),
				SentCount = SentVars.Count,
				OffersRetry = true
			};
		}

		/// <summary>
		/// Gets if an error condition means the user may not change the thing.
		/// </summary>
		/// <param name="Condition">The error condition, or null.</param>
		/// <returns>If the user may not change the thing.</returns>
		public static bool IsForbidden(string? Condition)
		{
			return Condition is not null && Array.IndexOf(forbiddenConditions, Condition) >= 0;
		}

		/// <summary>
		/// Gets if an error condition means the thing no longer has the node or a parameter of the form, so the form is out of
		/// date.
		/// </summary>
		/// <param name="Condition">The error condition, or null.</param>
		/// <returns>If the form is out of date.</returns>
		public static bool IsOutOfDate(string? Condition)
		{
			return string.Equals(Condition, outOfDateCondition, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets if an error condition means the thing could not be reached. An error without a condition counts as not
		/// reached, since nothing says what the thing did.
		/// </summary>
		/// <param name="Condition">The error condition, or null.</param>
		/// <returns>If the thing could not be reached.</returns>
		public static bool IsUnreachable(string? Condition)
		{
			return Condition is null || Array.IndexOf(unreachableConditions, Condition) >= 0;
		}

		/// <summary>
		/// Reads the error condition from the error element of an answer: the first element in the stanza error namespace that
		/// is not its text.
		/// </summary>
		/// <param name="Error">The error element, or null.</param>
		/// <returns>The condition, such as bad-request, or null if there is none.</returns>
		public static string? ReadCondition(XmlElement? Error)
		{
			if (Error is null)
				return null;

			foreach (XmlNode Node in Error.ChildNodes)
			{
				if (Node is XmlElement Element &&
					string.Equals(Element.NamespaceURI, stanzaNamespace, StringComparison.Ordinal) &&
					!string.Equals(Element.LocalName, "text", StringComparison.Ordinal))
				{
					return Element.LocalName;
				}
			}

			return null;
		}

		/// <summary>
		/// Reads the parameters a thing refused from the error element of its answer, in either namespace of the control
		/// protocol. A refusal without a parameter name is left out.
		/// </summary>
		/// <param name="Error">The error element, or null.</param>
		/// <returns>The refused parameters, in the order the thing named them.</returns>
		public static IReadOnlyList<ThingParamError> ReadParamErrors(XmlElement? Error)
		{
			List<ThingParamError> Result = [];

			if (Error is null)
				return Result;

			foreach (XmlNode Node in Error.ChildNodes)
			{
				if (Node is not XmlElement Element ||
					!string.Equals(Element.LocalName, "paramError", StringComparison.Ordinal) ||
					Array.IndexOf(controlNamespaces, Element.NamespaceURI) < 0)
				{
					continue;
				}

				string Var = Element.GetAttribute("n");
				if (!string.IsNullOrEmpty(Var))
					Result.Add(new ThingParamError(Var, Element.InnerText.Trim()));
			}

			return Result;
		}

		/// <summary>
		/// Reads the answer of a thing that accepted the changes, the way the control library reads it: when the answer's first
		/// element is a <c>resp</c> element, its <c>nd</c> elements list the nodes the owner allowed and its <c>p</c> elements
		/// the parameters. A list the answer doesn't give means the owner allowed all.
		/// </summary>
		/// <param name="Response">The first element of the answer, or null when it has none.</param>
		/// <param name="FormNodes">The nodes the form is about, as node name, source and partition; empty when the form is
		/// about the thing itself.</param>
		/// <returns>What came back.</returns>
		public static ThingControlReply ReadAccepted(XmlElement? Response,
			IReadOnlyList<(string? NodeId, string? SourceId, string? Partition)> FormNodes)
		{
			List<(string? NodeId, string? SourceId, string? Partition)>? Nodes = null;
			List<string>? Parameters = null;

			if (Response is not null && string.Equals(Response.LocalName, "resp", StringComparison.Ordinal))
			{
				foreach (XmlNode Node in Response.ChildNodes)
				{
					if (Node is not XmlElement Element)
						continue;

					switch (Element.LocalName)
					{
						case "nd":
							Nodes ??= [];
							Nodes.Add((Element.GetAttribute("id"), Element.GetAttribute("src"), Element.GetAttribute("pt")));
							break;

						case "p":
							Parameters ??= [];
							Parameters.Add(Element.GetAttribute("n"));
							break;
					}
				}
			}

			return new ThingControlReply
			{
				Ok = true,
				AllowedParameters = Parameters,
				NodeRefused = IsNodeRefused(Nodes, FormNodes)
			};
		}

		/// <summary>
		/// Gets if the owner's answer lists the nodes it allowed, and a node the form is about is not among them. A form about
		/// the thing itself counts as about a node with no name. Nodes are compared exactly, with a missing part as empty.
		/// </summary>
		/// <param name="Allowed">The nodes the answer lists, or null when it lists none.</param>
		/// <param name="FormNodes">The nodes the form is about.</param>
		/// <returns>If a node of the form was not allowed.</returns>
		public static bool IsNodeRefused(IReadOnlyList<(string? NodeId, string? SourceId, string? Partition)>? Allowed,
			IReadOnlyList<(string? NodeId, string? SourceId, string? Partition)> FormNodes)
		{
			if (Allowed is null)
				return false;

			if (FormNodes.Count == 0)
				return !Lists(Allowed, (string.Empty, string.Empty, string.Empty));

			foreach ((string? NodeId, string? SourceId, string? Partition) Node in FormNodes)
			{
				if (!Lists(Allowed, Node))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Gets what the form page does after the changes: it reads the form back when every change was applied, and otherwise
		/// stays with the user's values.
		/// </summary>
		/// <param name="Kind">What came of the changes.</param>
		/// <returns>What the page does.</returns>
		public static FormResultKind PageActionOf(ThingControlOutcomeKind Kind)
		{
			return Kind == ThingControlOutcomeKind.Applied ? FormResultKind.DoneAndReload : FormResultKind.Stay;
		}

		/// <summary>
		/// Gets the banner's tone for what came of the changes: success when all were applied, a warning when the owner allowed
		/// only some or the thing refused a value, and an error otherwise.
		/// </summary>
		/// <param name="Kind">What came of the changes.</param>
		/// <returns>The tone.</returns>
		public static FormBannerTone ToneOf(ThingControlOutcomeKind Kind)
		{
			return Kind switch
			{
				ThingControlOutcomeKind.Applied => FormBannerTone.Success,
				ThingControlOutcomeKind.Partial or ThingControlOutcomeKind.NotAccepted => FormBannerTone.Warning,
				_ => FormBannerTone.Error
			};
		}

		/// <summary>
		/// Decides what the user is told when the thing accepted the request: all applied, or only what the owner allowed.
		/// </summary>
		/// <remarks>
		/// When all were applied the outcome names no texts, since the form page says the changes were applied, and that the
		/// values shown are read back from the thing only when the read-back worked.
		/// </remarks>
		/// <param name="Reply">What came back.</param>
		/// <param name="SentVars">The variables sent.</param>
		/// <returns>What the user is told.</returns>
		private static ThingControlOutcome Accepted(ThingControlReply Reply, IReadOnlyList<string> SentVars)
		{
			List<string> Refused = [];

			foreach (string Var in SentVars)
			{
				if (Reply.NodeRefused || (Reply.AllowedParameters is not null && !Contains(Reply.AllowedParameters, Var)))
					Refused.Add(Var);
			}

			if (Refused.Count == 0)
			{
				return new ThingControlOutcome
				{
					Kind = ThingControlOutcomeKind.Applied,
					SentCount = SentVars.Count,
					AppliedCount = SentVars.Count
				};
			}

			int Applied = SentVars.Count - Refused.Count;

			return new ThingControlOutcome
			{
				Kind = ThingControlOutcomeKind.Partial,
				TitleKey = Applied > 0 ? nameof(AppResources.ThingControlSomeApplied) : nameof(AppResources.ThingControlNoneApplied),
				TextKey = nameof(AppResources.ThingControlNotAllowed),
				RefusedVars = Refused,
				SentCount = SentVars.Count,
				AppliedCount = Applied
			};
		}

		/// <summary>
		/// What the user is told when the thing could not be reached: the changes are kept, and the user can try again.
		/// </summary>
		/// <param name="SentCount">How many changes were sent.</param>
		/// <returns>What the user is told.</returns>
		private static ThingControlOutcome Unreachable(int SentCount)
		{
			return new ThingControlOutcome
			{
				Kind = ThingControlOutcomeKind.Unreachable,
				TitleKey = nameof(AppResources.ThingControlUnreachable),
				TextKey = nameof(AppResources.ThingControlChangesKept),
				SentCount = SentCount,
				OffersRetry = true
			};
		}

		/// <summary>
		/// Gets the variables of the refused parameters that were sent, each once, in the order the thing named them.
		/// </summary>
		/// <param name="Errors">The refused parameters.</param>
		/// <param name="SentVars">The variables sent.</param>
		/// <returns>The variables of the fields that show an error.</returns>
		private static List<string> RefusedFields(IReadOnlyList<ThingParamError> Errors, IReadOnlyList<string> SentVars)
		{
			List<string> Result = [];

			foreach (ThingParamError Error in Errors)
			{
				if (Contains(SentVars, Error.Var) && !Contains(Result, Error.Var))
					Result.Add(Error.Var);
			}

			return Result;
		}

		/// <summary>
		/// Gets if a list of variables holds a variable. Variables are compared exactly.
		/// </summary>
		/// <param name="Vars">The variables.</param>
		/// <param name="Var">The variable to look for.</param>
		/// <returns>If the list holds it.</returns>
		private static bool Contains(IReadOnlyList<string> Vars, string Var)
		{
			for (int i = 0; i < Vars.Count; i++)
			{
				if (string.Equals(Vars[i], Var, StringComparison.Ordinal))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Gets if a list of nodes holds a node.
		/// </summary>
		/// <param name="Nodes">The nodes.</param>
		/// <param name="Node">The node to look for.</param>
		/// <returns>If the list holds the node.</returns>
		private static bool Lists(IReadOnlyList<(string? NodeId, string? SourceId, string? Partition)> Nodes,
			(string? NodeId, string? SourceId, string? Partition) Node)
		{
			for (int i = 0; i < Nodes.Count; i++)
			{
				if (IsSame(Nodes[i].NodeId, Node.NodeId) && IsSame(Nodes[i].SourceId, Node.SourceId) &&
					IsSame(Nodes[i].Partition, Node.Partition))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Compares two parts of node references exactly, with a missing part as empty.
		/// </summary>
		/// <param name="First">The first part.</param>
		/// <param name="Second">The second part.</param>
		/// <returns>If they are the same.</returns>
		private static bool IsSame(string? First, string? Second)
		{
			return string.Equals(First ?? string.Empty, Second ?? string.Empty, StringComparison.Ordinal);
		}
	}
}
