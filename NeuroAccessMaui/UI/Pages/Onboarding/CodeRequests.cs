using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Tag;
using Waher.Content;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Asks the verification service to send a code by text message or email, and to check a code
	/// (<c>SendVerificationMessage.ws</c> and <c>VerifyNumber.ws</c>). The sign-up steps that confirm a phone number or an
	/// email address use it, and so does the confirmation of both right before an application for an ID is sent.
	/// </summary>
	/// <remarks>
	/// <see cref="CodeEntryRules"/> describes how the service behaves, and reads its answers.
	/// </remarks>
	public static class CodeRequests
	{
		/// <summary>
		/// The resource that sends a code.
		/// </summary>
		public const string SendResource = "SendVerificationMessage.ws";

		/// <summary>
		/// The resource that checks a code.
		/// </summary>
		public const string CheckResource = "VerifyNumber.ws";

		/// <summary>
		/// Posts a request to the verification service, and reads its answer.
		/// </summary>
		/// <param name="Resource">The resource, such as <see cref="SendResource"/>.</param>
		/// <param name="Request">The fields of the request.</param>
		/// <returns>The answer.</returns>
		/// <exception cref="Exception">If the service could not be reached or refused the request.</exception>
		public static async Task<Dictionary<string, object>?> PostAsync(string Resource, Dictionary<string, object> Request)
		{
			ContentResponse Result = await InternetContent.PostAsync(
				new Uri("https://" + Constants.Domains.IdDomain + "/ID/" + Resource),
				Request,
				null,
				App.ValidateCertificateCallback,
				new KeyValuePair<string, string>("Accept", "application/json"));
			Result.AssertOk();

			return Result.Decoded as Dictionary<string, object>;
		}

		/// <summary>
		/// Asks the verification service to check a code, and reads what the answer means.
		/// </summary>
		/// <param name="Request">The fields of the request, with the code.</param>
		/// <param name="NeedsProvider">If an accepted answer must name a provider, as it does for a phone number at sign-up.</param>
		/// <returns>The result. A refusal because no code was waiting means the code expired; other problems mean the check
		/// failed.</returns>
		public static async Task<CodeCheckResult> CheckAsync(Dictionary<string, object> Request, bool NeedsProvider)
		{
			ContentResponse Result = await InternetContent.PostAsync(
				new Uri("https://" + Constants.Domains.IdDomain + "/ID/" + CheckResource),
				Request,
				null,
				App.ValidateCertificateCallback,
				new KeyValuePair<string, string>("Accept", "application/json"));

			if (Result.HasError)
			{
				int? Status = Result.Error is Waher.Content.Getters.WebException WebError ? (int)WebError.StatusCode : null;
				return CodeEntryRules.FromError(Status);
			}

			return CodeEntryRules.FromResponse(Result.Decoded as Dictionary<string, object>, NeedsProvider);
		}

		/// <summary>
		/// Turns a code into the number the verification service expects.
		/// </summary>
		/// <param name="Code">The code, <see cref="CodeEntryRules.CodeLength"/> digits.</param>
		/// <returns>The number.</returns>
		public static int CodeToNumber(string Code)
		{
			return int.Parse(Code, NumberStyles.None, CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// The fields every request to send a code has, besides the phone number or email address.
		/// </summary>
		/// <param name="Resend">If the service sends the code waiting again, rather than making a new one.</param>
		/// <returns>The fields.</returns>
		public static Dictionary<string, object> CreateSendRequest(bool Resend)
		{
			Dictionary<string, object> Request = new()
			{
				{ "AppName", Constants.Application.Name },
				{ "Language", CultureInfo.CurrentCulture.TwoLetterISOLanguageName }
			};

			if (Resend)
				Request["Resend"] = true;

			return Request;
		}

		/// <summary>
		/// Gets if the profile is for teaching or trying things out, so the service marks a phone number as a test.
		/// </summary>
		/// <returns>If the purpose is a test.</returns>
		public static bool IsTestPurpose()
		{
			PurposeUse Purpose = ServiceRef.TagProfile.Purpose;
			return Purpose == PurposeUse.Educational || Purpose == PurposeUse.Experimental;
		}

		/// <summary>
		/// Asks the verification service to send a code by text message to a phone number.
		/// </summary>
		/// <param name="Number">The phone number, in international form.</param>
		/// <param name="Resend">If the service sends the code waiting again, rather than making a new one.</param>
		/// <returns>If the service says the code was sent.</returns>
		/// <exception cref="Exception">If the service could not be reached or refused the request.</exception>
		public static async Task<bool> SendToPhoneAsync(string Number, bool Resend)
		{
			Dictionary<string, object> Request = CreateSendRequest(Resend);
			Request["Nr"] = Number;

			return IsSent(await PostAsync(SendResource, Request));
		}

		/// <summary>
		/// Asks the verification service to send a code by email to an address.
		/// </summary>
		/// <param name="Address">The email address.</param>
		/// <param name="Resend">If the service sends the code waiting again, rather than making a new one.</param>
		/// <returns>If the service says the code was sent.</returns>
		/// <exception cref="Exception">If the service could not be reached or refused the request.</exception>
		public static async Task<bool> SendToEMailAsync(string Address, bool Resend)
		{
			Dictionary<string, object> Request = CreateSendRequest(Resend);
			Request["EMail"] = Address;

			return IsSent(await PostAsync(SendResource, Request));
		}

		/// <summary>
		/// Asks the verification service if a code sent by text message to a phone number is right. A phone number of a
		/// profile for teaching or trying things out is checked as a test, as at sign-up.
		/// </summary>
		/// <param name="Number">The phone number, in international form, as the code was sent to it.</param>
		/// <param name="Code">The code, <see cref="CodeEntryRules.CodeLength"/> digits.</param>
		/// <param name="NeedsProvider">If an accepted answer must name a provider, as it does at sign-up.</param>
		/// <returns>What the service answered.</returns>
		public static Task<CodeCheckResult> CheckPhoneAsync(string Number, string Code, bool NeedsProvider)
		{
			Dictionary<string, object> Request = new()
			{
				{ "Nr", Number },
				{ "Code", CodeToNumber(Code) },
				{ "Test", IsTestPurpose() }
			};

			return CheckAsync(Request, NeedsProvider);
		}

		/// <summary>
		/// Asks the verification service if a code sent by email to an address is right.
		/// </summary>
		/// <param name="Address">The email address, as the code was sent to it.</param>
		/// <param name="Code">The code, <see cref="CodeEntryRules.CodeLength"/> digits.</param>
		/// <returns>What the service answered.</returns>
		public static Task<CodeCheckResult> CheckEMailAsync(string Address, string Code)
		{
			Dictionary<string, object> Request = new()
			{
				{ "EMail", Address },
				{ "Code", CodeToNumber(Code) }
			};

			return CheckAsync(Request, false);
		}

		/// <summary>
		/// Reads if the service's answer to a request to send a code says it was sent.
		/// </summary>
		/// <param name="Response">The answer, if any.</param>
		/// <returns>If the code was sent.</returns>
		private static bool IsSent(Dictionary<string, object>? Response)
		{
			return Response is not null && Response.TryGetValue("Status", out object? Status) && Status is bool Sent && Sent;
		}
	}
}
