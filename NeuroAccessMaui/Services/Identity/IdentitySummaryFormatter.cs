using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Localization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Kyc.Domain;
using NeuroAccessMaui.Services.Kyc.Models;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// A mapped value or attachment in the application summary.
	/// </summary>
	/// <param name="Label">The field label or attachment file name.</param>
	/// <param name="Value">The displayed value or attachment description.</param>
	/// <param name="Mapping">The source identity mapping.</param>
	/// <param name="IsInvalid">Whether the review marked this item invalid.</param>
	/// <param name="CanEdit">Whether the summary can open the source field for editing.</param>
	public sealed class DisplayQuad(string Label, string Value, string Mapping, bool IsInvalid, bool CanEdit)
	{
		/// <summary>Field label or attachment file name.</summary>
		public string Label { get; } = Label;

		/// <summary>Displayed value or attachment description.</summary>
		public string Value { get; } = Value;

		/// <summary>Source identity mapping.</summary>
		public string Mapping { get; } = Mapping;

		/// <summary>Whether the review marked this item invalid.</summary>
		public bool IsInvalid { get; } = IsInvalid;

		/// <summary>Whether the source field can be edited.</summary>
		public bool CanEdit { get; } = CanEdit;
	}

	/// <summary>
	/// Formats identity details and KYC summaries, resolving labels in the current language.
	/// </summary>
	public static class IdentitySummaryFormatter
	{
		private static readonly (string Key, string Label)[] personal =
		[
			(Constants.XmppProperties.FullName, nameof(AppResources.FullName)),
			(Constants.XmppProperties.FirstName, nameof(AppResources.FirstName)),
			(Constants.XmppProperties.MiddleNames, nameof(AppResources.MiddleNames)),
			(Constants.XmppProperties.LastNames, nameof(AppResources.LastNames)),
			(Constants.CustomXmppProperties.BirthDate, nameof(AppResources.BirthDate)),
			(Constants.XmppProperties.AgeAbove, nameof(AppResources.AgeAbove)),
			(Constants.XmppProperties.PersonalNumber, nameof(AppResources.PersonalNumber)),
			(Constants.XmppProperties.Nationality, nameof(AppResources.Nationality)),
			(Constants.XmppProperties.Gender, nameof(AppResources.Gender)),
			(Constants.XmppProperties.Phone, nameof(AppResources.PhoneNr)),
			(Constants.XmppProperties.EMail, nameof(AppResources.EMail))
		];

		private static readonly (string Key, string Label)[] address =
		[
			(Constants.XmppProperties.Address, nameof(AppResources.Address)),
			(Constants.XmppProperties.Address2, nameof(AppResources.Address2)),
			(Constants.XmppProperties.Area, nameof(AppResources.Area)),
			(Constants.XmppProperties.City, nameof(AppResources.City)),
			(Constants.XmppProperties.ZipCode, nameof(AppResources.ZipCode)),
			(Constants.XmppProperties.Region, nameof(AppResources.Region)),
			(Constants.XmppProperties.Country, nameof(AppResources.Country))
		];

		private static readonly (string Key, string Label)[] company =
		[
			(Constants.XmppProperties.OrgNumber, nameof(AppResources.OrgNumber)),
			(Constants.XmppProperties.OrgName, nameof(AppResources.OrgName)),
			(Constants.XmppProperties.OrgDepartment, nameof(AppResources.OrgDepartment)),
			(Constants.XmppProperties.OrgRole, nameof(AppResources.OrgRole)),
			("ORGTRADENAME", nameof(AppResources.TradeName))
		];

		private static readonly (string Key, string Label)[] companyAddress =
		[
			(Constants.XmppProperties.OrgAddress, nameof(AppResources.OrgAddress)),
			(Constants.XmppProperties.OrgAddress2, nameof(AppResources.OrgAddress2)),
			(Constants.XmppProperties.OrgZipCode, nameof(AppResources.OrgZipCode)),
			(Constants.XmppProperties.OrgArea, nameof(AppResources.OrgArea)),
			(Constants.XmppProperties.OrgCity, nameof(AppResources.OrgCity)),
			(Constants.XmppProperties.OrgRegion, nameof(AppResources.OrgRegion)),
			(Constants.XmppProperties.OrgCountry, nameof(AppResources.OrgCountry))
		];

		private static readonly (string Key, string Label)[] representative =
		[
			("ORGREPNAME", nameof(AppResources.OrgRepName)),
			("ORGREPCPF", nameof(AppResources.OrgRepCPF)),
			("ORGREPBDATE", nameof(AppResources.OrgRepBirthDate)),
			("ORGREPRG", nameof(AppResources.OrgRepRG)),
			("ORGEMAIL", nameof(AppResources.OrgEMail)),
			("ORGPHONE", nameof(AppResources.OrgPhone))
		];

		private static readonly (string Key, string Label)[] technical =
		[
			(Constants.XmppProperties.Jid, nameof(AppResources.NetworkID)),
			(Constants.CustomXmppProperties.Neuro_Id, nameof(AppResources.NeuroID)),
			(Constants.CustomXmppProperties.Provider, nameof(AppResources.Provider)),
			(Constants.CustomXmppProperties.State, nameof(AppResources.Status)),
			(Constants.CustomXmppProperties.Created, nameof(AppResources.Created)),
			(Constants.CustomXmppProperties.Updated, nameof(AppResources.Updated)),
			(Constants.CustomXmppProperties.From, nameof(AppResources.Issued)),
			(Constants.CustomXmppProperties.To, nameof(AppResources.Expires)),
			(Constants.XmppProperties.DeviceId, nameof(AppResources.DeviceID))
		];

		/// <summary>
		/// A named value on the identity details page.
		/// </summary>
		/// <param name="Key">Property name.</param>
		/// <param name="Label">Localized label.</param>
		/// <param name="Value">Display value.</param>
		public sealed record DisplayField(string Key, string Label, string Value);

		/// <summary>
		/// Identity properties grouped for display.
		/// </summary>
		public sealed class IdentityGroupsResult
		{
			/// <summary>Personal information and address.</summary>
			public List<DisplayField> Personal { get; } = [];

			/// <summary>Organization information and address.</summary>
			public List<DisplayField> Organization { get; } = [];

			/// <summary>Identity and device metadata.</summary>
			public List<DisplayField> Technical { get; } = [];

			/// <summary>Unrecognized identity properties.</summary>
			public List<DisplayField> Other { get; } = [];
		}

		/// <summary>
		/// Creates the six summary sections in display order, sorted by the fields of the current form.
		/// </summary>
		/// <param name="Process">Form defining the order and editability.</param>
		/// <param name="Properties">Mapped identity properties.</param>
		/// <param name="Attachments">Photos and documents to display.</param>
		/// <param name="Invalid">Mappings with review issues.</param>
		/// <returns>The ordered summary sections.</returns>
		internal static KycSummaryModel BuildKycSummary(KycProcess Process, IEnumerable<Property> Properties,
			IEnumerable<LegalIdentityAttachment> Attachments, ISet<string> Invalid)
		{
			CultureInfo Culture = CultureInfo.CurrentCulture;
			KycOrderingComparer Comparer = new(Process);
			Dictionary<string, string> Values = new(StringComparer.OrdinalIgnoreCase);
			foreach (Property Property in Properties)
			{
				if (Property is not null && !string.IsNullOrWhiteSpace(Property.Name) && !string.IsNullOrWhiteSpace(Property.Value))
					Values[Property.Name] = Property.Value.Trim();
			}

			string? BirthDate = FormatDate(Values.GetValueOrDefault(Constants.XmppProperties.BirthDay),
				Values.GetValueOrDefault(Constants.XmppProperties.BirthMonth),
				Values.GetValueOrDefault(Constants.XmppProperties.BirthYear), "D", Culture);
			if (BirthDate is not null)
				Values[Constants.CustomXmppProperties.BirthDate] = BirthDate;

			string? RepresentativeDate = FormatDate(Values.GetValueOrDefault("ORGREPBDAY"),
				Values.GetValueOrDefault("ORGREPBMONTH"), Values.GetValueOrDefault("ORGREPBYEAR"), "d", Culture);
			if (RepresentativeDate is not null)
				Values["ORGREPBDATE"] = RepresentativeDate;

			List<DisplayQuad> Photos = [];
			foreach (LegalIdentityAttachment Attachment in Attachments)
			{
				string? FileName = Attachment.FileName;
				if (string.IsNullOrEmpty(FileName))
					continue;

				string Key = FileName.Split('.')[0];
				Photos.Add(new DisplayQuad(FileName, AttachmentDescription(Key, FileName), Key, Invalid.Contains(Key), Process.IsMappingEditable(Key)));
			}
			Photos.Sort(Comparer.CompareItems);

			return new KycSummaryModel(
			[
				Section(KycSummary.Personal, personal),
				Section(KycSummary.Address, address),
				new KycSummarySection(KycSummary.Attachments, Photos),
				Section(KycSummary.CompanyInfo, company),
				Section(KycSummary.CompanyAddress, companyAddress),
				Section(KycSummary.CompanyRepresentative, representative)
			]);

			KycSummarySection Section(string Id, (string Key, string Label)[] Fields)
			{
				List<DisplayQuad> Items = [];
				foreach ((string Key, string Label) in Fields)
				{
					if (!Values.TryGetValue(Key, out string? Value))
						continue;

					string Text = FormatKycValue(Key, Value, Culture);
					Items.Add(new DisplayQuad(LabelOf(Key, Label), Text, Key, Invalid.Contains(Key), Process.IsMappingEditable(Key)));
				}
				Items.Sort(Comparer.CompareItems);
				return new KycSummarySection(Id, Items);
			}
		}

		private static string FormatKycValue(string Key, string Value, CultureInfo Culture)
		{
			switch (Key)
			{
				case Constants.XmppProperties.Nationality:
				case Constants.XmppProperties.Country:
					return ISO_3166_1.ToName(Value) ?? Value;
				case Constants.XmppProperties.AgeAbove:
					return FormatAgeAbove(Value, Culture);
				case Constants.XmppProperties.Gender:
					string ResourceKey = Value.ToUpperInvariant() switch
					{
						"M" or "MALE" => nameof(AppResources.Male),
						"F" or "FEMALE" => nameof(AppResources.Female),
						_ => nameof(AppResources.Other)
					};
					LocalizedString Text = ServiceRef.Localizer[ResourceKey, false];
					return Text.ResourceNotFound ? Value : Text.Value;
				default:
					return Value;
			}
		}

		private static string AttachmentDescription(string Key, string FileName)
		{
			string? ResourceKey = Key switch
			{
				"Passport" => nameof(AppResources.Attachment_Passport),
				"IdCardFront" => nameof(AppResources.Attachment_IdCardFront),
				"IdCardBack" => nameof(AppResources.Attachment_IdCardBack),
				"DriverLicenseFront" => nameof(AppResources.Attachment_DriverLicenseFront),
				"DriverLicenseBack" => nameof(AppResources.Attachment_DriverLicenseBack),
				"ProfilePhoto" => nameof(AppResources.Attachment_ProfilePhoto),
				"ORGAOA" => nameof(AppResources.Attachment_ArticleOfAssociation),
				_ => null
			};
			if (ResourceKey is null)
				return FileName;

			LocalizedString Text = ServiceRef.Localizer[ResourceKey, false];
			return Text.ResourceNotFound ? Key : Text.Value;
		}

		/// <summary>
		/// Groups identity properties in their original order, showing the first non-empty value for each name.
		/// </summary>
		/// <param name="Identity">Identity to display.</param>
		/// <param name="Culture">Culture for dates and age thresholds.</param>
		/// <returns>The grouped identity details.</returns>
		public static IdentityGroupsResult BuildIdentityGroups(LegalIdentity Identity, CultureInfo? Culture = null)
		{
			Culture ??= CultureInfo.CurrentCulture;
			IdentityGroupsResult Result = new();
			HashSet<string> Used = new(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, (List<DisplayField> Group, string? Label)> Fields = new(StringComparer.OrdinalIgnoreCase);
			Register(personal, Result.Personal);
			Register(address, Result.Personal);
			Register(company, Result.Organization);
			Register(companyAddress, Result.Organization);
			Register(technical, Result.Technical);

			// The combined name and trade name are grouped only on the form. On an issued ID they use their raw keys.
			Fields.Remove(Constants.XmppProperties.FullName);
			Fields.Remove("ORGTRADENAME");

			string? BirthDate = FormatDate(Identity[Constants.XmppProperties.BirthDay], Identity[Constants.XmppProperties.BirthMonth],
				Identity[Constants.XmppProperties.BirthYear], "d", Culture);
			if (BirthDate is not null)
			{
				AddField(Constants.CustomXmppProperties.BirthDate, BirthDate);
				Used.Add(Constants.XmppProperties.BirthDay);
				Used.Add(Constants.XmppProperties.BirthMonth);
				Used.Add(Constants.XmppProperties.BirthYear);
			}
			else
			{
				Fields[Constants.XmppProperties.BirthDay] = (Result.Personal, null);
				Fields[Constants.XmppProperties.BirthMonth] = (Result.Personal, null);
				Fields[Constants.XmppProperties.BirthYear] = (Result.Personal, null);
			}

			foreach (Property? Property in Identity.Properties ?? [])
			{
				if (Property is null || string.IsNullOrWhiteSpace(Property.Value) || !Used.Add(Property.Name))
					continue;

				string Value = Property.Name.Equals(Constants.XmppProperties.AgeAbove, StringComparison.OrdinalIgnoreCase)
					? FormatAgeAbove(Property.Value, Culture)
					: Property.Value;
				AddField(Property.Name, Value);
			}

			AddField(Constants.CustomXmppProperties.Neuro_Id, Identity.Id ?? string.Empty);
			AddField(Constants.CustomXmppProperties.Provider, Identity.Provider ?? string.Empty);
			AddField(Constants.CustomXmppProperties.State, ServiceRef.Localizer["IdentityState_" + Identity.State.ToString()]);
			AddField(Constants.CustomXmppProperties.Created, Identity.Created.ToString("g", Culture));
			AddField(Constants.CustomXmppProperties.Updated, Identity.Updated.ToString("g", Culture));
			AddField(Constants.CustomXmppProperties.From, Identity.From.ToString("d", Culture));
			AddField(Constants.CustomXmppProperties.To, Identity.To.ToString("d", Culture));
			return Result;

			void Register((string Key, string Label)[] Members, List<DisplayField> Group)
			{
				foreach ((string Key, string Label) in Members)
					Fields.Add(Key, (Group, Label));
			}

			void AddField(string Key, string Value)
			{
				if (Fields.TryGetValue(Key, out (List<DisplayField> Group, string? Label) Field))
					Field.Group.Add(new DisplayField(Key, LabelOf(Key, Field.Label), Value));
				else
					Result.Other.Add(new DisplayField(Key, Key, Value));
			}
		}

		private static string LabelOf(string Key, string? ResourceKey)
		{
			string? Label = ResourceKey is null ? null : ServiceRef.Localizer[ResourceKey].Value;
			return string.IsNullOrEmpty(Label) ? Key : Label;
		}

		private static string? FormatDate(string? Day, string? Month, string? Year, string Format, CultureInfo Culture)
		{
			if (!int.TryParse(Day, out int DayNumber) || !int.TryParse(Month, out int MonthNumber) || !int.TryParse(Year, out int YearNumber))
				return null;

			try
			{
				return new DateTime(YearNumber, MonthNumber, DayNumber).ToString(Format, Culture);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Formats an AGEABOVE claim for display, such as "18 or older".
		/// </summary>
		/// <param name="Value">The claimed age threshold.</param>
		/// <param name="Culture">The display culture.</param>
		/// <returns>The localized display text, or the raw value if it is not a whole number.</returns>
		private static string FormatAgeAbove(string Value, CultureInfo Culture)
		{
			if (!int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Age))
				return Value;

			LocalizedString Format = ServiceRef.Localizer[nameof(AppResources.AgeAboveValue), false];
			return Format.ResourceNotFound
				? Age.ToString(Culture)
				: string.Format(Culture, Format.Value, Age);
		}
	}
}
