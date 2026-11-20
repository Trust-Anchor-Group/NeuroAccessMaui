using System.Collections.ObjectModel;
using System.Globalization;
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
			foreach (KycPage Page in this.Pages)
			{
				foreach (ObservableKycField Field in Page.AllFields)
				{
					if (Field is not null)
					{
						Field.ValidationText = null;
						Field.IsValid = true;
					}
				}
				foreach (KycSection Section in Page.AllSections)
				{
					foreach (ObservableKycField Field in Section.AllFields)
					{
						if (Field is not null)
						{
							Field.ValidationText = null;
							Field.IsValid = true;
						}
					}
				}
			}
		}

		/// <summary>
		/// Determines if the process contains a mapping for a specific identity property.
		/// </summary>
		/// <param name="Mapping">Mapping key, e.g., "EMAIL" or "BDATE".</param>
		/// <returns>True if at least one visible field maps to the key.</returns>
		public bool HasMapping(string Mapping)
		{
			if (Mapping.Equals("BDATE", StringComparison.OrdinalIgnoreCase))
			{
				string[] DateMappings = ["BDAY", "BMONTH", "BYEAR"];

				return DateMappings.Select(f => this.FindMapping(f)).Any(f => f);
			}
			else if (Mapping.Equals("ORGREPBDATE", StringComparison.OrdinalIgnoreCase))
			{
				string[] DateMappings = ["ORGREPBDAY", "ORGREPBMONTH", "ORGREPBYEAR"];

				return DateMappings.Select(f => this.FindMapping(f)).Any(f => f);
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

				IEnumerable<ObservableKycField> Fields = Page.AllFields.Concat(
					Page.AllSections.SelectMany(Section => Section.AllFields));
				foreach (ObservableKycField Field in Fields)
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
		private static bool FieldMatchesMapping(ObservableKycField Field, string Mapping)
		{
			return Field.Mappings.Any(Map => KycMappingMatcher.Matches(Mapping, Map.Key));
		}

		private bool FindMapping(string Mapping)
		{
			foreach (KycPage Page in this.Pages)
			{
				if (Page.AllFields.Any(f => f.Mappings.Any(m => m.Key == Mapping)) ||
					Page.AllSections.Any(s => s.AllFields.Any(f => f.Mappings.Any(m => m.Key == Mapping))))
					return true;
			}

			return false;
		}
	}
}
