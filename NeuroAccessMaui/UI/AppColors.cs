namespace NeuroAccessMaui.UI
{
	/// <summary>
	/// Static class that gives access to app-specific themed colors.
	/// All colors are fetched directly from the current resources; there are no separate dark/light variants.
	/// </summary>
	/// <remarks>
	/// Each property reads the colour of the theme applied now, but a view that is given the value keeps it when the theme
	/// changes. Views should use the colour through a dynamic resource instead, with <c>{DynamicResource Key}</c> in XAML or
	/// <c>SetDynamicResource</c> in C#.
	/// </remarks>
	public static class AppColors
	{
		/// <summary>
		/// Background of a success message.
		/// </summary>
		public static Color TnPSuccessBg => AppStyles.TryGetResource<Color>("TnPSuccessbgWL")!;

		/// <summary>
		/// Background of a warning.
		/// </summary>
		public static Color TnPWarningBg => AppStyles.TryGetResource<Color>("TnPWarningbgWL")!;

		/// <summary>
		/// Background of an error or danger message.
		/// </summary>
		public static Color TnPDangerBg => AppStyles.TryGetResource<Color>("TnPDangerbgWL")!;

		/// <summary>
		/// Text and icons of a success message.
		/// </summary>
		public static Color TnPSuccessContent => AppStyles.TryGetResource<Color>("TnPSuccessContentWL")!;

		/// <summary>
		/// Figures and dots that show success, such as the online dot.
		/// </summary>
		public static Color TnPSuccessFigure => AppStyles.TryGetResource<Color>("TnPSuccessFigureWL")!;

		/// <summary>
		/// Text and icons of a warning.
		/// </summary>
		public static Color TnPWarningContent => AppStyles.TryGetResource<Color>("TnPWarningContentWL")!;

		/// <summary>
		/// Text and icons of an error or danger message.
		/// </summary>
		public static Color TnPDangerContent => AppStyles.TryGetResource<Color>("TnPDangerContentWL")!;

		/// <summary>
		/// Background of an information message.
		/// </summary>
		public static Color TnPInfoBg => AppStyles.TryGetResource<Color>("TnPInfobgWL")!;

		/// <summary>
		/// Text and icons of an information message.
		/// </summary>
		public static Color TnPInfoContent => AppStyles.TryGetResource<Color>("TnPInfoContentWL")!;

		/// <summary>
		/// Background of an active neutral button on a container.
		/// </summary>
		public static Color ButtonNeutralNavButtonsOnContainerbgActive => AppStyles.TryGetResource<Color>("ButtonNeutralNavButtonsOnContainerbgActiveWL")!;

		/// <summary>
		/// Primary text colour.
		/// </summary>
		public static Color ContentPrimary => AppStyles.TryGetResource<Color>("ContentPrimaryWL")!;

		/// <summary>
		/// Quiet text colour.
		/// </summary>
		public static Color ContentSecondary => AppStyles.TryGetResource<Color>("ContentSecondaryWL")!;

		/// <summary>
		/// Teal accent text colour.
		/// </summary>
		public static Color ContentAccess => AppStyles.TryGetResource<Color>("ContentAccessWL")!;

		/// <summary>
		/// Primary foreground color.
		/// </summary>
		public static Color PrimaryForeground =>
			GetRequiredColor("ContentPrimaryWL");

		/// <summary>
		/// Primary background color.
		/// </summary>
		public static Color PrimaryBackground =>
			GetRequiredColor("SurfaceBackgroundWL");

		/// <summary>
		/// Secondary Background Color.
		/// </summary>
		public static Color SecondaryBackground =>
			GetRequiredColor("SurfaceElevation1WL");

		/// <summary>
		/// EnabledFilledButton background color.
		/// </summary>
		public static Color ButtonAccessPrimarybg =>
			GetRequiredColor("ButtonAccessPrimarybgWL");

		/// <summary>
		/// DisabledFilledButton background color.
		/// </summary>
		public static Color ButtonUniversalbgInactiveWL =>
			GetRequiredColor("ButtonUniversalbgInactiveWL");

		/// <summary>
		/// Alert color.
		/// </summary>
		public static Color Alert =>
			GetRequiredColor("InputFieldsContentDangerv800");

		/// <summary>
		/// Error Background Color.
		/// </summary>
		public static Color ErrorBackground =>
			GetRequiredColor("InputFieldsContentDangerv800");

		/// <summary>
		/// Clickable color.
		/// </summary>
		public static Color Clickable =>
			GetRequiredColor("InputFieldsAccentContentAssets");

		/// <summary>
		/// Weak password foreground color.
		/// </summary>
		public static Color WeakPasswordForeground =>
			GetRequiredColor("TnPDangerFigureWL");

		/// <summary>
		/// Medium password foreground color.
		/// </summary>
		public static Color MediumPasswordForeground =>
			GetRequiredColor("TnPWarningContentWL");

		/// <summary>
		/// Strong password foreground color.
		/// </summary>
		public static Color StrongPasswordForeground =>
			GetRequiredColor("TnPSuccessFigureWL");

		/// <summary>
		/// Blue link color.
		/// </summary>
		public static Color BlueLink =>
			GetRequiredColor("ContentLinkWL");

		/// <summary>
		/// Purple color with 15% transparency.
		/// </summary>
		public static Color Purple15 =>
			GetRequiredColor("TnPAccent2bgWL");

		/// <summary>
		/// Inserted Border color.
		/// </summary>
		public static Color InsertedBorder =>
			GetRequiredColor("TnPSuccessbgWL");

		/// <summary>
		/// Purple color.
		/// </summary>
		public static Color Purple =>
			GetRequiredColor("TnPAccent2ContentWL");

		/// <summary>
		/// Deleted Border color.
		/// </summary>
		public static Color DeletedBorder =>
			GetRequiredColor("TnPDangerbgWL");

		/// <summary>
		/// Blue affirm color with 20% transparency.
		/// </summary>
		public static Color Blue20Affirm =>
			GetRequiredColor("TnPInfobgWL");

		/// <summary>
		/// Blue color.
		/// </summary>
		public static Color Blue =>
			GetRequiredColor("TnPInfoContentWL");

		private static Color GetRequiredColor(string Key)
		{
			Color? Color = AppStyles.TryGetResource<Color>(Key);
			if (Color is null)
				throw new InvalidOperationException($"Missing color resource: {Key}");

			return Color;
		}


	}
}
