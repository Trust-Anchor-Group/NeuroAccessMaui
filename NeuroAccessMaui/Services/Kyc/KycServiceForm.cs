using System.Text;
using System.Xml;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Forms;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Forms;
using Waher.Networking.XMPP.DataForms;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Shows the questions a review service serves at an address it pushed, on the app's form page instead of the browser,
	/// and sends the answers back to the same address.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The form is checked with <see cref="ServiceFormRules"/> before it gets here. The page sends the whole form; the body
	/// is the submission the app would send over the chat network, without characters XML forbids in the answers, and with
	/// every hidden field carrying the values it came with (<see cref="ServiceFormSubmitBody"/>). Before each send the
	/// request must still wait for the service, for the current application, or nothing is sent. The answers never change
	/// the request: the service's own answer over the network decides if it confirmed the user, and the status page keeps
	/// saying it checks with the service.
	/// </para>
	/// <para>
	/// When the service answers with more questions the app doesn't show, refuses the answers, or can't be reached, the
	/// page stays and offers to continue in the browser, which opens the address only while the request still waits for
	/// the service at that address.
	/// </para>
	/// <para>
	/// One instance lives as long as the form page shows its form. Nothing of the form, the answers or the service's answers
	/// is kept after the page closes, and only status codes, sizes and what the checks found are logged, never the form,
	/// the body or a value. The user gave the PIN when the request was sent, so none is asked here.
	/// </para>
	/// </remarks>
	internal sealed class KycServiceForm
	{
		/// <summary>
		/// How long the app waits for the form page to say it shows. When it doesn't say in time, it may still show, so the
		/// browser doesn't open as well.
		/// </summary>
		private static readonly TimeSpan pageShownWait = TimeSpan.FromSeconds(10);

		private readonly KycReviewRequestStore store;
		private readonly string petitionId;
		private readonly string serviceName;
		private readonly string url;
		private readonly Uri address;
		private readonly string doneToast;
		private IReadOnlyList<ServiceFormHiddenField> hidden;
		private IReadOnlySet<string> answerVars;
		private int formsShown = 1;

		/// <summary>
		/// Creates the flow of one review service's questions.
		/// </summary>
		/// <param name="Store">The store of the requests, which checks that the request still waits.</param>
		/// <param name="PetitionId">The identifier of the petition the service works on.</param>
		/// <param name="ServiceName">The name of the service, as the provider listed it.</param>
		/// <param name="Url">The address the service pushed, as kept.</param>
		/// <param name="Address">The same address, parsed.</param>
		/// <param name="Document">The first form.</param>
		private KycServiceForm(KycReviewRequestStore Store, string PetitionId, string ServiceName, string Url, Uri Address,
			ServiceFormDocument Document)
		{
			this.store = Store;
			this.petitionId = PetitionId;
			this.serviceName = ServiceName;
			this.url = Url;
			this.address = Address;
			this.hidden = Document.Hidden;
			this.answerVars = Document.AnswerVars;
			this.doneToast = ServiceRef.Localizer[nameof(AppResources.KycServiceFormSent), ServiceName];
		}

		/// <summary>
		/// Opens a review service's form on the form page.
		/// </summary>
		/// <param name="Store">The store of the requests.</param>
		/// <param name="Request">The request to the service, read after the form came.</param>
		/// <param name="Url">The address the service pushed, as kept.</param>
		/// <param name="Address">The same address, parsed.</param>
		/// <param name="Document">The form, which passed <see cref="ServiceFormRules"/>.</param>
		/// <returns>If the page was opened. When it wasn't, the caller opens the address in the browser.</returns>
		public static async Task<bool> ShowAsync(KycReviewRequestStore Store, KycReviewRequest Request, string Url, Uri Address,
			ServiceFormDocument Document)
		{
			DataForm? Form = CreateForm(Document, Address);
			if (Form is null)
				return false;

			string Name = ServiceNameOf(Request);
			KycServiceForm Flow = new(Store, Request.PetitionId, Name, Url, Address, Document);

			FormHeader Header = new()
			{
				Title = ServiceRef.Localizer[nameof(AppResources.KycServiceFormTitle), Name],
				SourceLine = ServiceRef.Localizer[nameof(AppResources.KycServiceFormSource), Address.IdnHost],
				Intro = ServiceRef.Localizer[nameof(AppResources.KycServiceFormIntro), Name],
				LogoUrl = Request.IconUrl,
				LogoWidth = Request.IconWidth,
				LogoHeight = Request.IconHeight,
				SubmitText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormSend), Name],
				DoneToast = Flow.doneToast
			};

			FormNavigationArgs Args = new(Form, Header, Flow.SubmitAsync)
			{
				SendMode = FormSendMode.WholeForm,
				MaxSteps = ServiceFormLimits.MaxSteps
			};

			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(FormPage), Args);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("A review service's questions could not be shown, so its address opens in the browser.",
					new KeyValuePair<string, object?>("PetitionId", Request.PetitionId),
					new KeyValuePair<string, object?>("Error", Ex.GetType().Name));
				return false;
			}

			if (await PageShownAsync(Args))
				return true;

			ServiceRef.LogService.LogWarning("A review service's questions could not be shown, so its address opens in the browser.",
				new KeyValuePair<string, object?>("PetitionId", Request.PetitionId));
			return false;
		}

		/// <summary>
		/// Gets the app's language, which a review service is asked to use for its questions.
		/// </summary>
		/// <returns>The two-letter code of the app's language, such as <c>sv</c>.</returns>
		public static string LanguageOf()
		{
			return LocalizationManager.Current.CurrentCulture.TwoLetterISOLanguageName;
		}

		/// <summary>
		/// Waits until the navigation to the form page says if the page shows. The navigation logs and swallows a failure, so
		/// this is how a page that never showed is told apart.
		/// </summary>
		/// <param name="Args">The page's navigation arguments.</param>
		/// <returns>If the page shows, or the navigation didn't say in time, so the page may still show.</returns>
		private static async Task<bool> PageShownAsync(FormNavigationArgs Args)
		{
			try
			{
				return await Args.NavigationCompletionSource.Task.WaitAsync(pageShownWait);
			}
			catch (TimeoutException)
			{
				return true;
			}
		}

		/// <summary>
		/// Gets the name of a review service the user asked, as the provider listed it.
		/// </summary>
		/// <param name="Request">The request to the service.</param>
		/// <returns>The name.</returns>
		private static string ServiceNameOf(KycReviewRequest Request)
		{
			return string.IsNullOrWhiteSpace(Request.Name)
				? ServiceRef.Localizer[nameof(AppResources.KycAskedUnnamed)]
				: Request.Name.Trim();
		}

		/// <summary>
		/// Makes the app's form of a checked form. It has no chat client, so it can't send changes as they are made; forms
		/// with fields that do are left to the browser before they get here.
		/// </summary>
		/// <param name="Document">The form.</param>
		/// <param name="Address">The address it came from; its host is given as where the form came from.</param>
		/// <returns>The form, or null when it can't be read.</returns>
		private static DataForm? CreateForm(ServiceFormDocument Document, Uri Address)
		{
			try
			{
				XmlElement Root = Document.LoadRoot();
				return new DataForm(null, Root, NothingAsync, NothingAsync, Address.IdnHost, string.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("A review service's form could not be read.",
					new KeyValuePair<string, object?>("Error", Ex.GetType().Name));
				return null;
			}
		}

		/// <summary>
		/// Does nothing, for the form's own submit and cancel, which the form page doesn't use.
		/// </summary>
		/// <param name="Sender">The sender.</param>
		/// <param name="Form">The form.</param>
		/// <returns>A completed task.</returns>
		private static Task NothingAsync(object Sender, DataForm Form)
		{
			return Task.CompletedTask;
		}

		/// <summary>
		/// Sends the answers to the service, when the request still waits for it, and tells the page what came back.
		/// </summary>
		/// <param name="Submission">The form with the user's answers.</param>
		/// <returns>What the page does next.</returns>
		private async Task<FormResult> SubmitAsync(FormSubmission Submission)
		{
			try
			{
				if (!await this.store.StillWaitsAsync(this.petitionId))
				{
					ServiceRef.LogService.LogInformational("Answers to a review service were not sent, as it no longer works on the application.",
						new KeyValuePair<string, object?>("PetitionId", this.petitionId));
					return this.EndedResult();
				}

				string Body = BodyOf(Submission.Form, this.hidden);
				ServiceFormAnswer Answer = await ServiceFormClient.Shared.SendAsync(this.address, Body, LanguageOf(), Submission.Cancellation);
				ServiceFormPostOutcome Outcome = ServiceFormRules.ClassifyPost(Answer, this.formsShown, this.answerVars);

				ServiceRef.LogService.LogInformational("Answers to a review service were sent.",
					new KeyValuePair<string, object?>("PetitionId", this.petitionId),
					new KeyValuePair<string, object?>("Status", Answer.StatusCode),
					new KeyValuePair<string, object?>("Check", Answer.Check.ToString()),
					new KeyValuePair<string, object?>("Outcome", Outcome.ToString()),
					new KeyValuePair<string, object?>("SentBytes", Encoding.UTF8.GetByteCount(Body)),
					new KeyValuePair<string, object?>("Bytes", Answer.Bytes));

				return Outcome switch
				{
					ServiceFormPostOutcome.NextForm => this.NextResult(Answer.Document),
					ServiceFormPostOutcome.Done => FormResult.Done(this.doneToast),
					ServiceFormPostOutcome.MoreQuestions => this.MoreQuestionsResult(),
					ServiceFormPostOutcome.FieldErrors => this.FieldErrorsResult(Answer.Document),
					ServiceFormPostOutcome.Refused => this.FailedResult(true),
					ServiceFormPostOutcome.Cancelled => new FormResult { Kind = FormResultKind.Stay },
					_ => this.FailedResult(false)
				};
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("Answers to a review service could not be sent.",
					new KeyValuePair<string, object?>("PetitionId", this.petitionId),
					new KeyValuePair<string, object?>("Error", Ex.GetType().Name));
				return this.FailedResult(false);
			}
		}

		/// <summary>
		/// Writes the body of the answers: the submission as the chat network would carry it, without characters XML 1.0
		/// forbids in the answers, and with every hidden field carrying the values it came with.
		/// </summary>
		/// <param name="Form">The form with the user's answers.</param>
		/// <param name="Hidden">The hidden fields of the form, with the values they came with.</param>
		/// <returns>The body.</returns>
		private static string BodyOf(DataForm Form, IReadOnlyList<ServiceFormHiddenField> Hidden)
		{
			StringBuilder Serialized = new();
			Form.SerializeSubmit(Serialized);
			return ServiceFormSubmitBody.Build(Serialized.ToString(), Hidden);
		}

		/// <summary>
		/// Shows the service's next form, or offers to continue in the browser when it can't be read.
		/// </summary>
		/// <param name="Document">The next form.</param>
		/// <returns>What the page does next.</returns>
		private FormResult NextResult(ServiceFormDocument? Document)
		{
			DataForm? Next = Document is null ? null : CreateForm(Document, this.address);
			if (Document is null || Next is null)
				return this.MoreQuestionsResult();

			this.hidden = Document.Hidden;
			this.answerVars = Document.AnswerVars;
			this.formsShown++;

			return new FormResult
			{
				Kind = FormResultKind.NextForm,
				NextForm = Next
			};
		}

		/// <summary>
		/// Keeps the page, and says the service took the answers but has more questions, which the user answers in the
		/// browser. Nothing is offered to send again, since the service took the answers.
		/// </summary>
		/// <returns>What the page does next.</returns>
		private FormResult MoreQuestionsResult()
		{
			return new FormResult
			{
				Kind = FormResultKind.Stay,
				BannerTitle = ServiceRef.Localizer[nameof(AppResources.KycServiceFormMoreTitle), this.serviceName],
				BannerText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormMoreText)],
				BannerTone = FormBannerTone.Info,
				FallbackText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormBrowser)],
				FallbackAsync = this.ContinueInBrowserAsync
			};
		}

		/// <summary>
		/// Keeps the page, with the texts the service marked on the answers the page shows.
		/// </summary>
		/// <param name="Document">The form the service answered with.</param>
		/// <returns>What the page does next.</returns>
		private FormResult FieldErrorsResult(ServiceFormDocument? Document)
		{
			if (Document is null)
				return this.FailedResult(true);

			return new FormResult
			{
				Kind = FormResultKind.Stay,
				BannerTitle = ServiceRef.Localizer[nameof(AppResources.KycServiceFormCheckTitle), this.serviceName],
				BannerText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormCheckText)],
				BannerTone = FormBannerTone.Warning,
				FieldErrors = ServiceFormRules.ErrorsOnAnswers(Document.FieldErrors, this.answerVars)
			};
		}

		/// <summary>
		/// Keeps the page with the answers, and offers to try again or to continue in the browser.
		/// </summary>
		/// <param name="Reached">If the service answered, and refused the answers; otherwise it could not be reached in
		/// time.</param>
		/// <returns>What the page does next.</returns>
		private FormResult FailedResult(bool Reached)
		{
			string Title = Reached
				? ServiceRef.Localizer[nameof(AppResources.KycServiceFormRefusedTitle), this.serviceName]
				: ServiceRef.Localizer[nameof(AppResources.KycServiceFormFailedTitle), this.serviceName];

			return new FormResult
			{
				Kind = FormResultKind.Stay,
				BannerTitle = Title,
				BannerText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormFailedText)],
				BannerTone = FormBannerTone.Error,
				OffersRetry = true,
				FallbackText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormBrowser)],
				FallbackAsync = this.ContinueInBrowserAsync
			};
		}

		/// <summary>
		/// Keeps the page, and says nothing was sent as the service no longer works on the application.
		/// </summary>
		/// <returns>What the page does next.</returns>
		private FormResult EndedResult()
		{
			return new FormResult
			{
				Kind = FormResultKind.Stay,
				BannerTitle = ServiceRef.Localizer[nameof(AppResources.KycServiceFormEndedTitle)],
				BannerText = ServiceRef.Localizer[nameof(AppResources.KycServiceFormEndedText), this.serviceName],
				BannerTone = FormBannerTone.Warning
			};
		}

		/// <summary>
		/// Opens the service's address in the browser, when the user chooses to continue there, while the request still
		/// waits for the service at that address. When the request has ended, or the service has pushed a newer address since,
		/// the old address doesn't open, and the user is told the service no longer works on this.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ContinueInBrowserAsync()
		{
			try
			{
				if (await this.store.ContinueInBrowserAsync(this.petitionId, this.url))
					return;

				ServiceRef.LogService.LogInformational("A review service's address was not opened in the browser, as the request ended or the service pushed another address.",
					new KeyValuePair<string, object?>("PetitionId", this.petitionId));

				await ServiceRef.UiService.DisplayAlert(
					ServiceRef.Localizer[nameof(AppResources.KycServiceFormEndedTitle)],
					ServiceRef.Localizer[nameof(AppResources.KycServiceFormEndedText), this.serviceName],
					ServiceRef.Localizer[nameof(AppResources.Ok)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
