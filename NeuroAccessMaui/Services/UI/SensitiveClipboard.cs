namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Puts text that must stay private on the clipboard, such as the link that moves an ID to another phone, a key that
	/// claims a thing, or an error's technical text.
	/// </summary>
	/// <remarks>
	/// On Android the clip is marked as sensitive, so Android 13 and later don't show it in the note that something was
	/// copied, and keyboards don't offer it. Older Android versions ignore the mark, and other platforms copy as usual.
	/// </remarks>
	public static class SensitiveClipboard
	{
		/// <summary>
		/// The name of ClipDescription.ExtraIsSensitive, which only Android 13 and later bind, and which older versions ignore.
		/// </summary>
		private const string isSensitiveExtra = "android.content.extra.IS_SENSITIVE";

		/// <summary>
		/// Puts text on the clipboard, marked as sensitive where the platform allows it.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>A task that completes when the text is on the clipboard.</returns>
		public static Task SetTextAsync(string Text)
		{
#if ANDROID
			if (Android.App.Application.Context.GetSystemService(Android.Content.Context.ClipboardService) is
				Android.Content.ClipboardManager Manager &&
				Android.Content.ClipData.NewPlainText(string.Empty, Text) is Android.Content.ClipData Clip)
			{
				if (Clip.Description is not null)
				{
					Android.OS.PersistableBundle Extras = new();
					Extras.PutBoolean(isSensitiveExtra, true);
					Clip.Description.Extras = Extras;
				}

				Manager.PrimaryClip = Clip;
				return Task.CompletedTask;
			}
#endif
			return Clipboard.Default.SetTextAsync(Text);
		}
	}
}
