using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// Builds the body of a form sent back to a review service: the submission the app would send over the chat network,
	/// with every hidden field carrying exactly the values it came with.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The XMPP library writes a submission as <c>&lt;x xmlns='jabber:x:data' type='submit'&gt;</c> with one field per
	/// name and its values, but it leaves out fields marked read-only, or marked as not to be sent unchanged. Hidden fields
	/// can hold short-lived tokens the service needs back, so they are always sent with the values they came with.
	/// </para>
	/// <para>
	/// A user can type characters XML 1.0 forbids, such as control characters, which the library writes as character
	/// references that no XML reader takes. They are left out of the answers first (<see cref="WithoutForbiddenCharacters"/>);
	/// tabs and line breaks stay. Hidden values never hold such a character, since the app refuses a form with one, so they
	/// are never changed.
	/// </para>
	/// <para>
	/// When the submission then carries every hidden field once with its original values, it is sent as it is. Otherwise
	/// it is written again in the same form: each field in its place, a hidden field with its original values, and a hidden
	/// field the library left out added at the end. Nothing is logged. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class ServiceFormSubmitBody
	{
		/// <summary>
		/// Builds the body of a form sent back.
		/// </summary>
		/// <param name="Serialized">The submission, as the XMPP library wrote it.</param>
		/// <param name="Hidden">The hidden fields of the form, with the values they came with.</param>
		/// <returns>The body.</returns>
		/// <exception cref="XmlException">The submission is not well-formed, or is not a submission of a form.</exception>
		public static string Build(string Serialized, IReadOnlyList<ServiceFormHiddenField> Hidden)
		{
			string Submission = WithoutForbiddenCharacters(Serialized);

			if (Hidden.Count == 0)
				return Submission;

			XmlElement Root = ServiceFormRules.LoadDocument(Submission).DocumentElement
				?? throw new XmlException("The submission has no root element.");

			if (Root.LocalName != "x" ||
				Root.NamespaceURI != ServiceFormLimits.DataFormsNamespace ||
				Root.GetAttribute("type") != "submit")
			{
				throw new XmlException("Not a submission of a form.");
			}

			List<XmlElement> Fields = ServiceFormRules.ChildElements(Root, "field");
			if (CarriesHiddenUnchanged(Fields, Hidden))
				return Submission;

			return Rewrite(Fields, Hidden);
		}

		/// <summary>
		/// Leaves out of XML text every character XML 1.0 forbids, written as it is or as a character reference: control
		/// characters other than tab, line feed and carriage return, U+FFFE, U+FFFF and surrogates that are not part of a
		/// pair. Everything else, markup included, stays as it is.
		/// </summary>
		/// <param name="Xml">The XML text.</param>
		/// <returns>The text without those characters, or the same instance when it has none.</returns>
		public static string WithoutForbiddenCharacters(string Xml)
		{
			StringBuilder? Output = null;
			int i = 0;

			while (i < Xml.Length)
			{
				int Length;
				bool Keep;

				if (TryReadCharacterReference(Xml, i, out int CodePoint, out int ReferenceLength))
				{
					Length = ReferenceLength;
					Keep = IsXmlCharacter(CodePoint);
				}
				else if (char.IsHighSurrogate(Xml[i]) && i + 1 < Xml.Length && char.IsLowSurrogate(Xml[i + 1]))
				{
					Length = 2;
					Keep = true;
				}
				else
				{
					Length = 1;
					Keep = IsXmlCharacter(Xml[i]);
				}

				if (!Keep && Output is null)
				{
					Output = new StringBuilder(Xml.Length);
					Output.Append(Xml, 0, i);
				}
				else if (Keep && Output is not null)
					Output.Append(Xml, i, Length);

				i += Length;
			}

			return Output?.ToString() ?? Xml;
		}

		/// <summary>
		/// Writes a text so it can stand in XML content or in an attribute in single quotes, as the XMPP library does, and
		/// keeps a carriage return, which XML would otherwise turn into a line feed.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The encoded text.</returns>
		public static string Encode(string Text)
		{
			StringBuilder Output = new(Text.Length);

			foreach (char Character in Text)
			{
				switch (Character)
				{
					case '&':
						Output.Append("&amp;");
						break;

					case '<':
						Output.Append("&lt;");
						break;

					case '>':
						Output.Append("&gt;");
						break;

					case '"':
						Output.Append("&quot;");
						break;

					case '\'':
						Output.Append("&apos;");
						break;

					case '\r':
						Output.Append("&#xD;");
						break;

					default:
						Output.Append(Character);
						break;
				}
			}

			return Output.ToString();
		}

		/// <summary>
		/// Gets if a submission carries every hidden field once, with exactly the values it came with.
		/// </summary>
		/// <param name="Fields">The field elements of the submission.</param>
		/// <param name="Hidden">The hidden fields, with the values they came with.</param>
		/// <returns>If the submission may be sent as it is.</returns>
		private static bool CarriesHiddenUnchanged(IReadOnlyList<XmlElement> Fields, IReadOnlyList<ServiceFormHiddenField> Hidden)
		{
			foreach (ServiceFormHiddenField Original in Hidden)
			{
				XmlElement? Sent = null;

				foreach (XmlElement Field in Fields)
				{
					if (Field.GetAttribute("var") != Original.Var)
						continue;

					if (Sent is not null)
						return false;

					Sent = Field;
				}

				if (Sent is null || !SameValues(ServiceFormRules.ValuesOf(Sent), Original.Values))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Writes a submission again, with each hidden field carrying the values it came with.
		/// </summary>
		/// <param name="Fields">The field elements of the submission, in order.</param>
		/// <param name="Hidden">The hidden fields, with the values they came with.</param>
		/// <returns>The submission.</returns>
		private static string Rewrite(IReadOnlyList<XmlElement> Fields, IReadOnlyList<ServiceFormHiddenField> Hidden)
		{
			Dictionary<string, ServiceFormHiddenField> Originals = new(StringComparer.Ordinal);
			foreach (ServiceFormHiddenField Original in Hidden)
				Originals.TryAdd(Original.Var, Original);

			HashSet<string> Written = new(StringComparer.Ordinal);
			StringBuilder Output = new();

			Output.Append("<x xmlns='");
			Output.Append(ServiceFormLimits.DataFormsNamespace);
			Output.Append("' type='submit'>");

			foreach (XmlElement Field in Fields)
			{
				string Var = Field.GetAttribute("var");

				if (Originals.TryGetValue(Var, out ServiceFormHiddenField? Original))
				{
					if (Written.Add(Var))
						AppendField(Output, Var, Original.Values);
				}
				else
					AppendField(Output, Var, ServiceFormRules.ValuesOf(Field));
			}

			foreach (ServiceFormHiddenField Original in Hidden)
			{
				if (Written.Add(Original.Var))
					AppendField(Output, Original.Var, Original.Values);
			}

			Output.Append("</x>");
			return Output.ToString();
		}

		/// <summary>
		/// Writes a field of a submission as the XMPP library does: its name and its values, and an empty value when it has
		/// none.
		/// </summary>
		/// <param name="Output">Where to write.</param>
		/// <param name="Var">The name of the field, or an empty string for a field without one.</param>
		/// <param name="Values">The values.</param>
		private static void AppendField(StringBuilder Output, string Var, IReadOnlyList<string> Values)
		{
			Output.Append("<field");

			if (Var.Length > 0)
			{
				Output.Append(" var='");
				Output.Append(Encode(Var));
				Output.Append('\'');
			}

			Output.Append('>');

			if (Values.Count == 0)
				Output.Append("<value/>");
			else
			{
				foreach (string Value in Values)
				{
					Output.Append("<value>");
					Output.Append(Encode(Value));
					Output.Append("</value>");
				}
			}

			Output.Append("</field>");
		}

		/// <summary>
		/// Compares the values sent for a field with the values it came with. No value and one empty value are the same, as
		/// the XMPP library writes a field without values as one empty value.
		/// </summary>
		/// <param name="Sent">The values sent.</param>
		/// <param name="Original">The values the field came with.</param>
		/// <returns>If they are the same, in the same order.</returns>
		private static bool SameValues(IReadOnlyList<string> Sent, IReadOnlyList<string> Original)
		{
			IReadOnlyList<string> SentValues = Sent.Count == 0 ? new string[] { string.Empty } : Sent;
			IReadOnlyList<string> OriginalValues = Original.Count == 0 ? new string[] { string.Empty } : Original;

			if (SentValues.Count != OriginalValues.Count)
				return false;

			for (int i = 0; i < SentValues.Count; i++)
			{
				if (!string.Equals(SentValues[i], OriginalValues[i], StringComparison.Ordinal))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Reads a decimal (<c>&amp;#9;</c>) or hexadecimal (<c>&amp;#x9;</c>) character reference, when one starts at a
		/// position.
		/// </summary>
		/// <param name="Xml">The XML text.</param>
		/// <param name="Start">The position.</param>
		/// <param name="CodePoint">The code point it refers to, or -1 when it is past the last one.</param>
		/// <param name="Length">The number of characters of the reference, with <c>&amp;#</c> and <c>;</c>.</param>
		/// <returns>If a character reference starts at the position.</returns>
		private static bool TryReadCharacterReference(string Xml, int Start, out int CodePoint, out int Length)
		{
			CodePoint = -1;
			Length = 0;

			if (Start + 3 >= Xml.Length || Xml[Start] != '&' || Xml[Start + 1] != '#')
				return false;

			bool Hex = Xml[Start + 2] == 'x';
			int Position = Start + (Hex ? 3 : 2);
			long Value = 0;
			bool AnyDigit = false;

			while (Position < Xml.Length && TryReadDigit(Xml[Position], Hex, out int Digit))
			{
				AnyDigit = true;

				// Past the last code point the value only needs to stay past it.
				if (Value <= 0x10FFFF)
					Value = Value * (Hex ? 16 : 10) + Digit;

				Position++;
			}

			if (!AnyDigit || Position >= Xml.Length || Xml[Position] != ';')
				return false;

			CodePoint = Value > 0x10FFFF ? -1 : (int)Value;
			Length = Position - Start + 1;
			return true;
		}

		/// <summary>
		/// Reads a digit of a character reference.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <param name="Hex">If the reference is hexadecimal.</param>
		/// <param name="Digit">The value of the digit.</param>
		/// <returns>If the character is a digit.</returns>
		private static bool TryReadDigit(char Character, bool Hex, out int Digit)
		{
			if (Character >= '0' && Character <= '9')
				Digit = Character - '0';
			else if (Hex && Character >= 'a' && Character <= 'f')
				Digit = Character - 'a' + 10;
			else if (Hex && Character >= 'A' && Character <= 'F')
				Digit = Character - 'A' + 10;
			else
			{
				Digit = 0;
				return false;
			}

			return true;
		}

		/// <summary>
		/// Gets if XML 1.0 allows a character: tab, line feed, carriage return, and the code points from U+0020 on, except
		/// surrogates, U+FFFE and U+FFFF.
		/// </summary>
		/// <param name="CodePoint">The code point.</param>
		/// <returns>If XML 1.0 allows it.</returns>
		private static bool IsXmlCharacter(int CodePoint)
		{
			return CodePoint == 0x9 || CodePoint == 0xA || CodePoint == 0xD ||
				(CodePoint >= 0x20 && CodePoint <= 0xD7FF) ||
				(CodePoint >= 0xE000 && CodePoint <= 0xFFFD) ||
				(CodePoint >= 0x10000 && CodePoint <= 0x10FFFF);
		}
	}
}
