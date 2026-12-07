using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Links;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.EventLog;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Kyc;
using NeuroAccessMaui.UI.Pages.Main.QR;
using NeuroAccessMaui.UI.Pages.Onboarding;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// Scans codes through the scanner page, decides what happens with each scanned code, prepares codes before the page
	/// closes, and generates QR code images.
	/// </summary>
	/// <remarks>
	/// What happens after a scan is decided here, by <see cref="ScanDecider"/>: a code opens, gets a short line in the scanner,
	/// or gets a sheet that says the app can't open it or that it needs a valid ID. From that sheet the user can go to their ID,
	/// which this service opens once the scanner has closed.
	/// </remarks>
	public sealed class QrService : IQrService
	{
		private readonly INavigationService navigationService;
		private readonly ILinkService linkService;
		private readonly ILogService logService;
		private readonly ITagProfile tagProfile;

		/// <summary>
		/// Initializes a new instance of the <see cref="QrService"/> class.
		/// </summary>
		/// <param name="NavigationService">Navigation used to present the scanner.</param>
		/// <param name="LinkService">Link reading, preparation, and execution.</param>
		/// <param name="LogService">The log that receives scanner navigation failures.</param>
		/// <param name="TagProfile">The profile that holds the user's ID, which decides what the general scanner opens.</param>
		public QrService(INavigationService NavigationService, ILinkService LinkService, ILogService LogService, ITagProfile TagProfile)
		{
			this.navigationService = NavigationService;
			this.linkService = LinkService;
			this.logService = LogService;
			this.tagProfile = TagProfile;
		}

		/// <inheritdoc/>
		public Task<string?> ScanAsync(string? Title, string[] AllowedSchemes)
		{
			return this.ScanCoreAsync(Title, new ScanRequest(AllowedSchemes), null, null);
		}

		/// <inheritdoc/>
		public Task<T?> ScanAsync<T>(string? Title, string[] AllowedSchemes,
			Func<string, CancellationToken, Task<PreparationResult<T>>> PrepareAsync) where T : class
		{
			return this.ScanAsync(Title, new ScanRequest(AllowedSchemes), PrepareAsync);
		}

		/// <inheritdoc/>
		public Task<IdentityReference?> ScanIdentityAsync(string Title, bool LookUpIdentity = true)
		{
			if (LookUpIdentity)
				return this.ScanAsync(Title, [Constants.UriSchemes.IotId], this.linkService.ReadIdentityAsync);

			return this.ScanAsync(Title, [Constants.UriSchemes.IotId],
				(Text, _) => Task.FromResult(this.linkService.ParseIdentity(Text)));
		}

		/// <inheritdoc/>
		public Task<ContractLinkData?> ScanContractAsync(string Title)
		{
			return this.ScanAsync(Title, [Constants.UriSchemes.IotSc], this.linkService.ReadContractAsync);
		}

		/// <inheritdoc/>
		public Task<Invitation?> ScanInvitationAsync(string Title)
		{
			return this.ScanAsync(Title, [Constants.UriSchemes.Onboarding], this.linkService.ReadInvitationAsync);
		}

		/// <inheritdoc/>
		/// <remarks>
		/// This is the general scanner. Codes it can't open, and codes that need an approved ID the user doesn't have, are
		/// explained in a sheet over the scanner.
		/// </remarks>
		public async Task ScanAndOpenAsync(string Title, string[]? AllowedSchemes = null)
		{
			string[] Schemes = AllowedSchemes ?? this.linkService.GetAllowedSchemes();

			// Where the user's ID application stands is read once, so the needs-ID sheet's words and where its button goes agree.
			bool HasApprovedId = this.tagProfile.LegalIdentity.HasApprovedPersonalInformation();
			IdentityApplicationGateDecision? Gate = HasApprovedId ? null : await this.EvaluateGateAsync();
			ScanRequest Request = this.CreateGeneralRequest(Schemes, HasApprovedId, Gate);

			PreparedLink? Link = await this.ScanAsync(Title, Request,
				(Text, Token) => this.linkService.PrepareAsync(Text, Schemes, Token), Gate);

			if (Link is not null)
				await this.linkService.ExecuteAsync(Link);
		}

		/// <inheritdoc/>
		public byte[] GeneratePng(string Text, int Width, int Height)
		{
			return QrCode.GeneratePng(Text, Width, Height);
		}

		/// <inheritdoc/>
		public byte[] GenerateJpg(string Text, int Width, int Height)
		{
			return QrCode.GenerateJpg(Text, Width, Height);
		}

		/// <summary>
		/// Scans a code and keeps the scanner open until its content is prepared.
		/// </summary>
		/// <typeparam name="T">The type of prepared value.</typeparam>
		/// <param name="Title">The localization key of the scanner title.</param>
		/// <param name="Request">What the scan accepts, and what it knows about the user's ID.</param>
		/// <param name="PrepareAsync">Validates scanned text and prepares the value, without executing any action.</param>
		/// <param name="Gate">Where the user's ID application stood when the scan started, for the way to the ID, if read.</param>
		/// <returns>The prepared value, or <c>null</c> if the scan was cancelled.</returns>
		private async Task<T?> ScanAsync<T>(string? Title, ScanRequest Request,
			Func<string, CancellationToken, Task<PreparationResult<T>>> PrepareAsync,
			IdentityApplicationGateDecision? Gate = null) where T : class
		{
			ArgumentNullException.ThrowIfNull(PrepareAsync);

			string? PreparedText = null;
			T? Prepared = null;
			string? Accepted = await this.ScanCoreAsync(Title, Request, async (Text, Token) =>
			{
				PreparationResult<T> Result = await PrepareAsync(Text, Token);
				if (Result.Value is T Value && !Token.IsCancellationRequested)
				{
					PreparedText = Text;
					Prepared = Value;
				}
				return Result.Status;
			}, Gate);

			// The value is returned only when it was prepared from the text the scanner accepted.
			return Accepted is not null && string.Equals(Accepted, PreparedText, StringComparison.Ordinal) ? Prepared : null;
		}

		/// <summary>
		/// Shows the scanner and waits until it delivers accepted text or closes. If the user chose to go to their ID from the
		/// scanner, their ID opens once the scanner has closed.
		/// </summary>
		/// <remarks>
		/// The scanner opens even when the app may not use the camera. It asks for the camera itself, and if the user says no,
		/// it says so and offers the phone's settings, another try, and Enter a code.
		/// </remarks>
		/// <param name="Title">The localization key of the scanner title.</param>
		/// <param name="Request">What the scan accepts, and what it knows about the user's ID.</param>
		/// <param name="PrepareAsync">Optional preparation that must be ready before the scanner accepts text.</param>
		/// <param name="Gate">Where the user's ID application stood when the scan started, for the way to the ID, if read.</param>
		/// <returns>The accepted text, or <c>null</c> if the scan was cancelled.</returns>
		private async Task<string?> ScanCoreAsync(string? Title, ScanRequest Request,
			Func<string, CancellationToken, Task<PreparationStatus>>? PrepareAsync, IdentityApplicationGateDecision? Gate)
		{
			ScanQrCodeNavigationArgs Args = new(Title, [.. Request.AllowedSchemes], Text => this.Decide(Text, Request),
				ScanDecider.ListedKinds(Request), Request.ExplainsCodes, PrepareAsync);

			// The waiter is taken before navigating, since the scanner may complete and clear it before navigation returns.
			TaskCompletionSource<string?> Completion = Args.QrCodeScanned
				?? throw new InvalidOperationException("The scanner request has no result waiter.");

			try
			{
				await this.navigationService.GoToAsync(nameof(ScanQrCodePage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				this.logService.LogException(Ex);
				Completion.TrySetResult(null);
			}

			string? Result = await Completion.Task;

			if (Args.OpensIdAfterClosing)
				await this.OpenIdAsync(Gate);

			return Result;
		}

		/// <summary>
		/// Decides what happens with a scanned or typed code, and notes codes the scanner explains in a sheet, without their
		/// text.
		/// </summary>
		/// <param name="Text">The code's text.</param>
		/// <param name="Request">What the scan accepts, and what it knows about the user's ID.</param>
		/// <returns>The decision.</returns>
		private ScanDecision Decide(string Text, ScanRequest Request)
		{
			ScanDecision Decision = ScanDecider.Decide(Text, Request);

			if (Decision.Outcome is ScanOutcome.CantOpen or ScanOutcome.NeedsId)
			{
				this.logService.LogInformational("ScanExplained",
					new KeyValuePair<string, object?>("Outcome", Decision.Outcome.ToString()),
					new KeyValuePair<string, object?>("Kind", Decision.Kind.ToString()));
			}

			return Decision;
		}

		/// <summary>
		/// Creates the request of the general scanner, with what the user's ID allows.
		/// </summary>
		/// <param name="AllowedSchemes">The schemes enabled for the user's profile.</param>
		/// <param name="HasApprovedId">Whether the user has an approved ID with personal details.</param>
		/// <param name="Gate">Where the user's ID application stands, or <c>null</c> if it wasn't read.</param>
		/// <returns>The request.</returns>
		private ScanRequest CreateGeneralRequest(string[] AllowedSchemes, bool HasApprovedId, IdentityApplicationGateDecision? Gate)
		{
			LegalIdentity? CurrentIdentity = this.tagProfile.LegalIdentity;
			bool HasPendingApplication = IsBeingChecked(Gate);

			// Only an ID that was approved can have expired. An end date on a rejected or revoked ID says nothing.
			DateTime? ValidTo = null;
			if (CurrentIdentity is not null && (CurrentIdentity.State is IdentityState.Approved or IdentityState.Obsoleted) &&
				CurrentIdentity.To != DateTime.MinValue)
			{
				ValidTo = CurrentIdentity.To;
			}

			ScanIdStatus Status = ScanDecider.ClassifyId(HasApprovedId, HasPendingApplication, ValidTo, DateTime.Now);

			return ScanRequest.ForGeneralScan(AllowedSchemes, Status, Status == ScanIdStatus.Expired ? ValidTo : null);
		}

		/// <summary>
		/// Reads where the user's ID application stands.
		/// </summary>
		/// <returns>The decision, or <c>null</c> if it couldn't be read.</returns>
		private async Task<IdentityApplicationGateDecision?> EvaluateGateAsync()
		{
			try
			{
				return await ServiceRef.IdentityApplicationGateService.EvaluateAsync();
			}
			catch (Exception Ex)
			{
				this.logService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Checks whether the user's ID application is being checked, or being finished, by the ID provider.
		/// </summary>
		/// <param name="Gate">Where the user's ID application stands, or <c>null</c> if it wasn't read.</param>
		/// <returns>Whether the application is being checked.</returns>
		private static bool IsBeingChecked(IdentityApplicationGateDecision? Gate)
		{
			return Gate?.ApplicationStatus is KycApplicationStatus Status && (Status.IsPending || Status.IsFinalizing);
		}

		/// <summary>
		/// Opens where the user gets, renews or follows their ID: onboarding when the account isn't set up, the application
		/// that is being checked or needs changes, or else the ID applications, where a new one can be started.
		/// </summary>
		/// <param name="Gate">Where the user's ID application stood when the sheet was shown, so the page matches its words.
		/// When it wasn't read, it is read now.</param>
		/// <returns>A task that completes when the page has opened.</returns>
		private async Task OpenIdAsync(IdentityApplicationGateDecision? Gate)
		{
			try
			{
				IdentityApplicationGateDecision Decision = Gate ?? await ServiceRef.IdentityApplicationGateService.EvaluateAsync();
				bool ShowsApplication = IsBeingChecked(Decision) ||
					Decision.Route is IdentityApplicationRoute.ApplicationPending or IdentityApplicationRoute.ApplicationNeedsAttention;

				await MainThread.InvokeOnMainThreadAsync(async () =>
				{
					if (Decision.Route == IdentityApplicationRoute.NeedsOnboarding)
					{
						await this.navigationService.GoToAsync(nameof(OnboardingPage),
							new OnboardingNavigationArgs() { Scenario = OnboardingScenario.FullSetup });
					}
					else if (ShowsApplication && Decision.Reference is KycReference Reference)
					{
						await this.navigationService.GoToAsync(nameof(KycApplicationStatusPage), new KycProcessNavigationArgs(Reference));
					}
					else
					{
						// An approved basic ID is not enough to open these codes, so its page is not shown here.
						await this.navigationService.GoToAsync(nameof(ApplicationsPage));
					}
				});
			}
			catch (Exception Ex)
			{
				this.logService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertQrOpenIdFailedTitle)]);
			}
		}
	}
}
