using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// The limits that keep a form a review service serves on the web small and safe to show in the app: how much is read,
	/// how long the app waits, and how large, deep and costly the form may be.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ServiceFormLimits
	{
		/// <summary>
		/// The media type of a form the app shows: an XMPP data form as XML.
		/// </summary>
		public const string MediaType = "application/xmpp+xml";

		/// <summary>
		/// The namespace of XMPP data forms.
		/// </summary>
		public const string DataFormsNamespace = "jabber:x:data";

		/// <summary>
		/// The most bytes read of an answer: 256 KiB.
		/// </summary>
		public const int MaxBodyBytes = 256 * 1024;

		/// <summary>
		/// The deepest an element may be nested, counting the form's root element as 0.
		/// </summary>
		public const int MaxDepth = 16;

		/// <summary>
		/// The most elements a form may have.
		/// </summary>
		public const int MaxElements = 4000;

		/// <summary>
		/// The most fields a form may have.
		/// </summary>
		public const int MaxFields = 200;

		/// <summary>
		/// The most options one field may have.
		/// </summary>
		public const int MaxOptionsPerField = 500;

		/// <summary>
		/// The most options a form may have in all.
		/// </summary>
		public const int MaxOptions = 2000;

		/// <summary>
		/// The most values one field may have.
		/// </summary>
		public const int MaxValuesPerField = 50;

		/// <summary>
		/// The most characters the whole text of an element in the form may have, such as a value, a description or an
		/// instruction, counting text split up and the text of any elements inside it.
		/// </summary>
		public const int MaxTextLength = 16 * 1024;

		/// <summary>
		/// The most characters an attribute may have, such as a label.
		/// </summary>
		public const int MaxAttributeLength = 4096;

		/// <summary>
		/// The most images a form may carry.
		/// </summary>
		public const int MaxImages = 8;

		/// <summary>
		/// The most characters an image carried in the form may have, as a <c>data:</c> address: about 44 KiB of image.
		/// </summary>
		public const int MaxImageUriLength = 60_000;

		/// <summary>
		/// The most characters a pattern a field's value must match may have.
		/// </summary>
		public const int MaxPatternLength = 1024;

		/// <summary>
		/// The most patterns a form may have.
		/// </summary>
		public const int MaxPatterns = 20;

		/// <summary>
		/// The most values of a field a pattern is tested on, besides the test strings: the first ones.
		/// </summary>
		public const int MaxPatternSamples = 3;

		/// <summary>
		/// The most characters of a field's value a pattern is tested on. A longer value is cut.
		/// </summary>
		public const int MaxPatternSampleLength = 1024;

		/// <summary>
		/// The most forms shown one after another for one address, counting the first.
		/// </summary>
		public const int MaxSteps = 5;

		/// <summary>
		/// The name the app gives itself in the User-Agent of its requests for forms, with no version, device or system.
		/// </summary>
		public const string UserAgent = "NeuroAccess";

		/// <summary>
		/// How long the app waits for a form.
		/// </summary>
		public static readonly TimeSpan FetchTimeout = TimeSpan.FromSeconds(15);

		/// <summary>
		/// How long the app waits for the answer to a form it sent.
		/// </summary>
		public static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// How long one test of a pattern may take, at most. A test may take less when less of
		/// <see cref="PatternBudget"/> is left.
		/// </summary>
		public static readonly TimeSpan PatternTimeout = TimeSpan.FromMilliseconds(25);

		/// <summary>
		/// How long the tests of all patterns in a form may take together. A form whose tests don't end within it is left to
		/// the browser.
		/// </summary>
		public static readonly TimeSpan PatternBudget = TimeSpan.FromSeconds(2);

		/// <summary>
		/// The types of image a form may carry.
		/// </summary>
		public static readonly IReadOnlySet<string> ImageTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"image/png", "image/jpeg", "image/gif", "image/webp"
		};
	}
}
