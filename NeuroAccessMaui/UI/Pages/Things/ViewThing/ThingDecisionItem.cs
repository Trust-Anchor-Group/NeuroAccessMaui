using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// An answer given on this phone to someone who asked to use the thing, as the thing's Access card lists it: who, what,
	/// when, and whether it was allowed, in words on a chip.
	/// </summary>
	public sealed class ThingDecisionItem
	{
		/// <summary>
		/// Creates the row of an answer.
		/// </summary>
		/// <param name="Decision">The answer.</param>
		/// <param name="ShowsDivider">If a line is drawn above the row.</param>
		public ThingDecisionItem(ThingAccessDecision Decision, bool ShowsDivider)
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = DateTime.SpecifyKind(Decision.Decided, DateTimeKind.Utc).ToLocalTime();
			string What = ServiceRef.Localizer[ThingAccessTexts.KindKey(Decision.Kind)];

			this.Id = Decision.ObjectId ?? string.Empty;
			this.ShowsDivider = ShowsDivider;
			this.Title = WhoOf(Decision);
			this.Subtitle = What + ", " + Local.ToString("d", Culture);
			this.Name = Decision.Scope == ThingAccessScope.Caller ? this.Title : null;
			this.Icon = Decision.Scope == ThingAccessScope.Caller ? null : KitIcons.Group;
			this.ColorKey = Decision.Scope == ThingAccessScope.Caller ? ThingAccessRequest.BareJidOf(Decision.RemoteJid) : this.Title;
			this.AnswerText = ServiceRef.Localizer[Decision.Allowed ? nameof(AppResources.ThingAccessAllowed) : nameof(AppResources.ThingAccessDenied)];
			this.AnswerTint = Decision.Allowed ? Tint.Teal : Tint.Red;
		}

		/// <summary>
		/// Says who an answer applies to: the one who asked, by name, anyone at their domain, anyone, or anyone who shows a
		/// token, named by its certificate when the user saw that name.
		/// </summary>
		/// <param name="Decision">The answer.</param>
		/// <returns>Who it applies to, in words.</returns>
		public static string WhoOf(ThingAccessDecision Decision)
		{
			return Decision.Scope switch
			{
				ThingAccessScope.Domain => ServiceRef.Localizer[ThingAccessTexts.ScopeKey(ThingAccessScope.Domain),
					ThingAccessRequest.DomainOf(Decision.RemoteJid)].Value,
				ThingAccessScope.Anyone => ServiceRef.Localizer[ThingAccessTexts.ScopeKey(ThingAccessScope.Anyone)].Value,
				ThingAccessScope.User or ThingAccessScope.Service or ThingAccessScope.Device =>
					ServiceRef.Localizer[ThingAccessTexts.ScopeKey(Decision.Scope), string.IsNullOrWhiteSpace(Decision.TokenName)
						? ThingAccessTexts.ShortTokenName(Decision.Token)
						: Decision.TokenName].Value,
				_ => string.IsNullOrWhiteSpace(Decision.RemoteName) ? ThingAccessRequest.BareJidOf(Decision.RemoteJid) : Decision.RemoteName
			};
		}

		/// <summary>
		/// The answer's object ID, which keys the row's automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// Who the answer applies to: the one who asked, anyone at their domain, or anyone.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// What was asked, and when the user answered.
		/// </summary>
		public string Subtitle { get; }

		/// <summary>
		/// The name for the avatar's initials, when the answer applies to one person.
		/// </summary>
		public string? Name { get; }

		/// <summary>
		/// The group icon, when the answer applies to many.
		/// </summary>
		public Geometry? Icon { get; }

		/// <summary>
		/// A stable key for the colour of the avatar.
		/// </summary>
		public string ColorKey { get; }

		/// <summary>
		/// If the user allowed or said no, in words.
		/// </summary>
		public string AnswerText { get; }

		/// <summary>
		/// The colour family of the answer's chip.
		/// </summary>
		public Tint AnswerTint { get; }

		/// <summary>
		/// If a line is drawn above the row.
		/// </summary>
		public bool ShowsDivider { get; }
	}
}
