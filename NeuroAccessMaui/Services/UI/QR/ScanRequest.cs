namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// What a scan accepts, and for the general scanner, what it knows about the user's ID.
	/// </summary>
	public sealed class ScanRequest
	{
		/// <summary>
		/// Creates a request for a scan of one or a few kinds of code, such as a person's ID. Other codes get a short line in the
		/// scanner, as before.
		/// </summary>
		/// <param name="AllowedSchemes">The schemes the scan accepts, or none to accept any text.</param>
		public ScanRequest(IReadOnlyCollection<string> AllowedSchemes)
			: this(AllowedSchemes, false, ScanIdStatus.Valid, null)
		{
		}

		/// <summary>
		/// Creates a request.
		/// </summary>
		/// <param name="AllowedSchemes">The schemes the scan accepts, or none to accept any text.</param>
		/// <param name="ExplainsCodes">Whether codes the scan can't open are explained in a sheet, as the general scanner does.</param>
		/// <param name="IdStatus">Whether the user's ID lets codes that need one open. Only the general scanner uses it.</param>
		/// <param name="IdExpiredOn">When the user's ID ended, for <see cref="ScanIdStatus.Expired"/>.</param>
		public ScanRequest(IReadOnlyCollection<string> AllowedSchemes, bool ExplainsCodes, ScanIdStatus IdStatus, DateTime? IdExpiredOn)
		{
			ArgumentNullException.ThrowIfNull(AllowedSchemes);

			this.AllowedSchemes = AllowedSchemes;
			this.ExplainsCodes = ExplainsCodes;
			this.IdStatus = IdStatus;
			this.IdExpiredOn = IdExpiredOn;
		}

		/// <summary>
		/// The schemes the scan accepts. When there are none, any text is accepted.
		/// </summary>
		public IReadOnlyCollection<string> AllowedSchemes { get; }

		/// <summary>
		/// Whether codes the scan can't open are explained in a sheet ("Can't open this code", or that the code needs a valid
		/// ID), as the general scanner does, instead of a short line in the scanner.
		/// </summary>
		public bool ExplainsCodes { get; }

		/// <summary>
		/// Whether the user's ID lets codes that need one open, and if not, why. Only the general scanner uses it.
		/// </summary>
		public ScanIdStatus IdStatus { get; }

		/// <summary>
		/// When the user's ID ended, for <see cref="ScanIdStatus.Expired"/>.
		/// </summary>
		public DateTime? IdExpiredOn { get; }

		/// <summary>
		/// Creates the request of the general scanner: the Scan tab, and the scan buttons that open any code.
		/// </summary>
		/// <param name="AllowedSchemes">The schemes enabled for the user's profile, from <c>LinkService.GetAllowedSchemes</c>.</param>
		/// <param name="IdStatus">Whether the user's ID lets codes that need one open, and if not, why.</param>
		/// <param name="IdExpiredOn">When the user's ID ended, for <see cref="ScanIdStatus.Expired"/>.</param>
		/// <returns>The request.</returns>
		public static ScanRequest ForGeneralScan(IReadOnlyCollection<string> AllowedSchemes, ScanIdStatus IdStatus, DateTime? IdExpiredOn)
		{
			return new ScanRequest(AllowedSchemes, true, IdStatus, IdExpiredOn);
		}
	}
}
