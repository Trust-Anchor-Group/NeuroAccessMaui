using Android.Views;
using AndroidX.RecyclerView.Widget;
using AView = Android.Views.View;

namespace NeuroAccessMaui.UI.Pages.Contacts.Chat
{
	/// <summary>
	/// Android part of <see cref="ChatPage"/>: a message is pressed and held anywhere to show its actions, also on a link,
	/// card or image in it, and the messages on screen stay where they are when older ones are added above them.
	/// </summary>
	/// <remarks>
	/// Links, cards and images take the touches that start on them, so a touch behavior on the bubble never sees those. The
	/// list sees every touch before the rows do, so it watches for the hold there. When a message is held, the list takes
	/// the rest of the touch, and the link, card or image under the finger is not opened.
	/// </remarks>
	public partial class ChatPage
	{
		private RecyclerView? longPressList;
		private MessageLongPressListener? longPressListener;

		/// <summary>
		/// The position of the first row on screen, before older rows were added, or <see cref="RecyclerView.NoPosition"/>.
		/// </summary>
		private int anchorPosition = RecyclerView.NoPosition;

		/// <summary>
		/// How far the top of that row was from the top of the list's content, in pixels. It is negative when the row starts
		/// above the list's top.
		/// </summary>
		private int anchorOffset;

		partial void RememberScrollAnchor()
		{
			this.anchorPosition = RecyclerView.NoPosition;

			if (this.MessageList.Handler?.PlatformView is not RecyclerView List || List.GetLayoutManager() is not LinearLayoutManager Layout)
				return;

			int Position = Layout.FindFirstVisibleItemPosition();

			// The day row at the top is taken away when the older rows come, so the row under it is noted instead.
			if (Position == 0 && this.viewModel.Items.Count > 1 && this.viewModel.Items[0] is ChatDayItem)
				Position = 1;

			AView? Row = Position == RecyclerView.NoPosition ? null : Layout.FindViewByPosition(Position);
			if (Row is null)
				return;

			this.anchorPosition = Position;
			this.anchorOffset = Layout.GetDecoratedTop(Row) - List.PaddingTop;
		}

		partial void KeepScrollAnchor(int Added)
		{
			int Position = this.anchorPosition;
			this.anchorPosition = RecyclerView.NoPosition;

			if (Position == RecyclerView.NoPosition || Added <= 0 ||
				this.MessageList.Handler?.PlatformView is not RecyclerView List ||
				List.GetLayoutManager() is not LinearLayoutManager Layout ||
				List.ViewTreeObserver is not ViewTreeObserver Observer)
			{
				return;
			}

			int Target = Position + Added;
			if (Target < 0 || Target >= this.viewModel.Items.Count)
				return;

			// The list keeps the rows on screen in place by itself when rows are added above them, and a fling goes on. Before
			// the next frame is drawn, the page checks that it did, and puts the row back only if it moved away.
			Observer.AddOnPreDrawListener(new AnchorCheck(List, Layout, Target, this.anchorOffset));
			this.scrollAnchorKept = true;
		}

		/// <summary>
		/// Checks, once, before a frame is drawn, that the row that was first on screen is still where it was, and puts it
		/// back when it is not.
		/// </summary>
		/// <param name="List">The message list.</param>
		/// <param name="Layout">The list's layout.</param>
		/// <param name="Target">The row's position after the older rows were added.</param>
		/// <param name="Offset">How far the row's top was from the top of the list's content, in pixels.</param>
		private sealed class AnchorCheck(RecyclerView List, LinearLayoutManager Layout, int Target, int Offset)
			: Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener
		{
			/// <inheritdoc/>
			public bool OnPreDraw()
			{
				List.ViewTreeObserver?.RemoveOnPreDrawListener(this);

				// A fling moves the row a little in a frame. When the list did not keep the row, it moved by the height of the new
				// rows instead, off the screen or far down it.
				AView? Row = Layout.FindViewByPosition(Target);
				int Moved = Row is null ? int.MaxValue : Math.Abs(Layout.GetDecoratedTop(Row) - List.PaddingTop - Offset);
				if (Moved <= List.Height / 2)
					return true;

				Layout.ScrollToPositionWithOffset(Target, Offset);
				return false;
			}
		}

		partial void AttachLongPress()
		{
			this.DetachLongPress();

			if (this.MessageList.Handler?.PlatformView is not RecyclerView List)
				return;

			MessageLongPressListener Listener = new(List, this.OnMessageLongPressed);
			List.AddOnItemTouchListener(Listener);

			this.longPressList = List;
			this.longPressListener = Listener;
		}

		partial void DetachLongPress()
		{
			if (this.longPressList is not null && this.longPressListener is not null)
				this.longPressList.RemoveOnItemTouchListener(this.longPressListener);

			this.longPressListener?.Dispose();
			this.longPressListener = null;
			this.longPressList = null;
		}

		/// <summary>
		/// Shows the menu of the message in a row of the list, next to the row.
		/// </summary>
		/// <param name="Position">Position of the row.</param>
		/// <param name="Row">The row's view.</param>
		/// <returns>If the row is a message.</returns>
		private bool OnMessageLongPressed(int Position, AView Row)
		{
			ChatViewModel ViewModel = this.viewModel;

			if (Position < 0 || Position >= ViewModel.Items.Count || ViewModel.Items[Position] is not ChatMessageItem Item)
				return false;

			this.menuAnchor = this.RowBounds(Row);

			if (ViewModel.ActionsCommand.CanExecute(Item))
				ViewModel.ActionsCommand.Execute(Item);

			return true;
		}

		/// <summary>
		/// Where a row of the list is on the page, in the page's units.
		/// </summary>
		private Rect? RowBounds(AView Row)
		{
			if (this.Root.Handler?.PlatformView is not AView Page)
				return null;

			int[] RowAt = new int[2];
			int[] PageAt = new int[2];
			Row.GetLocationInWindow(RowAt);
			Page.GetLocationInWindow(PageAt);

			float Density = Row.Resources?.DisplayMetrics?.Density ?? 1;
			if (Density <= 0)
				Density = 1;

			return new Rect((RowAt[0] - PageAt[0]) / Density, (RowAt[1] - PageAt[1]) / Density, Row.Width / Density, Row.Height / Density);
		}

		/// <summary>
		/// Watches the touches of the message list for a press that is held, without taking them from the rows until then.
		/// </summary>
		private sealed class MessageLongPressListener : Java.Lang.Object, RecyclerView.IOnItemTouchListener
		{
			private readonly RecyclerView list;
			private readonly Func<int, AView, bool> onLongPress;
			private readonly GestureDetector detector;
			private bool holding;
			private bool released;

			/// <summary>
			/// Watches the touches of a message list.
			/// </summary>
			/// <param name="List">The list.</param>
			/// <param name="OnLongPress">Called with the position and view of a row that is held. Returns if the row is a message.</param>
			public MessageLongPressListener(RecyclerView List, Func<int, AView, bool> OnLongPress)
			{
				this.list = List;
				this.onLongPress = OnLongPress;
				this.detector = new GestureDetector(List.Context, new HoldListener(this));
			}

			/// <inheritdoc/>
			public bool OnInterceptTouchEvent(RecyclerView Rv, MotionEvent E)
			{
				if (E.ActionMasked == MotionEventActions.Down)
				{
					this.holding = false;
					this.released = false;
				}

				this.detector.OnTouchEvent(E);

				// After a hold, the list takes the rest of the touch, so the row under the finger gets a cancel, not a tap.
				return this.holding;
			}

			/// <inheritdoc/>
			public void OnTouchEvent(RecyclerView Rv, MotionEvent E)
			{
			}

			/// <inheritdoc/>
			public void OnRequestDisallowInterceptTouchEvent(bool DisallowIntercept)
			{
				// A row that scrolls by itself, such as a wide table, has taken the touch. Holding it is not a long press.
				if (DisallowIntercept)
					this.released = true;
			}

			private void Held(MotionEvent E)
			{
				if (this.released)
					return;

				AView? Row = this.list.FindChildViewUnder(E.GetX(), E.GetY());
				if (Row is null)
					return;

				int Position = this.list.GetChildAdapterPosition(Row);
				if (Position == RecyclerView.NoPosition || !this.onLongPress(Position, Row))
					return;

				this.holding = true;
				this.list.PerformHapticFeedback(FeedbackConstants.LongPress);
			}

			/// <summary>
			/// Reports a press that is held.
			/// </summary>
			/// <param name="Owner">The listener that gets the report.</param>
			private sealed class HoldListener(MessageLongPressListener Owner) : GestureDetector.SimpleOnGestureListener
			{
				/// <inheritdoc/>
				public override void OnLongPress(MotionEvent E)
				{
					Owner.Held(E);
				}
			}
		}
	}
}
