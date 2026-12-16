using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Counts the confirmations the server counts for an application: the reviews added to it as attachments.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A review by a person or a review service is added to the application as an attachment named after the legal ID that
	/// signed it, such as <c>2f1c@legal.example.org.xml</c>. The server counts each one towards the number of reviewers the
	/// provider asks for, and approves the application when it is reached. Other attachments, such as photos, the chip
	/// readout or the automatic check's result, are not named after a legal ID. A reviewer is counted once.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycConfirmations
	{
		private const string reviewExtension = ".xml";

		/// <summary>
		/// Counts the reviews added to an application, by the file names of its attachments.
		/// </summary>
		/// <param name="FileNames">The file names of the application's attachments.</param>
		/// <returns>The number of reviewers whose reviews were added.</returns>
		public static int Count(IEnumerable<string?>? FileNames)
		{
			if (FileNames is null)
				return 0;

			HashSet<string> Reviewers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (string? FileName in FileNames)
			{
				string? Reviewer = ReviewerOf(FileName);
				if (Reviewer is not null)
					Reviewers.Add(Reviewer);
			}

			return Reviewers.Count;
		}

		/// <summary>
		/// Gets the legal ID that signed a review added as an attachment.
		/// </summary>
		/// <param name="FileName">The attachment's file name.</param>
		/// <returns>The legal ID, or null when the attachment is not a review.</returns>
		public static string? ReviewerOf(string? FileName)
		{
			string Name = FileName?.Trim() ?? string.Empty;
			if (!Name.EndsWith(reviewExtension, StringComparison.OrdinalIgnoreCase))
				return null;

			string Id = Name[..^reviewExtension.Length];
			int At = Id.IndexOf('@');

			return At > 0 && At < Id.Length - 1 ? Id : null;
		}
	}
}
