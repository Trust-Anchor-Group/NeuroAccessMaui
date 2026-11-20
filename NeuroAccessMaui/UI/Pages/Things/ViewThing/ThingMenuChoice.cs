namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// What the user chose in the menu of a thing.
	/// </summary>
	public enum ThingMenuChoice
	{
		/// <summary>
		/// Add the thing to My things, which asks its owner to let the user connect.
		/// </summary>
		Add,

		/// <summary>
		/// Remove the thing from My things.
		/// </summary>
		Remove,

		/// <summary>
		/// Copy the thing's link.
		/// </summary>
		CopyLink,

		/// <summary>
		/// Release the user's own thing, so someone else can claim it.
		/// </summary>
		Release
	}
}
