using System.Collections.Generic;
using System.Xml;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// A form a review service served that passed the structure check of <see cref="ServiceFormRules"/>: its hidden fields
	/// with the values they came with, and the texts the service marked on fields as errors.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The XML itself is private, so it is never logged by mistake; <see cref="LoadRoot"/> reads it again, with the same
	/// safe settings, to build the app's form from it. Nothing is kept after the form page that shows it closes.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public sealed class ServiceFormDocument
	{
		private readonly string xml;

		/// <summary>
		/// Creates the document of a checked form.
		/// </summary>
		/// <param name="Xml">The form's XML, which passed the structure check.</param>
		/// <param name="Hidden">The hidden fields with a name, with the values they came with, in the order of the form.</param>
		/// <param name="FieldErrors">The texts the service marked on fields as errors, by the names of the fields.</param>
		/// <param name="AnswerVars">The names of the fields the form page shows as answers.</param>
		public ServiceFormDocument(string Xml, IReadOnlyList<ServiceFormHiddenField> Hidden, IReadOnlyDictionary<string, string> FieldErrors,
			IReadOnlySet<string> AnswerVars)
		{
			this.xml = Xml;
			this.Hidden = Hidden;
			this.FieldErrors = FieldErrors;
			this.AnswerVars = AnswerVars;
		}

		/// <summary>
		/// The hidden fields with a name, with the values they came with, in the order of the form.
		/// </summary>
		public IReadOnlyList<ServiceFormHiddenField> Hidden { get; }

		/// <summary>
		/// The texts the service marked on fields as errors, by the names of the fields. Empty when it marked none.
		/// </summary>
		public IReadOnlyDictionary<string, string> FieldErrors { get; }

		/// <summary>
		/// The names of the fields the form page shows as answers: fields with a name that are not hidden, fixed or only an
		/// image, and, when the form has pages, only those its pages refer to. Errors on other names point at nothing the user
		/// sees.
		/// </summary>
		public IReadOnlySet<string> AnswerVars { get; }

		/// <summary>
		/// Reads the form again, with no document type and nothing loaded from outside, and gets its root element.
		/// </summary>
		/// <returns>The root element, an <c>x</c> element of <c>jabber:x:data</c>.</returns>
		/// <exception cref="XmlException">The form can't be read, which a checked form never does.</exception>
		public XmlElement LoadRoot()
		{
			XmlDocument Document = ServiceFormRules.LoadDocument(this.xml);
			return Document.DocumentElement ?? throw new XmlException("The form has no root element.");
		}
	}
}
