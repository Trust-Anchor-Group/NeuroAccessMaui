using Waher.Events.Statistics;

namespace NeuroAccessMaui
{

	public static class RegexBackups
	{
		/// <summary>
		/// Regex pattern for validating Neuro-Feature tokens.
		/// </summary>
		public const string IotId = """iotid:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+)""";

		public const string NeuroFeatures = """nfeat:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+)""";

		public const string Smartcontract = """iotsc:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+)([?][^\s=&]+=[^\s&]*(&[^\s=&]+=[^\s&]*)*)?""";
		
		// ((iotid:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+))|(nfeat:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+))|(iotsc:(?:([^@\/<>'\"\s]+)@)([^@\/<>'\"\s]+)([?][^\s=&]+=[^\s&]*(&[^\s=&]+=[^\s&]*)*)?)|(edaler:[^\s=;]+=[^\s;]*(;[^\s=;]+=[^\s;]*)*))

	}
	/// <summary>
	/// A set of never changing property constants and helpful values.
	/// </summary>
	public static class Constants
	{
		/// <summary>
		/// A generic "no value available" string.
		/// </summary>
		public const string NotAvailableValue = "-";

		/// <summary>
		/// A maximum number of pixels to render for images, downscaling them if necessary.
		/// </summary>
		public const int MaxRenderedImageDimensionInPixels = 800;

		/// <summary>
		/// Stable event identifiers used for server-side event routing.
		/// </summary>
		public static class LogEventIds
		{
			/// <summary>
			/// Identifies terminal travel-document NFC attempt telemetry.
			/// </summary>
			public const string TravelDocumentNfcScanTelemetry = "TravelDocumentNfcScanTelemetry";

			/// <summary>
			/// Identifies successful identity-application submission telemetry.
			/// </summary>
			public const string IdApplicationSubmittedTelemetry = "IdApplicationSubmittedTelemetry";

			/// <summary>
			/// Identifies authoritative identity approval telemetry.
			/// </summary>
			public const string IdApprovedTelemetry = "IdApprovedTelemetry";

			/// <summary>
			/// Identifies authoritative identity rejection telemetry.
			/// </summary>
			public const string IdRejectedTelemetry = "IdRejectedTelemetry";
		}

		/// <summary>
		/// Application-related constants.
		/// </summary>
		public static class Application
		{
			/// <summary>
			/// Name of application
			/// </summary>
			public const string Name = "Neuro-Access";
		}

		/// <summary>
		/// Authentication constants
		/// </summary>
		public static class Security
		{
			/// <summary>
			/// Minimum length for password
			/// </summary>
			public const int MinPasswordLength = 6;

			/// <summary>
			/// A password score value equal to or higher than this is considered medium security.
			/// </summary>
			public const double MediumSecurityScoreThreshold = 40.0;

			/// <summary>
			/// A password score value equal to or higher than this is considered high security.
			/// </summary>
			public const double HighSecurityPasswordScoreThreshold = 55.0;

			/// <summary>
			/// A password score value equal to or higher than this is considered to be of the highest security.
			/// </summary>
			public const double MaxSecurityPasswordScoreThreshold = 70.0;

			/// <summary>
			/// Minimum number of symbols from at least two character classes (digits, letters, other) in a password.
			/// </summary>
			public const int MinPasswordSymbolsFromDifferentClasses = 0;

			/// <summary>
			/// Maximum number of identical symbols in a password.
			/// </summary>
			public const int MaxPasswordIdenticalSymbols = 6;

			/// <summary>
			/// Maximum number of sequenced symbols in a password.
			/// </summary>
			public const int MaxPasswordSequencedSymbols = 3;

			/// <summary>
			/// Maximum allowed consecutive repeating identical symbols before blocking
			/// </summary>
			public const int MaxPasswordRepeatingRun = 6;
		}

		/// <summary>
		/// Language Codes
		/// </summary>
		public static class LanguageCodes
		{
			/// <summary>
			/// The default language code.
			/// </summary>
			public const string Default = "en-US";
		}

		/// <summary>
		/// XML Schemes (namespaces used also as schema registration keys) + packaged file names.
		/// </summary>
		public static class Schemes
		{
			// Namespace constants (as declared in XSD targetNamespace) - also used as schema registration keys.
			public const string NeuroAccessBrandingV1 = "urn:neuroaccess:branding:1.0";
			public const string NeuroAccessBrandingV2 = "urn:neuroaccess:branding:2.0";
			public const string NeuroAccessBrandingV2Url = "https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd";
			public const string KYCProcess = "urn:neuroaccess:kyc:1.0";
			public const string NeuroAccessKycProcessUrl = "https://paiwise.tagroot.io/Schema/NeuroAccessKycProcess.xsd";

			// Packaged schema file names (Resources/Raw flattened by MauiAsset)
			public const string BrandingDescriptorV1File = "NeuroAccessBrandingV1.xsd";
			public const string BrandingDescriptorV2File = "NeuroAccessBrandingV2.xsd";
			public const string KycProcessFile = "KYCProcess.xsd"; // Legacy alias retained for compatibility.
			public const string NeuroAccessKycProcessFile = "NeuroAccessKycProcess.xsd";

			// Namespace key groups allow validation fallback during the URL migration.
			public static readonly string[] KycNamespaceKeys = new string[]
			{
				NeuroAccessKycProcessUrl,
				KYCProcess,
			};

			public static readonly string[] BrandingV2NamespaceKeys = new string[]
			{
				NeuroAccessBrandingV2Url,
				NeuroAccessBrandingV2,
			};
		}

		/// <summary>
		/// IoT Schemes
		/// </summary>
		public static class UriSchemes
		{
			/// <summary>
			/// The App's URI Scheme (neuroaccess)
			/// </summary>
			public const string NeuroAccess = "neuroaccess";

			/// <summary>
			/// The IoT ID URI Scheme (iotid)
			/// </summary>
			public const string IotId = "iotid";

			/// <summary>
			/// The IoT Discovery URI Scheme (iotdisco)
			/// </summary>
			public const string IotDisco = "iotdisco";

			/// <summary>
			/// The IoT Smart Contract URI Scheme (iotsc)
			/// </summary>
			public const string IotSc = "iotsc";

			/// <summary>
			/// TAG Signature (Quick-Login) URI Scheme (tagsign)
			/// </summary>
			public const string TagSign = "tagsign";

			/// <summary>
			/// eDaler URI Scheme (edaler)
			/// </summary>
			public const string EDaler = "edaler";

			/// <summary>
			/// eDaler URI Scheme (edaler)
			/// </summary>
			public const string NeuroFeature = "nfeat";

			/// <summary>
			/// Onboarding URI Scheme (obinfo)
			/// </summary>
			public const string Onboarding = "obinfo";

			/// <summary>
			/// XMPP URI Scheme (xmpp)
			/// </summary>
			public const string Xmpp = "xmpp";

			/// <summary>
			/// AES-256-encrypted data.
			/// </summary>
			public const string Aes256 = "aes256";

			/// <summary>
			/// Gets the predefined scheme from an IoT Code
			/// </summary>
			/// <param name="Url">The URL to parse.</param>
			/// <returns>URI Scheme</returns>
			public static string? GetScheme(string Url)
			{
				if (string.IsNullOrWhiteSpace(Url))
					return null;

				int i = Url.IndexOf(':');
				if (i < 0)
					return null;

				Url = Url[..i].ToLowerInvariant();

				return Url switch
				{
					IotId or
					IotDisco or
					IotSc or
					TagSign or
					EDaler or
					NeuroFeature or
					Onboarding or
					Xmpp or
					NeuroAccess => Url,
					_ => null,
				};
			}

			/// <summary>
			/// Checks if the specified code starts with the IoT ID scheme.
			/// </summary>
			/// <param name="Url">The URL to check.</param>
			/// <returns>If URI is an ID scheme</returns>
			public static bool StartsWithIdScheme(string Url)
			{
				return !string.IsNullOrWhiteSpace(Url) &&
					Url.StartsWith(IotId + ":", StringComparison.InvariantCultureIgnoreCase);
			}

			/// <summary>
			/// Generates a IoT Scan Uri form the specified id.
			/// </summary>
			/// <param name="id">The Id to use when generating the Uri.</param>
			/// <returns>Smart Contract URI</returns>
			public static string CreateSmartContractUri(string id)
			{
				return IotSc + ":" + id;
			}

			/// <summary>
			/// Generates a IoT ID Uri form the specified id.
			/// </summary>
			/// <param name="id">The Id to use when generating the Uri.</param>
			/// <returns>Identity URI</returns>
			public static string CreateIdUri(string id)
			{
				return IotId + ":" + id;
			}

			/// <summary>
			/// Generates a Neuro-Feature ID Uri form the specified id.
			/// </summary>
			/// <param name="id">The Id to use when generating the Uri.</param>
			/// <returns>Neuro-Feature URI</returns>
			public static string CreateTokenUri(string id)
			{
				return NeuroFeature + ":" + id;
			}

			/// <summary>
			/// Removes the URI Schema from an URL.
			/// </summary>
			/// <param name="Url">The URL to parse and extract the URI schema from.</param>
			/// <returns>URI, without schema</returns>
			public static string? RemoveScheme(string Url)
			{
				string? Scheme = GetScheme(Url);

				if (string.IsNullOrEmpty(Scheme))
					return null;

				return Url[(Scheme.Length + 1)..];
			}

			/// <summary>
			/// Rewrites an application link written as <c>scheme://data</c> to the <c>scheme:data</c> form that link handlers read.
			/// </summary>
			/// <remarks>
			/// Only the predefined application schemes are rewritten, so web links and other schemes keep their authority.
			/// </remarks>
			/// <param name="Url">The link text.</param>
			/// <returns>The link in <c>scheme:data</c> form, or <paramref name="Url"/> unchanged if it is not an application link
			/// written with <c>//</c>.</returns>
			public static string Normalize(string Url)
			{
				string? Scheme = GetScheme(Url);
				if (Scheme is null)
					return Url;

				int DataStart = Scheme.Length + 1;
				if (!Url.AsSpan(DataStart).StartsWith("//", StringComparison.Ordinal))
					return Url;

				return Url[..DataStart] + Url[(DataStart + 2)..];
			}
		}

		/// <summary>
		/// MIME Types
		/// </summary>
		public static class MimeTypes
		{
			/// <summary>
			/// The JPEG MIME type.
			/// </summary>
			public const string Jpeg = "image/jpeg";

			/// <summary>
			/// The PNG MIME type.
			/// </summary>
			public const string Png = "image/png";
		}

		/// <summary>
		/// Domain names.
		/// </summary>
		public static class Domains
		{
			/// <summary>
			/// Neuro-Access domain.
			/// </summary>
			public const string IdDomain = "id.tagroot.io";

			/// <summary>
			/// Neuro-Access onboarding domain.
			/// </summary>
			public const string OnboardingDomain = "onboarding.id.tagroot.io";
		}

		/// <summary>
		/// Custom XMPP Protocol Properties.
		/// </summary>
		/// <remarks>
		/// These are not standardized, but can be used for fully custom or conjugated properties (BDAY + BMONTH + BYEAR => BDATE)
		/// </remarks>
		public static class CustomXmppProperties
		{
			/// <summary>
			/// Full birthday  
			/// </summary>
			public const string BirthDate = "BDATE";

			/// <summary>
			/// Identity ID
			/// </summary>
			public const string Neuro_Id = "IDENTITY_ID";

			/// <summary>
			/// Issuer / Provider
			/// </summary>
			public const string Provider = "IDENTITY_PROVIDER";

			/// <summary>
			/// Current state (Approved, Rejected, …)
			/// </summary>
			public const string State = "IDENTITY_STATE";

			/// <summary>
			/// When it was created
			/// </summary>
			public const string Created = "IDENTITY_CREATED";

			/// <summary>
			/// When it was last updated
			/// </summary>
			public const string Updated = "IDENTITY_UPDATED";

			/// <summary>
			/// “From” date
			/// </summary>
			public const string From = "IDENTITY_FROM";

			/// <summary>
			/// “To” / expiry date
			/// </summary>
			public const string To = "IDENTITY_TO";

		}


		/// <summary>
		/// XMPP Protocol Properties.
		/// </summary>
		public static class XmppProperties
		{
			/// <summary>
			/// First name
			/// </summary>
			public const string FirstName = "FIRST";

			/// <summary>
			/// Middle names
			/// </summary>
			public const string MiddleNames = "MIDDLE";

			/// <summary>
			/// Last names
			/// </summary>
			public const string LastNames = "LAST";

			/// <summary>
			/// Full name
			/// </summary>
			public const string FullName = "FULLNAME";

			/// <summary>
			/// Personal number
			/// </summary>
			public const string PersonalNumber = "PNR";

			/// <summary>
			/// Address line 1
			/// </summary>
			public const string Address = "ADDR";

			/// <summary>
			/// Address line 2
			/// </summary>
			public const string Address2 = "ADDR2";

			/// <summary>
			/// Area
			/// </summary>
			public const string Area = "AREA";

			/// <summary>
			/// City
			/// </summary>
			public const string City = "CITY";

			/// <summary>
			/// Zip Code
			/// </summary>
			public const string ZipCode = "ZIP";

			/// <summary>
			/// Region
			/// </summary>
			public const string Region = "REGION";

			/// <summary>
			/// Country
			/// </summary>
			public const string Country = "COUNTRY";

			/// <summary>
			/// Nationality
			/// </summary>
			public const string Nationality = "NATIONALITY";

			/// <summary>
			/// Gender
			/// </summary>
			public const string Gender = "GENDER";

			/// <summary>
			/// Birth Day
			/// </summary>
			public const string BirthDay = "BDAY";

			/// <summary>
			/// Birth Month
			/// </summary>
			public const string BirthMonth = "BMONTH";

			/// <summary>
			/// Birth Year
			/// </summary>
			public const string BirthYear = "BYEAR";

			/// <summary>
			/// Minimum age, in whole years, that the identity holder has reached.
			/// </summary>
			public const string AgeAbove = "AGEABOVE";

			/// <summary>
			/// Organization name
			/// </summary>
			public const string OrgName = "ORGNAME";

			/// <summary>
			/// Organization number
			/// </summary>
			public const string OrgNumber = "ORGNR";

			/// <summary>
			/// Organization Address line 1
			/// </summary>
			public const string OrgAddress = "ORGADDR";

			/// <summary>
			/// Organization Address line 2
			/// </summary>
			public const string OrgAddress2 = "ORGADDR2";

			/// <summary>
			/// Organization Area
			/// </summary>
			public const string OrgArea = "ORGAREA";

			/// <summary>
			/// Organization City
			/// </summary>
			public const string OrgCity = "ORGCITY";

			/// <summary>
			/// Organization Zip Code
			/// </summary>
			public const string OrgZipCode = "ORGZIP";

			/// <summary>
			/// Organization Region
			/// </summary>
			public const string OrgRegion = "ORGREGION";

			/// <summary>
			/// Organization Country
			/// </summary>
			public const string OrgCountry = "ORGCOUNTRY";

			/// <summary>
			/// Organization Department
			/// </summary>
			public const string OrgDepartment = "ORGDEPT";

			/// <summary>
			/// Organization Role
			/// </summary>
			public const string OrgRole = "ORGROLE";

			/// <summary>
			/// Device ID
			/// </summary>
			public const string DeviceId = "DEVICE_ID";

			/// <summary>
			/// Jabber ID
			/// </summary>
			public const string Jid = "JID";

			/// <summary>
			/// Phone number
			/// </summary>
			public const string Phone = "PHONE";

			/// <summary>
			/// e-Mail address
			/// </summary>
			public const string EMail = "EMAIL";

			/// <summary>
			/// Domain name.
			/// </summary>
			public const string Domain = "DOMAIN";

			/// <summary>
			/// Apartment
			/// </summary>
			public const string Apartment = "APT";

			/// <summary>
			/// Room
			/// </summary>
			public const string Room = "ROOM";

			/// <summary>
			/// Building
			/// </summary>
			public const string Building = "BLD";

			/// <summary>
			/// Altitude
			/// </summary>
			public const string Altitude = "ALT";

			/// <summary>
			/// Longitude
			/// </summary>
			public const string Longitude = "LON";

			/// <summary>
			/// Latitude
			/// </summary>
			public const string Latitude = "LAT";

			/// <summary>
			/// Class
			/// </summary>
			public const string Class = "CLASS";

			/// <summary>
			/// Key
			/// </summary>
			public const string Key = "KEY";

			/// <summary>
			/// Manufacturer
			/// </summary>
			public const string Manufacturer = "MAN";

			/// <summary>
			/// Meter Location
			/// </summary>
			public const string MeterLocation = "MLOC";

			/// <summary>
			/// MeterNumber
			/// </summary>
			public const string MeterNumber = "MNR";

			/// <summary>
			/// Model
			/// </summary>
			public const string Model = "MODEL";

			/// <summary>
			/// Name
			/// </summary>
			public const string Name = "NAME";

			/// <summary>
			/// Product Information
			/// </summary>
			public const string ProductInformation = "PURL";

			/// <summary>
			/// Registry
			/// </summary>
			public const string Registry = "R";

			/// <summary>
			/// Serial Number
			/// </summary>
			public const string SerialNumber = "SN";

			/// <summary>
			/// Street Name
			/// </summary>
			public const string StreetName = "STREET";

			/// <summary>
			/// Street Number
			/// </summary>
			public const string StreetNumber = "STREETNR";

			/// <summary>
			/// Version
			/// </summary>
			public const string Version = "V";

			/// <summary>
			/// Source ID
			/// </summary>
			public const string SourceId = "SID";

			/// <summary>
			/// Preview identity marker used when promoting preview identities.
			/// </summary>
			public const string Preview = "PREVIEW";

			/// <summary>
			/// Partition
			/// </summary>
			public const string Partition = "PT";

			/// <summary>
			/// Node ID
			/// </summary>
			public const string NodeId = "NID";
		}

		/// <summary>
		/// Generic delay intervals
		/// </summary>
		public static class Delays
		{
			/// <summary>
			/// Default delay interval if waiting for something
			/// </summary>
			public static readonly TimeSpan Default = TimeSpan.FromMilliseconds(50);
		}

		/// <summary>
		/// Timer Intervals
		/// </summary>
		public static class Intervals
		{
			/// <summary>
			/// Delay between a profile change and the automatic save of the profile.
			/// </summary>
			public static readonly TimeSpan AutoSave = TimeSpan.FromSeconds(1);

			/// <summary>
			/// Interval of the safety-net profile save, for changes that do not raise a change notification.
			/// </summary>
			public static readonly TimeSpan AutoSaveFallback = TimeSpan.FromSeconds(30);

			/// <summary>
			/// Delay after the first page is shown before deferred startup work starts.
			/// </summary>
			public static readonly TimeSpan DeferredStartupWork = TimeSpan.FromSeconds(3);

			/// <summary>
			/// Reconnect interval
			/// </summary>
			public static readonly TimeSpan Reconnect = TimeSpan.FromSeconds(10);

			/// <summary>
			/// Wait before the account's password change is tried again
			/// </summary>
			public static readonly TimeSpan PasswordRetry = TimeSpan.FromMinutes(1);

			/// <summary>
			/// Qr interval
			/// </summary>
			public static readonly TimeSpan Qr = TimeSpan.FromSeconds(5);

			/// <summary>
			/// Refresh interval for potentially missed messages
			/// </summary>
			public static readonly TimeSpan ForceRefresh = TimeSpan.FromDays(7);
		}

		/// <summary>
		/// Timer Timeout Values
		/// </summary>
		public static class Timeouts
		{
			/// <summary>
			/// Generic request timeout
			/// </summary>
			public static readonly TimeSpan GenericRequest = TimeSpan.FromSeconds(30);

			/// <summary>
			/// Database timeout
			/// </summary>
			public static readonly TimeSpan Database = TimeSpan.FromSeconds(30);

			/// <summary>
			/// XMPP Connect timeout
			/// </summary>
			public static readonly TimeSpan XmppConnect = TimeSpan.FromSeconds(10);

			/// <summary>
			/// XMPP Init timeout
			/// </summary>
			public static readonly TimeSpan XmppInit = TimeSpan.FromSeconds(1);

			/// <summary>
			/// Upload file timeout
			/// </summary>
			public static readonly TimeSpan UploadFile = TimeSpan.FromSeconds(30);

			/// <summary>
			/// Download file timeout
			/// </summary>
			public static readonly TimeSpan DownloadFile = TimeSpan.FromSeconds(10);

			/// <summary>
			/// Allowed time to watch an Identity
			/// </summary>
			public static readonly TimeSpan IdentityAllowedWatch = TimeSpan.FromSeconds(60);

		}

		public static class Cache
		{
			public static readonly TimeSpan DefaultImageCache = TimeSpan.FromDays(7);
		}

		/// <summary>
		/// Push chennels
		/// </summary>
		public static class PushChannels
		{
			/// <summary>
			/// Messages channel
			/// </summary>
			public const string Messages = "Messages";

			/// <summary>
			/// Petitions channel
			/// </summary>
			public const string Petitions = "Petitions";

			/// <summary>
			/// Identities channel
			/// </summary>
			public const string Identities = "Identities";

			/// <summary>
			/// Contracts channel
			/// </summary>
			public const string Contracts = "Contracts";

			/// <summary>
			/// eDaler channel
			/// </summary>
			public const string EDaler = "eDaler";

			/// <summary>
			/// Tokens channel
			/// </summary>
			public const string Tokens = "Tokens";

			/// <summary>
			/// Provisioning channel
			/// </summary>
			public const string Provisioning = "Provisioning";
		}

		/// <summary>
		/// Names of Effects.
		/// </summary>
		public static class Effects
		{
			/// <summary>
			/// ResolutionGroupName used for resolving Effects.
			/// </summary>
			public const string ResolutionGroupName = "com.tag.NeuroAccess";

			/// <summary>
			/// PasswordMaskTogglerEffect.
			/// </summary>
			public const string PasswordMaskTogglerEffect = "PasswordMaskTogglerEffect";
		}

		/// <summary>
		/// Constants for Password
		/// </summary>
		public static class Password
		{

			/// <summary>
			/// Possible time of inactivity
			/// </summary>
			public const int PossibleInactivityInMinutes = 5;

			/// <summary>
			/// Maximum password enetring attempts, first interval
			/// </summary>
			public const int FirstMaxPasswordAttempts = 5;

			/// <summary>
			/// First Block in hours after <see cref="FirstMaxPasswordAttempts"/> attempts
			/// </summary>
			public const int FirstBlockInHours = 1;

			/// <summary>
			/// Maximum password enetring attempts, second interval
			/// </summary>
			public const int SecondMaxPasswordAttempts = 2;

			/// <summary>
			/// Second Block in hours after 3 attempts
			/// </summary>
			public const int SecondBlockInHours = 24;

			/// <summary>
			/// Maximum password enetring attempts, third interval
			/// </summary>
			public const int ThirdMaxPasswordAttempts = 2;

			/// <summary>
			/// Third Block in hours after 3 attempts
			/// </summary>
			public const int ThirdBlockInHours = 7 * 24;

			/// <summary>
			/// Key for password attempt counter
			/// </summary>
			public const string CurrentPasswordAttemptCounter = "CurrentPasswordAttemptCounter";

			/// <summary>
			/// Log Object ID
			/// </summary>
			public const string LogAuditorObjectID = "LogAuditorObjectID";

			/// <summary>
			/// Endpoint for LogAuditor
			/// </summary>
			public const string RemoteEndpoint = "local";

			/// <summary>
			/// Protocol for LogAuditor
			/// </summary>
			public const string Protocol = "local";

			/// <summary>
			/// Reason for LogAuditor
			/// </summary>
			public const string Reason = "pinEnteringFailure";
		}

		/// <summary>
		/// References to external resources
		/// </summary>
		public static class References
		{
			/// <summary>
			/// Resource where Android App can be downloaded.
			/// </summary>
			public const string AndroidApp = "https://play.google.com/store/apps/details?id=com.tag.NeuroAccess";

			/// <summary>
			/// Resource where iPhone App can be downloaded.
			/// </summary>
			public const string IPhoneApp = "https://apps.apple.com/se/app/trust-anchor-access/id1580610247";
		}

		/// <summary>
		/// Absolute paths to important pages.
		/// </summary>
		public static class Pages
		{
			/// <summary>
			/// Path to main page.
			/// </summary>
			public const string MainPage = "//MainPage";

		/// <summary>
		/// Path to registration page.
		/// </summary>
		public const string RegistrationPage = "//Registration";

		/// <summary>
		/// Path to onboarding page.
		/// </summary>
		public const string OnboardingPage = "//Onboarding";
	}

		/// <summary>
		/// Age-related constants.
		/// </summary>
		public static class Age
		{
			/// <summary>
			/// Minimum age for applying for an ID
			/// </summary>
			public const int MinAge = 13;

			/// <summary>
			/// Maximum age for applying for an ID
			/// </summary>
			public const int MaxAge = 120;

			/// <summary>
			/// Age thresholds, in ascending order, that an identity application can claim through the AGEABOVE property.
			/// </summary>
			/// <remarks>
			/// Only the highest threshold the person has reached is claimed, so the claim reveals as little as possible about the birth date.
			/// </remarks>
			public static readonly int[] AgeAboveThresholds = [13, 15, 16, 18, 20, 21];
		}

		/// <summary>
		/// Size constants.
		/// </summary>
		public static class BatchSizes
		{
			/// <summary>
			/// Number of messages to load in a single batch.
			/// </summary>
			public const int MessageBatchSize = 30;

			/// <summary>
			/// Number of tokens to load in a single batch.
			/// </summary>
			public const int TokenBatchSize = 10;

			/// <summary>
			/// Number of account events to load in a single batch.
			/// </summary>
			public const int AccountEventBatchSize = 10;

			/// <summary>
			/// Number of devices to load in a single batch.
			/// </summary>
			public const int DeviceBatchSize = 100;
		}

		/// <summary>
		/// Machine-readable names in contracts.
		/// </summary>
		public static class ContractMachineNames
		{
			/// <summary>
			/// Namespace for payment instructions
			/// </summary>
			public const string PaymentInstructionsNamespace = "https://paiwise.tagroot.io/Schema/PaymentInstructions.xsd";

			/// <summary>
			/// Local name for contracts for buying eDaler.
			/// </summary>
			public const string BuyEDaler = "BuyEDaler";

			/// <summary>
			/// Local name for contracts for selling eDaler.
			/// </summary>
			public const string SellEDaler = "SellEDaler";
		}

		/// <summary>
		/// Contract templates
		/// </summary>
		public static class ContractTemplates
		{
			/// <summary>
			/// Token templates known to work on a Neuron, used when searching the Neuron finds none. The outer key is the
			/// Neuron's domain. The inner key is the local name of the template's machine-readable element: Create, Transfer,
			/// Donate, Destroy or ForSale.
			/// </summary>
			public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string[]>> TokenTemplatesByDomain =
				new Dictionary<string, IReadOnlyDictionary<string, string[]>>(StringComparer.OrdinalIgnoreCase)
				{
					["lab.tagroot.io"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
					{
						// Creating a demo token, and five demo tokens.
						["Create"] =
						[
							"2bb9fff1-8716-cb1b-5807-9fdb05b2207b@legal.lab.tagroot.io",
							"2bba00ac-8716-cb3e-5807-9fdb055370c4@legal.lab.tagroot.io"
						],

						// Transferring a token from a seller to a buyer.
						["Transfer"] = ["2a6d6b09-cae9-bb7e-4015-a272cd9cd5b9@legal.lab.tagroot.io"],

						// Consigning a token to an auctioneer, who sells it.
						["ForSale"] = ["2a6d86d3-cae9-be05-4015-a272cd0cbbb9@legal.lab.tagroot.io"]
					}
				};
		}

		/// <summary>
		/// Image resources.
		/// </summary>
		public static class Images
		{
			/// <summary>
			/// QR-code with a person icon.
			/// </summary>
			public const string Qr_Person = "file://qr_person.svg";
		}

		/// <summary>
		/// QR Code constants.
		/// </summary>
		public static class QrCode
		{
			/// <summary>
			/// The default width to use when generating QR Code images.
			/// </summary>
			public const int DefaultImageWidth = 240;
			/// <summary>
			/// The default height to use when generating QR Code images.
			/// </summary>
			public const int DefaultImageHeight = 240;
			/// <summary>
			/// The default scale factor to apply to the QR Code image resolution.
			/// </summary>
			public const int DefaultResolutionScale = 2;
		}

		/// <summary>
		/// Runtime setting key names.
		/// </summary>
		public static class Settings
		{
			/// <summary>
			/// Prefix of the flag set once the plain cache files of older versions have been moved into the database.
			/// The cache folder name is appended.
			/// </summary>
			public const string LegacyCacheMigrationCompletedPrefix = "Cache.LegacyMigrationCompleted.";

			/// <summary>
			/// Identifiers of identity applications the user cancelled before the server confirmed them obsoleted, separated by '|'.
			/// They are never adopted from the server, and are obsoleted there once the app can reach it.
			/// </summary>
			public const string AbandonedApplicationIdentityIds = "Identity.AbandonedApplicationIdentityIds";

			/// <summary>
			/// Push-notification configuration version.
			/// </summary>
			public const string PushNotificationConfigurationVersion = "PUSH.CONFIG_VERSION";

			/// <summary>
			/// Hash of the push-notification rules used when provisioning.
			/// </summary>
			public const string PushNotificationRulesHash = "PUSH.RULES_HASH";

			/// <summary>
			/// When push-notification token was reported.
			/// </summary>
			public const string PushNotificationReportDate = "PUSH.REPORT_DATE";

			/// <summary>
			/// Push-notification token.
			/// </summary>
			public const string PushNotificationToken = "PUSH.TOKEN";

			/// <summary>
			/// Push-notification asked.
			/// </summary>
			public const string PushNotificationAsked = "PERMISSIONS.NOTIFICATIONS.ASKED";

			/// <summary>
			/// Transfer ID code
			/// </summary>
			public const string TransferIdCodeSent = "TransferId.CodesSent";

			/// <summary>
			/// If token notification events stored by earlier versions of the app have been deleted.
			/// </summary>
			public const string LegacyTokenEventsDeleted = "WALLET.LEGACY_TOKEN_EVENTS_DELETED";

			/// <summary>
			/// If the people in the old contact list have been moved to contact cards.
			/// </summary>
			public const string ContactsMovedToCards = "CONTACTS.MOVED_TO_CARDS";
		}

		/// <summary>
		/// Contains intent action constants used for inter-component communication within the app.
		/// </summary>
		public static class IntentActions
		{
			/// <summary>
			/// Action used to open a URL, typically triggered by deep linking.
			/// </summary>
			public const string OpenUrl = "OpenUrl";

			/// <summary>
			/// Action triggered when an NFC tag is discovered.
			/// </summary>
			public const string NfcTagDiscovered = "NfcTagDiscovered";

			/// <summary>
			/// Action triggered when the app needs to navigate to a specific page.
			/// </summary>
			public const string Navigate = "Navigate";

			// Add additional intent actions as needed.
		}

		/// <summary>
		/// Image identifiers for branding.
		/// </summary>
		public static class Branding
		{
			/// <summary>
			/// The default branding image.
			/// </summary>
			public const string BannerLargeLight = "banner_large_light";
			public const string BannerLargeDark = "banner_large_dark";
			public const string BannerSmallLight = "banner_small_light";
			public const string BannerSmallDark = "banner_small_dark";
			public const string LogoLight = "logo_light";
			public const string LogoDark = "logo_dark";



		}
	}
}
