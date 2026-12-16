namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// The steps of confirming someone's details for their ID application: each detail the application holds, one at a time
	/// and in order, then the three acknowledgements, then the signature.
	/// </summary>
	/// <remarks>
	/// The signature covers the whole application, so there is no partial answer: the user can sign only once every detail is
	/// confirmed and all three acknowledgements are given, and a detail that is wrong or unsure can only be answered with no.
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class PeerReviewChecklist
	{
		private readonly List<ReviewStep> details;
		private int confirmed;

		/// <summary>
		/// Creates the checklist for an application.
		/// </summary>
		/// <param name="Present">The details the application holds. Only <see cref="ReviewStep.Photo"/> to
		/// <see cref="ReviewStep.OrganizationalInfo"/> count; they are asked in that order, each once.</param>
		public PeerReviewChecklist(IEnumerable<ReviewStep> Present)
		{
			this.details = [.. Present.Where(IsDetail).Distinct().Order()];
		}

		/// <summary>
		/// The details to confirm, in the order they are asked.
		/// </summary>
		public IReadOnlyList<ReviewStep> Details => this.details;

		/// <summary>
		/// How many details there are.
		/// </summary>
		public int Total => this.details.Count;

		/// <summary>
		/// How many details the user has confirmed.
		/// </summary>
		public int ConfirmedCount => this.confirmed;

		/// <summary>
		/// If every detail is confirmed.
		/// </summary>
		public bool AllDetailsConfirmed => this.confirmed >= this.details.Count;

		/// <summary>
		/// The step the user is at: the first detail not confirmed, then <see cref="ReviewStep.Consent"/> for the
		/// acknowledgements and the signature, then <see cref="ReviewStep.Approved"/> once signed.
		/// </summary>
		public ReviewStep Current
		{
			get
			{
				if (this.IsSigned)
					return ReviewStep.Approved;

				return this.AllDetailsConfirmed ? ReviewStep.Consent : this.details[this.confirmed];
			}
		}

		/// <summary>
		/// If the user acknowledges they are responsible for what they confirm.
		/// </summary>
		public bool AcknowledgeResponsibility { get; set; }

		/// <summary>
		/// If the user consents to their ID being linked to the reviewed one as its reviewer.
		/// </summary>
		public bool ConsentProcessing { get; set; }

		/// <summary>
		/// If the user confirms that the details are correct.
		/// </summary>
		public bool ConfirmCorrect { get; set; }

		/// <summary>
		/// If all three acknowledgements are given.
		/// </summary>
		public bool HasAllAcknowledgements => this.AcknowledgeResponsibility && this.ConsentProcessing && this.ConfirmCorrect;

		/// <summary>
		/// If the user may sign: every detail confirmed, and all three acknowledgements given.
		/// </summary>
		public bool CanSign => !this.IsSigned && this.AllDetailsConfirmed && this.HasAllAcknowledgements;

		/// <summary>
		/// If the review has been signed and sent.
		/// </summary>
		public bool IsSigned { get; private set; }

		/// <summary>
		/// Gets if a detail has been confirmed.
		/// </summary>
		/// <param name="Step">The detail.</param>
		/// <returns>If it is confirmed.</returns>
		public bool IsConfirmed(ReviewStep Step)
		{
			int Index = this.details.IndexOf(Step);
			return Index >= 0 && Index < this.confirmed;
		}

		/// <summary>
		/// Confirms the detail the user is asked about now. Details are confirmed in order, so any other detail is refused.
		/// </summary>
		/// <param name="Step">The detail the user confirms.</param>
		/// <returns>If it was the current detail, and is now confirmed.</returns>
		public bool Confirm(ReviewStep Step)
		{
			if (this.IsSigned || this.AllDetailsConfirmed || this.details[this.confirmed] != Step)
				return false;

			this.confirmed++;
			return true;
		}

		/// <summary>
		/// Goes back one step: the acknowledgements are kept, and the last confirmed detail is asked again.
		/// </summary>
		/// <returns>If there was a step to go back to.</returns>
		public bool StepBack()
		{
			if (this.IsSigned || this.confirmed == 0)
				return false;

			this.confirmed--;
			return true;
		}

		/// <summary>
		/// Records that the review was signed and sent. It is refused unless the user may sign.
		/// </summary>
		/// <returns>If the review counts as signed.</returns>
		public bool MarkSigned()
		{
			if (!this.CanSign)
				return false;

			this.IsSigned = true;
			return true;
		}

		/// <summary>
		/// Gets if a step is a detail of the application.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>If it is a detail.</returns>
		private static bool IsDetail(ReviewStep Step)
		{
			return Step >= ReviewStep.Photo && Step <= ReviewStep.OrganizationalInfo;
		}
	}
}
