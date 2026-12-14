using System.Collections.ObjectModel;
using NeuroAccessMaui.Services.Kyc.ViewModels;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Represents a parsed KYC process with pages, fields, and current values.
	/// </summary>
	public partial class KycProcess
	{
		/// <summary>
		/// Optional process-level localized name for display.
		/// </summary>
		public KycLocalizedText? Name { get; set; }

		/// <summary>
		/// Gets or sets the identity application policy for the process.
		/// </summary>
		public KycApplicationPolicy ApplicationPolicy { get; set; } = new KycApplicationPolicy();

		/// <summary>
		/// Gets or sets the evidence policy for the process.
		/// </summary>
		public KycEvidencePolicy EvidencePolicy { get; set; } = new KycEvidencePolicy();

		private readonly Dictionary<string, string?> values = new();

		/// <summary>
		/// Gets a modifiable dictionary of field values keyed by field identifier.
		/// </summary>
		public IDictionary<string, string?> Values => this.values;

		/// <summary>
		/// Gets the collection of pages in the KYC process.
		/// </summary>
		public ObservableCollection<KycPage> Pages { get; } = new();

		/// <summary>
		/// Enumerates every field in page order, including fields in sections and hidden fields.
		/// </summary>
		internal IEnumerable<ObservableKycField> Fields => this.Pages.SelectMany(Page => Page.FieldsIncludingSections);

		/// <summary>
		/// Initializes page value-change notifications.
		/// </summary>
		public void Initialize()
		{
			foreach (KycPage Page in this.Pages)
			{
				Page.InitFieldValueNotifications(this.values);
			}
		}

		/// <summary>
		/// Clears validation state (error messages and flags) across all fields.
		/// </summary>
		public void ClearValidation()
		{
			foreach (ObservableKycField Field in this.Fields)
			{
				if (Field is null)
					continue;

				Field.ValidationText = null;
				Field.IsValid = true;
			}
		}

		/// <summary>
		/// Determines if the process contains a mapping for a specific identity property.
		/// </summary>
		/// <param name="Mapping">Mapping key, e.g., "EMAIL" or "BDATE".</param>
		/// <returns>True if a field maps to the key, even when hidden.</returns>
		public bool HasMapping(string Mapping)
		{
			if (Mapping.Equals("BDATE", StringComparison.OrdinalIgnoreCase))
			{
				string[] DateMappings = ["BDAY", "BMONTH", "BYEAR"];

				return DateMappings.Any(this.FindMapping);
			}
			else if (Mapping.Equals("ORGREPBDATE", StringComparison.OrdinalIgnoreCase))
			{
				string[] DateMappings = ["ORGREPBDAY", "ORGREPBMONTH", "ORGREPBYEAR"];

				return DateMappings.Any(this.FindMapping);
			}
			else
			{
				return this.FindMapping(Mapping);
			}
		}

		/// <summary>
		/// Determines whether the first field matching an identity mapping can be edited.
		/// </summary>
		/// <param name="Mapping">The identity mapping key.</param>
		/// <returns><c>true</c> when a matching field exists and is editable; otherwise, <c>false</c>.</returns>
		public bool IsMappingEditable(string Mapping)
		{
			if (string.IsNullOrWhiteSpace(Mapping))
				return false;

			foreach (KycPage Page in this.Pages)
			{
				if (!Page.IsVisible(this.values))
					continue;

				foreach (ObservableKycField Field in Page.FieldsIncludingSections)
				{
					if (Field.IsVisible && FieldMatchesMapping(Field, Mapping))
						return Field.IsEditable;
				}
			}

			return false;
		}

		/// <summary>
		/// Gets if a field holds the detail a mapping names, with the one matcher the pages also use (<see cref="KycMappingMatcher"/>).
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <param name="Mapping">The mapping that names the detail.</param>
		/// <returns>If the field holds the detail.</returns>
		internal static bool FieldMatchesMapping(ObservableKycField Field, string Mapping)
		{
			return Field.Mappings.Any(Map => KycMappingMatcher.Matches(Mapping, Map.Key));
		}

		private bool FindMapping(string Mapping)
		{
			return this.Fields.Any(Field => Field.Mappings.Any(Map => Map.Key == Mapping));
		}
	}
}
