using NeuroAccessMaui.UI.Pages;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.UI
{
    /// <summary>
    /// Service for navigating between pages using route-based navigation.
    /// </summary>
    [DefaultImplementation(typeof(NavigationService))]
    public interface INavigationService
    {
        /// <summary>
        /// Navigates to the specified route and pushes the page onto the navigation stack.
        /// </summary>
        /// <param name="Route">The route string.</param>
        Task GoToAsync(string Route);

        /// <summary>
        /// Navigates to the specified route and pushes the page onto the navigation stack specifying back method handling.
        /// </summary>
        /// <param name="Route">The route string.</param>
        /// <param name="BackMethod">How navigation back should be handled.</param>
        /// <param name="UniqueId">Optional unique identifier of the view instance.</param>
        Task GoToAsync(string Route, BackMethod BackMethod, string? UniqueId = null);

        /// <summary>
        /// Navigates to the specified route and pushes the page onto the navigation stack with navigation arguments.
        /// </summary>
        /// <typeparam name="TArgs">The navigation arguments type.</typeparam>
        /// <param name="Route">The route string.</param>
        /// <param name="Args">Optional navigation arguments.</param>
        Task GoToAsync<TArgs>(string Route, TArgs? Args)
            where TArgs : NavigationArgs, new();

        /// <summary>
        /// Navigates to the specified route and pushes the page onto the navigation stack with navigation arguments and back method handling.
        /// </summary>
        /// <typeparam name="TArgs">The navigation arguments type.</typeparam>
        /// <param name="Route">The route string.</param>
        /// <param name="Args">Optional navigation arguments.</param>
        /// <param name="BackMethod">How navigation back should be handled.</param>
        /// <param name="UniqueId">Optional unique identifier of the view instance.</param>
        Task GoToAsync<TArgs>(string Route, TArgs? Args, BackMethod BackMethod, string? UniqueId = null)
            where TArgs : NavigationArgs, new();

        /// <summary>
        /// Navigates directly to a shell-hosted view.
        /// </summary>
        /// <param name="Page">The view to navigate to.</param>
        Task GoToAsync(BaseContentPage Page);

        /// <summary>
        /// Replaces the entire navigation stack with the page registered for the given route. After completion, back navigation cannot return to previous pages.
        /// Optionally provides navigation arguments to the new root page.
        /// </summary>
        /// <typeparam name="TArgs">Navigation arguments type.</typeparam>
        /// <param name="Route">The route whose page should become the new root.</param>
        /// <param name="Args">Optional navigation arguments for the root page.</param>
        Task SetRootAsync<TArgs>(string Route, TArgs? Args) where TArgs : NavigationArgs, new();

        /// <summary>
        /// Replaces the entire navigation stack with the page registered for the given route. After completion, back navigation cannot return to previous pages.
        /// </summary>
        /// <param name="Route">The route whose page should become the new root.</param>
        Task SetRootAsync(string Route);

        /// <summary>
        /// Replaces the entire navigation stack with the provided page instance. After completion, back navigation cannot return to previous pages.
        /// </summary>
        /// <param name="Page">The page instance to set as the new root.</param>
        Task SetRootAsync(BaseContentPage Page);

		/// <summary>
		/// Replaces the entire navigation stack with the given new pages, and shows the top one. The pages that are replaced
		/// are disposed, as on any change of the root.
		/// </summary>
		/// <remarks>
		/// An implementation may show the top page at once, without a transition, and only initialize the pages under it,
		/// so going back finds them ready. This default sets the first page as the root and goes to the others in turn, with
		/// the transitions those calls use. The pages are checked with <see cref="CheckNewStack"/> before anything changes.
		/// </remarks>
		/// <param name="Pages">The new pages: the root first, and the page to show last. At least one.</param>
		/// <returns>A task that completes when the new stack is in place.</returns>
		/// <exception cref="ArgumentNullException">The list is null.</exception>
		/// <exception cref="ArgumentException">The list is empty, holds a null page or a page twice, or holds a page that is
		/// already on the stack.</exception>
		Task ReplaceStackAsync(IReadOnlyList<BaseContentPage> Pages)
		{
			// The default knows only the page shown, not the rest of the stack.
			CheckNewStack(Pages, new BaseContentPage?[] { this.CurrentPage });
			BaseContentPage[] NewPages = Pages.ToArray();

			return ReplaceInTurnAsync(this, NewPages);

			static async Task ReplaceInTurnAsync(INavigationService Navigation, BaseContentPage[] InOrder)
			{
				await Navigation.SetRootAsync(InOrder[0]);

				for (int i = 1; i < InOrder.Length; i++)
					await Navigation.GoToAsync(InOrder[i]);
			}
		}

		/// <summary>
		/// Checks the pages for <see cref="ReplaceStackAsync"/>, and throws at once when they cannot make a new stack.
		/// </summary>
		/// <remarks>
		/// A page that is already on the stack would be disposed as a replaced page while it is shown again, so the new
		/// stack takes only new pages.
		/// </remarks>
		/// <param name="Pages">The new pages.</param>
		/// <param name="StackPages">The pages on the stack now, as far as the caller knows them.</param>
		/// <exception cref="ArgumentNullException">The list is null.</exception>
		/// <exception cref="ArgumentException">The list is empty, holds a null page or a page twice, or holds a page that is
		/// on the stack now.</exception>
		internal static void CheckNewStack(IReadOnlyList<BaseContentPage> Pages, IEnumerable<BaseContentPage?> StackPages)
		{
			ArgumentNullException.ThrowIfNull(Pages);
			ArgumentNullException.ThrowIfNull(StackPages);

			if (Pages.Count == 0)
				throw new ArgumentException("The new stack needs at least one page.", nameof(Pages));

			HashSet<BaseContentPage> NewPages = new(ReferenceEqualityComparer.Instance);

			foreach (BaseContentPage? Page in Pages)
			{
				if (Page is null)
					throw new ArgumentException("The new stack cannot hold a null page.", nameof(Pages));

				if (!NewPages.Add(Page))
					throw new ArgumentException("The new stack cannot hold the same page twice.", nameof(Pages));
			}

			foreach (BaseContentPage? Page in StackPages)
			{
				if (Page is not null && NewPages.Contains(Page))
					throw new ArgumentException("The new stack cannot hold a page that is already on the stack.", nameof(Pages));
			}
		}

        /// <summary>
        /// Pops the current page from the navigation stack and displays the previous page.
        /// </summary>
        Task GoBackAsync();

        /// <summary>
        /// Pops all pages until only the root page remains on the navigation stack.
        /// </summary>
        Task PopToRootAsync();

        /// <summary>
        /// Gets the current visible view.
        /// </summary>
        BaseContentPage? CurrentPage { get; }

        /// <summary>
        /// Pops the latest navigation arguments if any.
        /// </summary>
        /// <typeparam name="TArgs">The navigation arguments type.</typeparam>
        /// <returns>Navigation arguments or null.</returns>
        TArgs? PopLatestArgs<TArgs>() where TArgs : NavigationArgs, new();
    }
}
