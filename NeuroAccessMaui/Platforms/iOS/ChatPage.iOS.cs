using System.Runtime.InteropServices;
using CoreGraphics;
using UIKit;

namespace NeuroAccessMaui.UI.Pages.Contacts.Chat
{
	/// <summary>
	/// iOS part of <see cref="ChatPage"/>: the messages on screen stay where they are when older ones are added above them.
	/// </summary>
	/// <remarks>
	/// The native list keeps its scroll position when rows are added above, so what was on screen would move down by the
	/// height of the new rows. The page moves the list by that height instead.
	/// </remarks>
	public partial class ChatPage
	{
		/// <summary>
		/// The native list, while older rows are added to it.
		/// </summary>
		private UICollectionView? anchorList;

		/// <summary>
		/// The height of the list's content before older rows were added to it.
		/// </summary>
		private NFloat anchorContentHeight;

		/// <summary>
		/// If animations are off while the older rows are added.
		/// </summary>
		private bool animationsPaused;

		partial void RememberScrollAnchor()
		{
			UICollectionView? List = FindCollectionView(this.MessageList.Handler?.PlatformView as UIView);
			this.anchorList = List;
			if (List is null)
				return;

			// A change that waits for layout, such as a new message at the bottom, is laid out first, so it isn't counted as
			// the height of the older rows.
			List.LayoutIfNeeded();
			this.anchorContentHeight = List.ContentSize.Height;

			// The rows come in without animation, so what is on screen doesn't slide down and back while the list moves by
			// their height.
			UIView.AnimationsEnabled = false;
			this.animationsPaused = true;
		}

		partial void KeepScrollAnchor(int Added)
		{
			UICollectionView? List = this.anchorList;
			this.anchorList = null;

			try
			{
				if (List is null || Added <= 0)
					return;

				// The new rows get their sizes first, so the content has grown by their height.
				List.LayoutIfNeeded();

				NFloat Grown = List.ContentSize.Height - this.anchorContentHeight;
				if (Grown <= 0)
					return;

				// Setting the offset itself, not through the method that stops the list, lets a fling go on.
				CGPoint Offset = List.ContentOffset;
				List.ContentOffset = new CGPoint(Offset.X, Offset.Y + Grown);
				this.scrollAnchorKept = true;
			}
			finally
			{
				if (this.animationsPaused)
				{
					UIView.AnimationsEnabled = true;
					this.animationsPaused = false;
				}
			}
		}

		/// <summary>
		/// Finds the native list in a view, or in the views it holds.
		/// </summary>
		/// <param name="View">The view.</param>
		/// <returns>The list, or null if there is none.</returns>
		private static UICollectionView? FindCollectionView(UIView? View)
		{
			if (View is null)
				return null;

			if (View is UICollectionView List)
				return List;

			foreach (UIView Child in View.Subviews)
			{
				if (FindCollectionView(Child) is UICollectionView Found)
					return Found;
			}

			return null;
		}
	}
}
