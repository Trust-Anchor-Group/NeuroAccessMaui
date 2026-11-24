using System.Collections.Concurrent;
using NeuroAccessMaui.Services.Forms;
using Waher.Networking.XMPP.Contracts;
using Waher.Runtime.Settings;
using Waher.Security;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Keeps, on the phone, the requests the user sent to people and review services to confirm the details of the
	/// application, and the address a review service pushed while it works. They survive a restart of the app. Only the
	/// requests for the application that waits for review are kept, and none once it ends.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The rules are in <see cref="KycReviewRequests"/> and <see cref="KycServiceUrlRules"/>. An address is kept only for a
	/// request to a review service that still waits, for the profile's current application, when it comes from the address
	/// that holds the service's legal ID, and when it passes the rules. The first address after the user chose to continue to
	/// the service opens by itself, within <see cref="KycReviewRequests.AutoOpenWindow"/> and while the application's page
	/// shows; any other opens only when the user asks to open the service again.
	/// </para>
	/// <para>
	/// An <c>https</c> address is first asked for the service's questions (<see cref="ServiceFormClient"/>). When it answers
	/// with a form the app can show (<see cref="ServiceFormRules"/>), the form opens on the app's form page
	/// (<see cref="KycServiceForm"/>); anything else, and an <c>http</c> address, opens in the browser as before. While the
	/// questions are read, and until the form or the browser has opened, <see cref="IsFetching"/> tells the page so; once
	/// they are read, nothing opens unless <see cref="KycReviewRequests.MayOpenAfterFetch"/> still allows it.
	/// </para>
	/// <para>
	/// Reads and changes are serialized with one lock for the process, since there is one store. Every read and change also
	/// lets go of the requests of an application that has ended.
	/// </para>
	/// </remarks>
	public sealed class KycReviewRequestStore
	{
		private const string settingsKey = "Kyc.ReviewRequests";
		private static readonly SemaphoreSlim storeLock = new SemaphoreSlim(1, 1);
		private readonly ConcurrentDictionary<string, DateTime> continuedAt = new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
		private volatile bool pageShown;
		private volatile string? fetchingPetitionId;
		private int opening;

		/// <summary>
		/// Raised after the kept requests changed, on any thread.
		/// </summary>
		public event EventHandler? Changed;

		/// <summary>
		/// Raised, on any thread, when the app starts or stops reading a review service's questions.
		/// </summary>
		public event EventHandler? FetchingChanged;

		/// <summary>
		/// Tells the store if the application's page shows, so a review service's first address only opens by itself while
		/// the user looks at it.
		/// </summary>
		/// <param name="Shown">If the page shows.</param>
		public void SetPageShown(bool Shown)
		{
			this.pageShown = Shown;
		}

		/// <summary>
		/// Gets if the app reads the questions of the review service that works on a request now, until it has shown them or
		/// opened the service's web page.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>If the service's questions are being read.</returns>
		public bool IsFetching(string? PetitionId)
		{
			string? Fetching = this.fetchingPetitionId;
			return Fetching is not null &&
				!string.IsNullOrWhiteSpace(PetitionId) &&
				string.Equals(Fetching, PetitionId.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the requests for an application, newest first.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The requests.</returns>
		public async Task<IReadOnlyList<KycReviewRequest>> ForApplicationAsync(string? ApplicationId)
		{
			return KycReviewRequests.ForApplication(await this.UpdateAsync(Requests => Requests), ApplicationId);
		}

		/// <summary>
		/// Gets the request to the review service that works on an application now.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The request, or null when no service works on it.</returns>
		public async Task<KycReviewRequest?> PendingServiceAsync(string? ApplicationId)
		{
			return KycReviewRequests.PendingService(await this.UpdateAsync(Requests => Requests), ApplicationId);
		}

		/// <summary>
		/// Gets if a review service the user chose for an application has answered or was cancelled.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>If a service was used.</returns>
		public async Task<bool> ServiceWasUsedAsync(string? ApplicationId)
		{
			return KycReviewRequests.ServiceWasUsed(await this.UpdateAsync(Requests => Requests), ApplicationId);
		}

		/// <summary>
		/// Gets the latest request to a review service whose legal ID signed a review of an application.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="ReviewerId">The legal ID that signed the review.</param>
		/// <returns>The request, or null when no such service was asked.</returns>
		public async Task<KycReviewRequest?> ServiceOfReviewerAsync(string? ApplicationId, string? ReviewerId)
		{
			return KycReviewRequests.ServiceOfReviewer(await this.UpdateAsync(Requests => Requests), ApplicationId, ReviewerId);
		}

		/// <summary>
		/// Keeps a request. Call it before the petition is sent, since a service can push an address right away.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="UserContinued">If the user just chose to continue to a review service, so its first address may open by
		/// itself.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public async Task AddAsync(KycReviewRequest Request, bool UserContinued)
		{
			if (UserContinued)
				this.continuedAt[Request.PetitionId] = DateTime.UtcNow;

			await this.UpdateAsync(Requests => KycReviewRequests.Add(Requests, Request));
		}

		/// <summary>
		/// Forgets a request, such as one that could not be sent.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public async Task ForgetAsync(string PetitionId)
		{
			this.continuedAt.TryRemove(PetitionId, out _);
			await this.UpdateAsync(Requests => KycReviewRequests.Remove(Requests, PetitionId));
		}

		/// <summary>
		/// Records the answer to a request.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition answered.</param>
		/// <param name="Accepted">If the person or service confirmed the details.</param>
		/// <returns>The request afterwards, or null when no request was sent with that petition.</returns>
		public async Task<KycReviewRequest?> AnswerAsync(string? PetitionId, bool Accepted)
		{
			if (string.IsNullOrWhiteSpace(PetitionId))
				return null;

			this.continuedAt.TryRemove(PetitionId, out _);
			IReadOnlyList<KycReviewRequest> After = await this.UpdateAsync(
				Requests => KycReviewRequests.Answer(Requests, PetitionId, Accepted, DateTime.UtcNow));

			return KycReviewRequests.Find(After, PetitionId);
		}

		/// <summary>
		/// Records that the confirmation by a legal ID was added to an application, where the server counts it.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="ReviewerId">The legal ID that signed the confirmation.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public async Task AddedAsync(string? ApplicationId, string? ReviewerId)
		{
			await this.UpdateAsync(Requests => KycReviewRequests.Added(Requests, ApplicationId, ReviewerId, DateTime.UtcNow));
		}

		/// <summary>
		/// Records that the review service that works on an application could not confirm the user.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The request to the service, or null when no service worked on the application.</returns>
		public async Task<KycReviewRequest?> FailServiceAsync(string? ApplicationId)
		{
			KycReviewRequest? Failed = null;

			await this.UpdateAsync(Requests =>
			{
				Failed = KycReviewRequests.PendingService(Requests, ApplicationId);
				return KycReviewRequests.FailService(Requests, ApplicationId, DateTime.UtcNow);
			});

			if (Failed is not null)
				this.continuedAt.TryRemove(Failed.PetitionId, out _);

			return Failed;
		}

		/// <summary>
		/// Stops waiting for a review service on this phone, and lets go of the address it pushed.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public async Task CancelAsync(string PetitionId)
		{
			this.continuedAt.TryRemove(PetitionId, out _);
			await this.UpdateAsync(Requests => KycReviewRequests.Cancel(Requests, PetitionId));
		}

		/// <summary>
		/// Records that the user has seen that a review service could not confirm them.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public async Task SeeFailureAsync(string PetitionId)
		{
			await this.UpdateAsync(Requests => KycReviewRequests.SeeFailure(Requests, PetitionId));
		}

		/// <summary>
		/// Receives an address the server pushed for a petition. It is kept only for a request to a review service that still
		/// waits, for the profile's current application, when it comes from the address that holds the service's legal ID, and
		/// when it passes <see cref="KycServiceUrlRules"/>. The first address after the user chose to continue to the service
		/// opens by itself, shortly after and while the application's page shows. It opens in the background, since reading
		/// the service's questions first can take a while.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition the address is for.</param>
		/// <param name="Url">The address.</param>
		/// <param name="SenderBareJid">The bare address the message came from.</param>
		/// <returns>If the address was kept.</returns>
		public async Task<bool> ReceiveAddressAsync(string? PetitionId, string? Url, string? SenderBareJid)
		{
			KycServiceUrlCheck Check = KycServiceUrlRules.Check(Url);
			if (Check != KycServiceUrlCheck.Allowed || string.IsNullOrWhiteSpace(PetitionId) || Url is null)
			{
				ServiceRef.LogService.LogWarning("An address a review service pushed is not opened.",
					new KeyValuePair<string, object?>("PetitionId", PetitionId),
					new KeyValuePair<string, object?>("Check", Check.ToString()));
				return false;
			}

			string Address = Url.Trim();
			bool Kept = false;

			await this.UpdateAsync(Requests =>
			{
				KycReviewRequest? Request = KycReviewRequests.Find(Requests, PetitionId);
				if (Request is null ||
					!KycReviewRequests.WaitsForService(Request) ||
					!IsCurrentApplication(Request.ApplicationId) ||
					!KycReviewRequests.SameAddress(Request.ReviewerJid, SenderBareJid))
				{
					return Requests;
				}

				Kept = true;
				return KycReviewRequests.SetAddress(Requests, PetitionId, Address, DateTime.UtcNow);
			});

			if (!Kept)
			{
				ServiceRef.LogService.LogWarning("An address pushed for a petition that no review service works on, or from another address, is not opened.",
					new KeyValuePair<string, object?>("PetitionId", PetitionId),
					new KeyValuePair<string, object?>("Sender", SenderBareJid ?? string.Empty));
				return false;
			}

			if (this.continuedAt.TryRemove(PetitionId, out DateTime ContinuedUtc) &&
				KycReviewRequests.OpensByItself(ContinuedUtc, DateTime.UtcNow, this.pageShown))
			{
				// The message that brought the address is not held up while the service's questions are read.
				string OpenedPetitionId = PetitionId;
				_ = Task.Run(() => this.OpenServiceInBackgroundAsync(OpenedPetitionId, Address, ContinuedUtc));
			}

			return true;
		}

		/// <summary>
		/// Opens the last address the review service that works on a request pushed, when the user asks to open it again: its
		/// questions in the app when it serves a form the app can show, or else the web page in the browser.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>If the questions or the web page were opened.</returns>
		public async Task<bool> OpenAddressAsync(string? PetitionId)
		{
			KycReviewRequest? Request = KycReviewRequests.Find(await this.UpdateAsync(Requests => Requests), PetitionId);
			if (Request is null || !KycReviewRequests.WaitsForService(Request) || string.IsNullOrWhiteSpace(Request.LastUrl) ||
				!IsCurrentApplication(Request.ApplicationId))
			{
				return false;
			}

			return await this.OpenServiceAsync(Request.PetitionId, Request.LastUrl, null);
		}

		/// <summary>
		/// Gets if a request still waits for the review service it was sent to, for the profile's current application, so
		/// answers to the service's questions may be sent.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>If the request still waits for the service.</returns>
		public async Task<bool> StillWaitsAsync(string PetitionId)
		{
			KycReviewRequest? Request = KycReviewRequests.Find(await this.UpdateAsync(Requests => Requests), PetitionId);
			return Request is not null && KycReviewRequests.WaitsForService(Request) && IsCurrentApplication(Request.ApplicationId);
		}

		/// <summary>
		/// Opens a review service's address in the browser, when the user chooses to continue there from its questions, while
		/// the request still waits for the service, for the current application and at that address. An older address
		/// doesn't open once the service has pushed a newer one.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <param name="Url">The address the questions came from.</param>
		/// <returns>If the request still waits for the service at that address, so the browser was asked to open it; false
		/// when the request ended or the service pushed another address.</returns>
		public async Task<bool> ContinueInBrowserAsync(string PetitionId, string Url)
		{
			KycReviewRequest? Request = KycReviewRequests.Find(await this.UpdateAsync(Requests => Requests), PetitionId);
			bool Current = Request is not null && IsCurrentApplication(Request.ApplicationId);

			if (!KycReviewRequests.MayContinueInBrowser(Request, Url, Current))
				return false;

			await OpenInBrowserAsync(Url);
			return true;
		}

		/// <summary>
		/// Opens the first address a review service pushed, in the background, and logs what goes wrong.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <param name="Url">The address, which passed <see cref="KycServiceUrlRules"/>.</param>
		/// <param name="ContinuedUtc">When the user chose to continue to the service.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task OpenServiceInBackgroundAsync(string PetitionId, string Url, DateTime ContinuedUtc)
		{
			try
			{
				await this.OpenServiceAsync(PetitionId, Url, ContinuedUtc);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens an address a review service pushed. An <c>https</c> address is first asked for the service's questions; when
		/// it answers with a form the app can show, the form opens in the app. Anything else, and an <c>http</c> address, opens
		/// in the browser. Once the questions were read, nothing opens unless the request still waits for the service, for the
		/// current application and at the same address, the application's page still shows, and, for the first address that
		/// opens by itself, the time for that has not passed; the user can still open it again. The page says the questions
		/// are being read until the form page or the browser has opened, so Open again doesn't show in between.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <param name="Url">The address, which passed <see cref="KycServiceUrlRules"/>.</param>
		/// <param name="ContinuedUtc">When the user chose to continue to the service, for the first address that opens by
		/// itself, or null when the user asked to open it again.</param>
		/// <returns>If the questions or the web page were opened.</returns>
		private async Task<bool> OpenServiceAsync(string PetitionId, string Url, DateTime? ContinuedUtc)
		{
			if (!ServiceFormRules.MayAskForForm(Url, out Uri? Address))
				return await OpenInBrowserAsync(Url);

			// One address opens at a time, so the questions never open twice.
			if (Interlocked.CompareExchange(ref this.opening, 1, 0) != 0)
				return false;

			try
			{
				this.SetFetching(PetitionId);

				ServiceFormAnswer Answer = await FetchQuestionsAsync(PetitionId, Address);

				KycReviewRequest? Request = KycReviewRequests.Find(await this.UpdateAsync(Requests => Requests), PetitionId);
				bool Current = Request is not null && IsCurrentApplication(Request.ApplicationId);

				if (Request is null ||
					!KycReviewRequests.MayOpenAfterFetch(Request, Url, Current, this.pageShown, ContinuedUtc, DateTime.UtcNow))
				{
					ServiceRef.LogService.LogInformational("An address a review service pushed is not opened, as the request or the page changed while its questions were read.",
						new KeyValuePair<string, object?>("PetitionId", PetitionId));
					return false;
				}

				if (Answer.Check == ServiceFormCheck.Form &&
					Answer.Document is not null &&
					await KycServiceForm.ShowAsync(this, Request, Url, Address, Answer.Document))
				{
					return true;
				}

				return await OpenInBrowserAsync(Url);
			}
			finally
			{
				this.SetFetching(null);
				Interlocked.Exchange(ref this.opening, 0);
			}
		}

		/// <summary>
		/// Asks a review service's address for its questions. Only the status, the size and what the check found are logged.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <param name="Address">The <c>https</c> address.</param>
		/// <returns>The answer, as checked. One that couldn't be read is not a form.</returns>
		private static async Task<ServiceFormAnswer> FetchQuestionsAsync(string PetitionId, Uri Address)
		{
			try
			{
				ServiceFormAnswer Answer = await ServiceFormClient.Shared.FetchAsync(Address, KycServiceForm.LanguageOf(), CancellationToken.None);

				ServiceRef.LogService.LogInformational("An address a review service pushed was asked for questions to show in the app.",
					new KeyValuePair<string, object?>("PetitionId", PetitionId),
					new KeyValuePair<string, object?>("Status", Answer.StatusCode),
					new KeyValuePair<string, object?>("Check", Answer.Check.ToString()),
					new KeyValuePair<string, object?>("Bytes", Answer.Bytes));

				return Answer;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("An address a review service pushed could not be asked for questions.",
					new KeyValuePair<string, object?>("PetitionId", PetitionId),
					new KeyValuePair<string, object?>("Error", Ex.GetType().Name));

				return new ServiceFormAnswer
				{
					Check = ServiceFormCheck.NetworkError
				};
			}
		}

		/// <summary>
		/// Records which petition's questions are being read, and tells the page.
		/// </summary>
		/// <param name="PetitionId">The identifier of the petition, or null when none are read.</param>
		private void SetFetching(string? PetitionId)
		{
			this.fetchingPetitionId = PetitionId?.Trim();

			try
			{
				this.FetchingChanged?.Invoke(this, EventArgs.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens a web address that passes <see cref="KycServiceUrlRules"/> in the browser.
		/// </summary>
		/// <param name="Url">The address.</param>
		/// <returns>If it was opened.</returns>
		private static async Task<bool> OpenInBrowserAsync(string Url)
		{
			if (KycServiceUrlRules.Check(Url) != KycServiceUrlCheck.Allowed)
				return false;

			try
			{
				return await MainThread.InvokeOnMainThreadAsync(() => App.OpenTrustedUrlAsync(Url));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Gets if an application is the one the profile holds now.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>If it is the profile's current application.</returns>
		private static bool IsCurrentApplication(string? ApplicationId)
		{
			string? Current = ServiceRef.TagProfile.IdentityApplication?.Id;
			return !string.IsNullOrWhiteSpace(Current) &&
				!string.IsNullOrWhiteSpace(ApplicationId) &&
				string.Equals(Current.Trim(), ApplicationId.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Reads the kept requests, changes them, keeps only those for the application that waits for review, and saves them
		/// when they changed. A read is a change that changes nothing, so it also lets go of the requests of an application
		/// that has ended.
		/// </summary>
		/// <param name="Change">The change.</param>
		/// <returns>The requests afterwards.</returns>
		private async Task<IReadOnlyList<KycReviewRequest>> UpdateAsync(
			Func<IReadOnlyList<KycReviewRequest>, IReadOnlyList<KycReviewRequest>> Change)
		{
			IReadOnlyList<KycReviewRequest> Updated;
			bool Saved;

			await storeLock.WaitAsync();
			try
			{
				LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
				string Json = await RuntimeSettings.GetAsync(settingsKey, string.Empty);
				Updated = KycReviewRequests.KeepFor(Change(KycReviewRequests.Deserialize(Json)), Application?.Id,
					Application?.State == IdentityState.Created);

				string UpdatedJson = Updated.Count == 0 ? string.Empty : KycReviewRequests.Serialize(Updated);
				Saved = !string.Equals(UpdatedJson, Json, StringComparison.Ordinal);

				if (Saved)
				{
					if (Updated.Count == 0)
						await RuntimeSettings.DeleteAsync(settingsKey);
					else
						await RuntimeSettings.SetAsync(settingsKey, UpdatedJson);
				}
			}
			finally
			{
				storeLock.Release();
			}

			if (Saved)
			{
				if (Updated.Count == 0)
					this.continuedAt.Clear();

				try
				{
					this.Changed?.Invoke(this, EventArgs.Empty);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			return Updated;
		}
	}
}
