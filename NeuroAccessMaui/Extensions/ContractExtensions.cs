using System.Globalization;
using System.Text;
using System.Xml;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Pages.Contracts;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using NeuroAccessMaui.UI.Popups.Files;
using Waher.Content.Markdown;
using Waher.Content.Markdown.Functions;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.HumanReadable;
using Waher.Runtime.Geo;

namespace NeuroAccessMaui.Extensions
{
	/// <summary>
	/// Extensions for the <see cref="Contract"/> class.
	/// </summary>
	public static class ContractExtensions
	{
		/// <summary>
		/// Returns the language to use when displaying a contract on the device
		/// </summary>
		/// <param name="Contract">Contract</param>
		/// <returns>Language to use when displaying contract.</returns>
		public static string DeviceLanguage(this Contract Contract)
		{
			string[] Languages = Contract.GetLanguages();
			string Language = System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

			foreach (string Option in Languages)
			{
				if (string.Equals(Option.Before("-"), Language, StringComparison.OrdinalIgnoreCase))
					return Option;
			}

			return Contract.DefaultLanguage;
		}

		/// <summary>
		/// Builds the contract's human-readable text, in the language closest to <paramref name="Language"/>, as a text
		/// model for a <see cref="MarkdownView"/>. Parameters without a value show their guide text as missing values.
		/// Encrypted values, values that aren't saved in the contract, values from signers' IDs and places are marked, as the
		/// contract shows them once it exists.
		/// </summary>
		/// <param name="Contract">Contract reference.</param>
		/// <param name="Language">Desired language</param>
		/// <returns>Text model, or null if the contract has no human-readable text.</returns>
		public static async Task<MarkdownModel?> ToMarkdownModel(this Contract Contract, string Language)
		{
			HumanReadableText? Text = Contract.Select(Contract.ForHumans, Language);
			if (Text is null)
				return null;

			(HumanReadableText Marked, MarkdownBuildOptions Options) = await Contract.MarkDetailsAsync(Text, false);

			MarkdownDocument Doc = await Marked.GenerateMarkdownDocument(Contract);
			return await MarkdownModel.FromDocumentAsync(Doc, Options);
		}

		/// <summary>
		/// Marks the details of a contract's text that get a mark of their own where the text shows them: encrypted values,
		/// values that aren't saved in the contract, values from signers' IDs, files from signers' IDs, which open the file,
		/// and places, which open a map. Other values and blanks are left as they are.
		/// </summary>
		/// <remarks>
		/// The text itself is not changed. A copy of it gets <see cref="MdDetailMarkers"/> as text around each marked
		/// parameter, so the text model knows which parameter a piece of the Markdown shows. Write the copy as Markdown, and
		/// build the text model with the options returned. A file is shown from the bytes the contract holds, under the name
		/// of its mark in <see cref="MarkdownBuildOptions.DetailFiles"/>.
		/// </remarks>
		/// <param name="Contract">The contract the text belongs to.</param>
		/// <param name="Text">The text, in the language it is read in.</param>
		/// <param name="IsCreating">If the contract is being created, so the person creating it has every value they filled
		/// in.</param>
		/// <returns>The text to write as Markdown, and the options to build its text model with.</returns>
		public static async Task<(HumanReadableText Text, MarkdownBuildOptions Options)> MarkDetailsAsync(this Contract Contract,
			HumanReadableText Text, bool IsCreating)
		{
			try
			{
				// A contract without a detail that can be marked keeps its text as it is, without a copy.
				if (!(Contract.Parameters ?? []).Any(CanBeMarked))
					return (Text, MarkdownBuildOptions.Contract);

				string Language = string.IsNullOrEmpty(Text.Language) ? Contract.DeviceLanguage() : Text.Language;
				ContractDetailWording Wording = DetailWording();
				List<ContractDetailMark> Marks = [];
				Dictionary<string, EmbeddedFile> Files = new(StringComparer.Ordinal);
				Dictionary<string, int> Numbers = new(StringComparer.Ordinal);
				bool HasKey = HasContractKey(Contract);

				// The markers carry a token of this render, so markers a template or a value holds are read as text.
				string Token = MdDetailMarkers.NewToken();

				StringBuilder Xml = new();
				Text.Serialize(Xml);

				XmlDocument Doc = new()
				{
					PreserveWhitespace = true
				};
				Doc.LoadXml(Xml.ToString());

				if (Doc.DocumentElement is not XmlElement Root)
					return (Text, MarkdownBuildOptions.Contract);

				List<XmlElement> References = [];
				FindParameters(Root, References);

				foreach (XmlElement Reference in References)
				{
					string Name = Reference.GetAttribute("name");

					if (!Numbers.TryGetValue(Name, out int Number))
					{
						Number = -1;

						// A plain value is shown as it is, so its facts, which take a render of their own, aren't worked out.
						if (Contract.TryGetParameter(Name, out Parameter Parameter) && CanBeMarked(Parameter))
						{
							EmbeddedFile? File = Parameter is RoleParameter { HasAttachmentValue: true } FileReference
								? FileReference.GetFile(await Contract.FileSourceTextAsync(FileReference))
								: null;

							ContractDetailFacts Facts = await GetDetailFactsAsync(Contract, Parameter, Language, IsCreating, File);
							ContractDetailMark Mark = ContractDetailMarkRules.Choose(Facts with { HasKey = HasKey }, Wording);

							if (Mark.IsMarked)
							{
								Number = Marks.Count;
								Marks.Add(Mark);

								if (File is not null && Mark.Kind == ContractDetailMarkKind.RoleFile)
									Files[Mark.Name] = File;
							}
						}

						Numbers[Name] = Number;
					}

					if (Number < 0 || Reference.ParentNode is not XmlNode Parent)
						continue;

					XmlElement Before = Doc.CreateElement("text");
					Before.InnerText = MdDetailMarkers.Open(Token, Number);
					XmlElement After = Doc.CreateElement("text");
					After.InnerText = MdDetailMarkers.Close(Token);

					Parent.InsertBefore(Before, Reference);
					Parent.InsertAfter(After, Reference);
				}

				if (Marks.Count == 0)
					return (Text, MarkdownBuildOptions.Contract);

				return (HumanReadableText.Parse(Root), MarkdownBuildOptions.Contract with
				{
					DetailMarks = Marks,
					DetailToken = Token,
					DetailFiles = Files
				});
			}
			catch (Exception Ex)
			{
				// The text is still shown, as it was before details were marked.
				ServiceRef.LogService.LogException(Ex);
				return (Text, MarkdownBuildOptions.Contract);
			}
		}

		/// <summary>
		/// Gets the words the marks on a contract's details use, in the user's language.
		/// </summary>
		/// <returns>The words.</returns>
		public static ContractDetailWording DetailWording()
		{
			return new ContractDetailWording
			{
				Hidden = ServiceRef.Localizer[nameof(AppResources.ContractDetailHidden)],
				HiddenFromYou = ServiceRef.Localizer[nameof(AppResources.ParameterEncryptedNotAvailable)],
				HiddenSpoken = ServiceRef.Localizer[nameof(AppResources.ContractDetailHiddenSpoken)],
				NotSaved = ServiceRef.Localizer[nameof(AppResources.ParameterNotStored)],
				NotSavedInContract = ServiceRef.Localizer[nameof(AppResources.ParameterNotSavedInContract)],
				NotSavedSpoken = ServiceRef.Localizer[nameof(AppResources.ContractDetailNotSavedSpoken)],
				EncryptedSpoken = ServiceRef.Localizer[nameof(AppResources.ContractDetailEncryptedSpoken)],
				RoleSpoken = ServiceRef.Localizer[nameof(AppResources.ContractDetailRoleSpoken)],
				GeoSpoken = ServiceRef.Localizer[nameof(AppResources.ContractDetailGeoSpoken)],
				ImageFileSpoken = ServiceRef.Localizer[nameof(AppResources.FileOpensPhotoSpoken)],
				OtherFileSpoken = ServiceRef.Localizer[nameof(AppResources.FileOpensInAnotherAppSpoken)],
				OnlyPeopleInContract = ServiceRef.Localizer[nameof(AppResources.ParameterOnlyPeopleInContract)],
				WhenRoleSigns = ServiceRef.Localizer[nameof(AppResources.ParameterAddedOnSigning)],
				FromRoleId = ServiceRef.Localizer[nameof(AppResources.ParameterFromId)],
				TitleWithValue = ServiceRef.Localizer[nameof(AppResources.ContractDetailTitleValue)],
				EncryptedNote = ServiceRef.Localizer[nameof(AppResources.ContractDetailEncryptedNote)],
				EncryptedNoteReader = ServiceRef.Localizer[nameof(AppResources.ContractDetailEncryptedNoteReader)],
				TransientNote = ServiceRef.Localizer[nameof(AppResources.ContractDetailTransientNote)],
				RoleNote = ServiceRef.Localizer[nameof(AppResources.ContractDetailRoleNote)]
			};
		}

		/// <summary>
		/// Names a detail a contract takes from a signer's ID, such as "Seller's name", from the role and the property of the
		/// ID it is taken from.
		/// </summary>
		/// <param name="Role">The role, such as "Seller".</param>
		/// <param name="Property">The property of the ID, such as <c>FULLNAME</c>.</param>
		/// <param name="Label">The parameter's own label, used when the app has no name of its own for the property.</param>
		/// <returns>The name.</returns>
		public static string RoleDetailLabel(string Role, string? Property, string Label)
		{
			string? PropertyLabel = FriendlyPropertyLabel(Property);
			if (PropertyLabel is null)
				return Label;

			return ServiceRef.Localizer[nameof(AppResources.ContractRoleDetail), Role, PropertyLabel];
		}

		/// <summary>
		/// Names a property of an ID in sentence case, to stand in the middle of a sentence, such as "name" for
		/// <c>FULLNAME</c>.
		/// </summary>
		/// <param name="Property">The property of the ID.</param>
		/// <returns>The name, or null when the app has no name of its own for the property.</returns>
		public static string? FriendlyPropertyLabel(string? Property)
		{
			string? Key = ContractDetailMarkRules.PropertyLabelKey(Property);
			if (Key is null)
				return null;

			string Label = ServiceRef.Localizer[Key];
			return ContractDetailMarkRules.SentenceCase(Label, LocalizationManager.Current.CurrentCulture);
		}

		/// <summary>
		/// Names a file of an ID, such as "Photo of face" for <c>ProfilePhoto</c>, from the property of the role parameter that
		/// refers to it or its file name.
		/// </summary>
		/// <param name="Property">The role parameter's property, such as <c>ProfilePhoto</c>.</param>
		/// <param name="FileName">The file's name, such as <c>ProfilePhoto.jpg</c>.</param>
		/// <returns>The app's name for the file, or else its file name or the property.</returns>
		public static string FileLabel(string? Property, string? FileName)
		{
			string? Key = ContractIdFileRules.LabelKey(Property) ?? ContractIdFileRules.LabelKey(FileName);
			if (Key is not null)
				return ServiceRef.Localizer[Key];

			if (!string.IsNullOrWhiteSpace(FileName))
				return FileName.Trim();

			return Property ?? string.Empty;
		}

		/// <summary>
		/// Gets the file a role parameter took from its signer's ID when they signed, from the bytes the contract holds.
		/// </summary>
		/// <param name="Parameter">The role parameter.</param>
		/// <param name="Subtitle">Where the file comes from, for the line under its title when it is opened, or null.</param>
		/// <returns>The file, or null when the parameter holds none.</returns>
		public static EmbeddedFile? GetFile(this RoleParameter Parameter, string? Subtitle = null)
		{
			if (!Parameter.HasAttachmentValue || Parameter.EncodedAttachment is not byte[] Bytes)
				return null;

			return new EmbeddedFile(Bytes, Parameter.AttachmentContentType, Parameter.AttachmentFileName)
			{
				Subtitle = Subtitle
			};
		}

		/// <summary>
		/// Says where a file a role parameter took comes from, such as "From Elin Berg's ID, added when they signed on 30 Nov
		/// 2026", or "From your ID, added when you signed on 30 Nov 2026". The signature is the role's signature by the ID the
		/// file is from, or else the role's signature the parameter is for.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="Parameter">The role parameter, which holds a file.</param>
		/// <returns>The line.</returns>
		public static async Task<string> FileSourceTextAsync(this Contract Contract, RoleParameter Parameter)
		{
			string Role = Parameter.Role ?? string.Empty;
			string? FileLegalId = Parameter.AttachmentLegalId?.Value;

			ClientSignature[] RoleSignatures = [.. (Contract.ClientSignatures ?? [])
				.Where(Signature => Signature.Role == Role)
				.OrderBy(Signature => Signature.Timestamp)];

			ClientSignature? Signer = RoleSignatures.FirstOrDefault(Signature =>
				string.Equals(Signature.LegalId, FileLegalId, StringComparison.OrdinalIgnoreCase));

			if (Signer is null && Parameter.Index >= 1 && Parameter.Index <= RoleSignatures.Length)
				Signer = RoleSignatures[Parameter.Index - 1];

			if (Signer is null)
				return ServiceRef.Localizer[nameof(AppResources.ParameterFromId), Role];

			string Date = Signer.Timestamp.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
			string? MyId = ServiceRef.TagProfile.LegalIdentity?.Id;

			if (!string.IsNullOrEmpty(MyId) && string.Equals(Signer.LegalId, MyId, StringComparison.OrdinalIgnoreCase))
				return ServiceRef.Localizer[nameof(AppResources.ContractFileFromYou), Date];

			string Name = await ContactInfo.GetFriendlyName(Signer.LegalId);
			return ServiceRef.Localizer[nameof(AppResources.ContractFileFromSigner), Name, Date];
		}

		/// <summary>
		/// Tells how a parameter's value is kept in the contract.
		/// </summary>
		/// <param name="Protection">The parameter's protection.</param>
		/// <returns>How the value is kept.</returns>
		public static ContractDetailProtection ProtectionOf(ProtectionLevel Protection)
		{
			return Protection switch
			{
				ProtectionLevel.Encrypted => ContractDetailProtection.Encrypted,
				ProtectionLevel.Transient => ContractDetailProtection.Transient,
				_ => ContractDetailProtection.Normal
			};
		}

		/// <summary>
		/// Checks if the phone has the contract's key: if it could read any of the contract's encrypted values. Every encrypted
		/// parameter is encrypted, an empty one too, so one without a value is hidden only when no encrypted value can be read.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <returns>If the phone has the key.</returns>
		public static bool HasContractKey(Contract Contract)
		{
			foreach (Parameter Parameter in Contract.Parameters ?? [])
			{
				if (Parameter is not RoleParameter && Parameter.Protection == ProtectionLevel.Encrypted && HasValue(Parameter))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Checks if a parameter can get a mark of its own where the contract's text shows it, as
		/// <see cref="ContractDetailMarkRules.CanBeMarked"/> decides.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>If it can be marked.</returns>
		private static bool CanBeMarked(Parameter Parameter)
		{
			return ContractDetailMarkRules.CanBeMarked(Parameter is RoleParameter, ProtectionOf(Parameter.Protection),
				Parameter is GeoParameter);
		}

		/// <summary>
		/// Checks if a parameter holds a value this phone can show.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>If it has a value.</returns>
		private static bool HasValue(Parameter Parameter)
		{
			object? Value = Parameter.ObjectValue;
			return Value is not null && !(Value is string Text && Text.Length == 0);
		}

		/// <summary>
		/// Gets what is known about a parameter where the contract's text shows it.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Language">The language the text is read in.</param>
		/// <param name="IsCreating">If the contract is being created.</param>
		/// <param name="File">The file the parameter took from its signer's ID, or null when it holds none.</param>
		/// <returns>The facts.</returns>
		private static async Task<ContractDetailFacts> GetDetailFactsAsync(Contract Contract, Parameter Parameter, string Language,
			bool IsCreating, EmbeddedFile? File)
		{
			string? Description = null;

			try
			{
				if (Parameter.Descriptions is not null && Parameter.Descriptions.Length > 0)
					Description = (await Contract.ToPlainText(Parameter.Descriptions, Language))?.Trim();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			string Label = ObservableParameter.LabelOf(Description, Parameter.Guide, Parameter.Name);
			string? Role = null;

			if (Parameter is RoleParameter RoleParameter)
			{
				Role = RoleParameter.Role ?? string.Empty;
				Label = RoleDetailLabel(Role, RoleParameter.Property, Label);
			}

			return new ContractDetailFacts
			{
				Name = Parameter.Name,
				Label = Label,
				Protection = ProtectionOf(Parameter.Protection),
				Value = await GetShownValueAsync(Contract, Parameter, Language),
				HasProtectedValue = Parameter.ProtectedValue is not null,
				Role = Role,
				IsCreating = IsCreating,
				Place = PlaceOf(Parameter),
				IsFile = File is not null,
				IsImageFile = File?.IsImage ?? false,
				FileType = File?.TypeText
			};
		}

		/// <summary>
		/// Gets the place a parameter holds, in degrees.
		/// </summary>
		/// <param name="Parameter">The parameter.</param>
		/// <returns>The place, or null when the parameter isn't a place or has none.</returns>
		private static (double Latitude, double Longitude)? PlaceOf(Parameter Parameter)
		{
			if (Parameter is GeoParameter { Value: GeoPosition Position })
				return (Position.Latitude, Position.Longitude);

			return null;
		}

		/// <summary>
		/// Gets a parameter's value as the contract's text shows it, as plain text, such as "1 500".
		/// </summary>
		/// <param name="Contract">The contract.</param>
		/// <param name="Parameter">The parameter.</param>
		/// <param name="Language">The language the text is read in.</param>
		/// <returns>The value, what a file from an ID is, such as "Photo of face", or null when the parameter has none this phone
		/// can show.</returns>
		private static async Task<string?> GetShownValueAsync(Contract Contract, Parameter Parameter, string Language)
		{
			if (!HasValue(Parameter))
				return null;

			// The renderer would write the name of the decoded file's type, so a file is named instead.
			if (Parameter is RoleParameter { HasAttachmentValue: true } FileReference)
				return FileLabel(FileReference.Property, FileReference.AttachmentFileName);

			try
			{
				// The value is written by the same renderer as the text, in a text of its own.
				XmlDocument Doc = new();
				XmlElement Root = Doc.CreateElement("humanReadableText");
				Root.SetAttribute("xml:lang", Language);
				Doc.AppendChild(Root);

				XmlElement Paragraph = Doc.CreateElement("paragraph");
				Root.AppendChild(Paragraph);

				XmlElement Reference = Doc.CreateElement("parameter");
				Reference.SetAttribute("name", Parameter.Name);
				Paragraph.AppendChild(Reference);

				string Shown = (await HumanReadableText.Parse(Root).GeneratePlainText(Contract)).Trim();
				return Shown.Length > 0 ? Shown : Parameter.StringValue;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Parameter.StringValue;
			}
		}

		/// <summary>
		/// Finds the parameter references in a text's XML, in reading order.
		/// </summary>
		/// <param name="Node">The XML to look in.</param>
		/// <param name="Found">The references found so far.</param>
		private static void FindParameters(XmlNode Node, List<XmlElement> Found)
		{
			foreach (XmlNode Child in Node.ChildNodes)
			{
				if (Child is not XmlElement Element)
					continue;

				if (Element.LocalName == "parameter")
					Found.Add(Element);
				else
					FindParameters(Element, Found);
			}
		}
	}
}
