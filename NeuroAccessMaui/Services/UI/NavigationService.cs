using System.Collections.Concurrent;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.UI.Pages;
using NeuroAccessMaui.UI.Pages.Main;
using Waher.Runtime.Inventory;


namespace NeuroAccessMaui.Services.UI
{
    /// <summary>
    /// Navigation service managing a custom stack of <see cref="BaseContentPage"/> instances.
    /// Modal navigation is deprecated in favor of blocking popups (see <see cref="PopupOptions.IsBlocking"/>).
    /// </summary>
    [Singleton]
    public class NavigationService : INavigationService
    {
        private readonly Stack<BaseContentPage> screenStack = new();
        private readonly Stack<NavigationArgs?> navigationArgsStack = new();
        private readonly ConcurrentQueue<Func<Task>> taskQueue = new();
        private readonly Dictionary<string, NavigationArgs> navigationArgsMap = new();

        private bool isNavigating;
        private bool isExecuting;
        private NavigationArgs? latestArguments;

        private bool IsBusy => this.isNavigating || this.isExecuting;

        private IShellPresenter Presenter => UiPageResolver.GetRequiredShellPresenter();

        #region INavigationService implementation

        /// <inheritdoc/>
        public BaseContentPage? CurrentPage => this.screenStack.Count > 0 ? this.screenStack.Peek() : null;

        /// <inheritdoc/>
        public Task GoToAsync(string Route) => this.GoToAsync(Route, Services.UI.BackMethod.Inherited, null);

        /// <inheritdoc/>
        public Task GoToAsync(string Route, BackMethod BackMethod, string? UniqueId = null) => this.GoToAsync<NavigationArgs>(Route, null, BackMethod, UniqueId);

        /// <inheritdoc/>
        public Task GoToAsync<TArgs>(string Route, TArgs? Args) where TArgs : NavigationArgs, new() => this.GoToAsync(Route, Args, Services.UI.BackMethod.Inherited, null);

        /// <inheritdoc/>
        public Task GoToAsync<TArgs>(string Route, TArgs? Args, BackMethod BackMethod, string? UniqueId = null) where TArgs : NavigationArgs, new()
        {
            return this.Enqueue(async () =>
            {
                BaseContentPage? SourcePage = this.screenStack.Count > 0 ? this.screenStack.Peek() : null;
                NavigationArgs? parent = this.navigationArgsStack.Count > 0 ? this.navigationArgsStack.Peek() : null;
                NavigationArgs navArgs = Args ?? new TArgs();
                navArgs.SetBackArguments(parent, BackMethod, UniqueId);
                this.latestArguments = navArgs;
                this.PushArgs(Route, navArgs);

                BaseContentPage page = Routing.GetOrCreateContent(Route, ServiceRef.Provider) as BaseContentPage
                    ?? throw new InvalidOperationException($"No page registered for route '{Route}' or not a BaseContentPage");

                long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, "GoTo", SourcePage, page, Route, BackMethod);
                this.navigationArgsStack.Push(navArgs);
                this.screenStack.Push(page);

                Task initializationTask = Task.CompletedTask;
                try
                {
                    this.isNavigating = true;
                    await this.Presenter.ShowScreen(page, TransitionType.Fade);
                    this.Presenter.UpdateBars(page);
                    initializationTask = EnsureInitializedAsync(page);
                    _ = page.Dispatcher.Dispatch(async () =>
                    {
                        try
                        {
                            await initializationTask;
                            await Task.Yield();
                            await App.WaitForServicesAsync();
                            await page.OnAppearingAsync();
                            UiTelemetry.LogPageAppeared(ServiceRef.LogService, page, "GoTo");
                            UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, "GoTo", SourcePage, page, StartTimestamp, Route, BackMethod);
                            navArgs.NavigationCompletionSource.TrySetResult(true);
                        }
                        catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                        catch (Exception ex)
                        {
                            Exception UnnestedException = Waher.Events.Log.UnnestException(ex);
                            UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, page, "Appearing", "GoTo", UnnestedException);
                            UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoTo", UnnestedException, SourcePage, page, StartTimestamp, Route, BackMethod);
                            ServiceRef.LogService.LogException(UnnestedException);
                        }
                        finally { navArgs.NavigationCompletionSource.TrySetResult(false); }
                    });
                }
                catch (Exception ex)
                {
                    Exception UnnestedException = Waher.Events.Log.UnnestException(ex);
                    UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoTo", UnnestedException, SourcePage, page, StartTimestamp, Route, BackMethod);
                    ServiceRef.LogService.LogException(UnnestedException);
                    navArgs.NavigationCompletionSource.TrySetResult(false);
                }
                finally { this.isNavigating = false; }
            });
        }

        /// <inheritdoc/>
        public Task GoToAsync(BaseContentPage Page)
        {
            return this.Enqueue(async () =>
            {
                BaseContentPage? SourcePage = this.screenStack.Count > 0 ? this.screenStack.Peek() : null;
                long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, "GoToPage", SourcePage, Page);
                this.latestArguments = null;
                this.navigationArgsStack.Push(null);
                this.screenStack.Push(Page);
                Task initializationTask = Task.CompletedTask;
                try
                {
                    this.isNavigating = true;
                    await this.Presenter.ShowScreen(Page, TransitionType.Fade);
                    this.Presenter.UpdateBars(Page);
                    initializationTask = EnsureInitializedAsync(Page);
                    _ = Page.Dispatcher.Dispatch(async () =>
                    {
                        try
                        {
                            await initializationTask;
                            await Task.Yield();
                            await App.WaitForServicesAsync();
                            await Page.OnAppearingAsync();
                            UiTelemetry.LogPageAppeared(ServiceRef.LogService, Page, "GoToPage");
                            UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, "GoToPage", SourcePage, Page, StartTimestamp);
                        }
                        catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                        catch (Exception ex)
                        {
                            Exception UnnestedException = Waher.Events.Log.UnnestException(ex);
                            UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, Page, "Appearing", "GoToPage", UnnestedException);
                            UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoToPage", UnnestedException, SourcePage, Page, StartTimestamp);
                            ServiceRef.LogService.LogException(UnnestedException);
                        }
                    });
                }
                catch (Exception ex)
                {
                    UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoToPage", Waher.Events.Log.UnnestException(ex), SourcePage, Page, StartTimestamp);
                    throw;
                }
                finally { this.isNavigating = false; }
            });
        }

        /// <inheritdoc/>
        public Task SetRootAsync(string Route)
        {
            return this.Enqueue(async () =>
            {
                BaseContentPage page = Routing.GetOrCreateContent(Route, ServiceRef.Provider) as BaseContentPage
                    ?? throw new InvalidOperationException($"No page registered for route '{Route}' or not a BaseContentPage");
                await this.SetRootInternalAsync(page, null, "SetRoot", Route);
            });
        }

        /// <inheritdoc/>
        public Task SetRootAsync(BaseContentPage Page) => this.Enqueue(async () => await this.SetRootInternalAsync(Page, null, "SetRootPage"));

        /// <inheritdoc/>
        public Task SetRootAsync<TArgs>(string Route, TArgs? Args) where TArgs : NavigationArgs, new()
        {
            return this.Enqueue(async () =>
            {
                TArgs navArgs = Args ?? new TArgs();
                this.latestArguments = navArgs;
                BaseContentPage page = Routing.GetOrCreateContent(Route, ServiceRef.Provider) as BaseContentPage
                    ?? throw new InvalidOperationException($"No page registered for route '{Route}' or not a BaseContentPage");
                await this.SetRootInternalAsync(page, navArgs, "SetRoot", Route);
            });
        }

		/// <inheritdoc/>
		public Task ReplaceStackAsync(IReadOnlyList<BaseContentPage> Pages)
		{
			INavigationService.CheckNewStack(Pages, this.screenStack.ToArray());

			BaseContentPage[] NewPages = Pages.ToArray();
			return this.Enqueue(async () => await this.ReplaceStackInternalAsync(NewPages));
		}

        /// <inheritdoc/>
        public Task GoBackAsync() => this.Enqueue(this.InternalGoBackAsync);

        /// <inheritdoc/>
        public Task PopToRootAsync() => this.Enqueue(async () =>
        {
            if (this.screenStack.Count <= 1)
                return;
            BaseContentPage SourcePage = this.screenStack.Peek();
            BaseContentPage RootPage = this.screenStack.Last();
            long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, "PopToRoot", SourcePage, RootPage);
            List<BaseContentPage> removedPages = new();
            bool transitionCompleted = false;
            this.isNavigating = true;
            try
            {
                while (this.screenStack.Count > 1)
                {
                    _ = this.navigationArgsStack.Pop();
                    BaseContentPage popped = this.screenStack.Pop();
                    this.RemoveArgsFor(popped);
                    removedPages.Add(popped);
                }
                BaseContentPage root = this.screenStack.Peek();
                await this.Presenter.ShowScreen(root, TransitionType.Fade);
                transitionCompleted = true;
                _ = root.Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        await Task.Yield();
                        await App.WaitForServicesAsync();
                        await root.OnAppearingAsync();
                        UiTelemetry.LogPageAppeared(ServiceRef.LogService, root, "PopToRoot");
                        UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, "PopToRoot", SourcePage, root, StartTimestamp);
                    }
                    catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                    catch (Exception ex)
                    {
                        UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, root, "Appearing", "PopToRoot", ex);
                        UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "PopToRoot", ex, SourcePage, root, StartTimestamp);
                        ServiceRef.LogService.LogException(ex);
                    }
                });
                this.Presenter.UpdateBars(root);
            }
            catch (Exception ex) when (App.IsLifecycleException(ex)) { }
            catch (Exception ex)
            {
                UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "PopToRoot", ex, SourcePage, RootPage, StartTimestamp);
                ServiceRef.LogService.LogException(ex);
            }
            finally { this.isNavigating = false; }

            await Task.Yield();
            for (int i = 0; i < removedPages.Count; i++)
            {
                BaseContentPage removed = removedPages[i];
                try
                {
                    bool skipDisappearing = transitionCompleted && i == 0;
                    if (!skipDisappearing)
                        await removed.OnDisappearingAsync();
                    await removed.OnDisposeAsync();
                    if (removed is IAsyncDisposable asyncDisposable)
                        await asyncDisposable.DisposeAsync();
                    else if (removed is IDisposable disposable)
                        disposable.Dispose();
                    ReleaseNativeViews(removed);
                }
                catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                catch (Exception ex)
                {
                    UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, removed, "Cleanup", "PopToRoot", ex);
                    ServiceRef.LogService.LogException(ex);
                }
            }
        });

        /// <inheritdoc/>
        public TArgs? PopLatestArgs<TArgs>() where TArgs : NavigationArgs, new()
        {
            if (this.latestArguments is TArgs match)
            {
                this.latestArguments = null;
                return match;
            }
            if (this.screenStack.Count > 0)
            {
                BaseContentPage page = this.screenStack.Peek();
                string route = Routing.GetRoute(page) ?? string.Empty;
                if (TryGetPageName(route, out string pageName))
                {
                    foreach (KeyValuePair<string, NavigationArgs> kv in this.navigationArgsMap.ToList())
                    {
                        if (kv.Key.StartsWith(pageName, StringComparison.OrdinalIgnoreCase))
                        {
                            this.navigationArgsMap.Remove(kv.Key);
                            if (kv.Value is TArgs typed)
                                return typed;
                        }
                    }
                }
            }
            return null;
        }

        #endregion

        #region Back handling

        public bool WouldHandleBack() => true; // Always intercept

        public Task<bool> HandleBackAsync()
        {
            if (this.IsBusy)
                return Task.FromResult(true);
            TaskCompletionSource<bool> tcs = new();
            _ = this.Enqueue(async () =>
            {
                try
                {
                    if (ServiceRef.PopupService.HasOpenPopups)
                    {
                        // PopupService handles dismissal via shell event; just consume.
                        tcs.TrySetResult(true);
                        return;
                    }
                    BaseContentPage? page = this.screenStack.Count > 0 ? this.screenStack.Peek() : null;
                    if (page is IBackButtonHandler pageHandler)
                    {
                        try { if (await pageHandler.OnBackButtonPressedAsync()) { tcs.TrySetResult(true); return; } } catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                        catch (Exception ex) { ServiceRef.LogService.LogException(ex); }
                    }
                    if (page?.BindingContext is IBackButtonHandler vmHandler)
                    {
                        try { if (await vmHandler.OnBackButtonPressedAsync()) { tcs.TrySetResult(true); return; } } catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                        catch (Exception ex) { ServiceRef.LogService.LogException(ex); }
                    }
                    if (this.screenStack.Count > 1)
                    {
                        await this.InternalGoBackAsync();
                        tcs.TrySetResult(true);
                        return;
                    }
                    tcs.TrySetResult(true); // consume
                }
                catch (Exception ex)
                {
                    ServiceRef.LogService.LogException(ex);
                    tcs.TrySetResult(true);
                }
            });
            return tcs.Task;
        }

        private async Task InternalGoBackAsync()
        {
            if (this.screenStack.Count <= 1)
                return;
            List<BaseContentPage> removedPages = new();
            bool transitionCompleted = false;
            BaseContentPage SourcePage = this.screenStack.Peek();
            BaseContentPage? TargetPage = null;
            long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, "GoBack", SourcePage, null);
            try
            {
                NavigationArgs? poppedArgs = this.navigationArgsStack.Pop();
                BaseContentPage popped = this.screenStack.Pop();
                this.RemoveArgsFor(popped);
                removedPages.Add(popped);

                int levels = ComputeBackLevels(poppedArgs);
                for (int i = 1; i < levels && this.screenStack.Count > 1; i++)
                {
                    _ = this.navigationArgsStack.Pop();
                    BaseContentPage extra = this.screenStack.Pop();
                    this.RemoveArgsFor(extra);
                    removedPages.Add(extra);
                }

                BaseContentPage target = this.screenStack.Peek();
                TargetPage = target;
                this.isNavigating = true;
				await this.Presenter.ShowScreen(target, TransitionType.Fade);
                transitionCompleted = true;
                _ = target.Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        await Task.Yield();
                        await App.WaitForServicesAsync();
                        await target.OnAppearingAsync();
                        UiTelemetry.LogPageAppeared(ServiceRef.LogService, target, "GoBack");
                        UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, "GoBack", SourcePage, target, StartTimestamp);
                    }
                    catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                    catch (Exception ex)
                    {
                        UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, target, "Appearing", "GoBack", ex);
                        UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoBack", ex, SourcePage, target, StartTimestamp);
                        ServiceRef.LogService.LogException(ex);
                    }
                });
                this.Presenter.UpdateBars(target);
            }
            catch (Exception ex) when (App.IsLifecycleException(ex)) { }
            catch (Exception ex)
            {
                UiTelemetry.LogNavigationFailed(ServiceRef.LogService, "GoBack", ex, SourcePage, TargetPage, StartTimestamp);
                ServiceRef.LogService.LogException(ex);
            }
            finally { this.isNavigating = false; }

            await Task.Yield();
            for (int i = 0; i < removedPages.Count; i++)
            {
                BaseContentPage removed = removedPages[i];
                try
                {
                    bool skipDisappearing = transitionCompleted && i == 0;
                    if (!skipDisappearing)
                        await removed.OnDisappearingAsync();
                    await removed.OnDisposeAsync();
                    if (removed is IAsyncDisposable asyncDisposable)
                        await asyncDisposable.DisposeAsync();
                    else if (removed is IDisposable disposable)
                        disposable.Dispose();
                    ReleaseNativeViews(removed);
                }
                catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                catch (Exception ex)
                {
                    UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, removed, "Cleanup", "GoBack", ex);
                    ServiceRef.LogService.LogException(ex);
                }
            }
        }

        #endregion

        #region Queue & helpers

        private Task Enqueue(Func<Task> action)
        {
            TaskCompletionSource<bool> tcs = new();
            this.taskQueue.Enqueue(async () =>
            {
                try { await action(); tcs.TrySetResult(true); }
                catch (Exception ex) { tcs.TrySetException(ex); }
            });
            if (!this.isExecuting)
            {
                this.isExecuting = true;
                MainThread.BeginInvokeOnMainThread(async () => await this.ProcessQueueAsync());
            }
            return tcs.Task;
        }

        private async Task ProcessQueueAsync()
        {
            try
            {
                while (this.taskQueue.TryDequeue(out Func<Task>? action))
                    await action();
            }
            catch (Exception ex) when (App.IsLifecycleException(ex)) { }
            catch (Exception ex) { ServiceRef.LogService.LogException(ex); }
            finally { this.isExecuting = false; }
        }

        private static async Task EnsureInitializedAsync(object obj)
        {
            if (obj is ILifeCycleView lcv)
            {
                System.Reflection.PropertyInfo? prop = obj.GetType().GetProperty("IsInitialized", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                bool isInit = false;
                if (prop?.CanRead == true)
                    isInit = (bool)(prop.GetValue(obj) ?? false);
                if (!isInit)
                {
                    await App.WaitForServicesAsync();
                    await lcv.OnInitializeAsync();
                    if (prop?.CanWrite == true)
                        prop.SetValue(obj, true);
                }
            }
        }

        /// <summary>
        /// Disconnects the handlers of a page that has left the stack, so its native views are let go at once.
        /// </summary>
        /// <remarks>
        /// A removed page is never shown again. Without this, anything that still holds the page, such as a shared object
        /// it subscribed to, also keeps every native view on it alive, and the app runs out of Java references after a
        /// few dozen pages.
        /// </remarks>
        /// <param name="Page">The page that was removed.</param>
        private static void ReleaseNativeViews(BaseContentPage Page)
        {
            try
            {
                Page.DisconnectHandlers();
            }
            catch (Exception Ex)
            {
                ServiceRef.LogService.LogException(Ex);
            }
        }

        private static int ComputeBackLevels(NavigationArgs? args)
        {
            if (args is null)
                return 1;
            try
            {
                string backRoute = args.GetBackRoute();
                if (string.IsNullOrWhiteSpace(backRoute))
                    return 1;
                return backRoute.Split('/', StringSplitOptions.RemoveEmptyEntries).Count(s => s == "..");
            }
            catch { return 1; }
        }

        private void PushArgs(string Route, NavigationArgs Args)
        {
            this.latestArguments = Args;
            if (TryGetPageName(Route, out string pageName))
            {
                string key = pageName;
                if (!string.IsNullOrEmpty(Args.UniqueId))
                    key += "?UniqueId=" + Args.UniqueId;
                this.navigationArgsMap[key] = Args;
            }
        }

        private void RemoveArgsFor(object view)
        {
            string route = string.Empty;
            if (view is BindableObject bindable)
                route = Routing.GetRoute(bindable) ?? string.Empty;
            if (TryGetPageName(route, out string pageName))
            {
                foreach (KeyValuePair<string, NavigationArgs> kv in this.navigationArgsMap.ToList())
                {
                    if (kv.Key.StartsWith(pageName, StringComparison.OrdinalIgnoreCase))
                        this.navigationArgsMap.Remove(kv.Key);
                }
            }
        }

        private static bool TryGetPageName(string Route, out string PageName)
        {
            PageName = string.Empty;
            if (!string.IsNullOrWhiteSpace(Route))
            {
                string trimmed = Route.TrimStart('.', '/');
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    PageName = trimmed;
                    return true;
                }
            }
            return false;
        }

        private async Task SetRootInternalAsync(BaseContentPage Page, NavigationArgs? Args, string Action, string? Route = null)
        {
            BaseContentPage? SourcePage = this.screenStack.Count > 0 ? this.screenStack.Peek() : null;
            long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, Action, SourcePage, Page, Route);
            List<BaseContentPage> removedPages = new();
            while (this.screenStack.Count > 0)
            {
                BaseContentPage existing = this.screenStack.Pop();
                removedPages.Add(existing);
                this.RemoveArgsFor(existing);
            }
            this.navigationArgsStack.Clear();
            this.navigationArgsMap.Clear();
            this.latestArguments = Args;
            this.navigationArgsStack.Push(null);
            this.screenStack.Push(Page);
            if (Args is not null)
            {
                string route = Routing.GetRoute(Page) ?? Page.GetType().Name;
                this.PushArgs(route, Args);
            }
            Task initializationTask = Task.CompletedTask;
            bool transitionCompleted = false;
            try
            {
                this.isNavigating = true;
                await this.Presenter.ShowScreen(Page, TransitionType.Fade);
                transitionCompleted = true;
                this.Presenter.UpdateBars(Page);
                initializationTask = EnsureInitializedAsync(Page);
                _ = Page.Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        await initializationTask;
                        await Task.Yield();
                        await App.WaitForServicesAsync();
                        await Page.OnAppearingAsync();
                        UiTelemetry.LogPageAppeared(ServiceRef.LogService, Page, Action);
                        UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, Action, SourcePage, Page, StartTimestamp, Route);
                        Args?.NavigationCompletionSource.TrySetResult(true);
                    }
                    catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                    catch (Exception ex)
                    {
                        UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, Page, "Appearing", Action, ex);
                        UiTelemetry.LogNavigationFailed(ServiceRef.LogService, Action, ex, SourcePage, Page, StartTimestamp, Route);
                        ServiceRef.LogService.LogException(ex);
                    }
                    finally { Args?.NavigationCompletionSource.TrySetResult(false); }
                });
            }
            catch (Exception ex)
            {
                UiTelemetry.LogNavigationFailed(ServiceRef.LogService, Action, ex, SourcePage, Page, StartTimestamp, Route);
                ServiceRef.LogService.LogException(ex);
                Args?.NavigationCompletionSource.TrySetResult(false);
            }
            finally { this.isNavigating = false; }

            await Task.Yield();
            BaseContentPage? outgoingPage = removedPages.Count > 0 ? removedPages[0] : null;
            foreach (BaseContentPage removed in removedPages)
            {
                try
                {
                    bool skipDisappearing = transitionCompleted && ReferenceEquals(removed, outgoingPage);
                    if (!skipDisappearing)
                        await removed.OnDisappearingAsync();
                    await removed.OnDisposeAsync();
                    if (removed is IAsyncDisposable asyncDisposable)
                        await asyncDisposable.DisposeAsync();
                    else if (removed is IDisposable disposable)
                        disposable.Dispose();
                    ReleaseNativeViews(removed);
                }
                catch (Exception ex) when (App.IsLifecycleException(ex)) { }
                catch (Exception ex)
                {
                    UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, removed, "Cleanup", Action, ex);
                    ServiceRef.LogService.LogException(ex);
                }
            }
        }

		/// <summary>
		/// Puts new pages in place of the whole stack, shows the top one at once, without a transition, and disposes the
		/// pages that were replaced.
		/// </summary>
		/// <remarks>
		/// The pages under the top one are not shown, but are initialized, as if the user had come through them, since going
		/// back to a page only makes it appear.
		/// </remarks>
		/// <param name="Pages">The new pages: the root first, and the page to show last.</param>
		private async Task ReplaceStackInternalAsync(BaseContentPage[] Pages)
		{
			const string ActionName = "ReplaceStack";
			BaseContentPage TopPage = Pages[^1];
			BaseContentPage? SourcePage = this.screenStack.Count > 0 ? this.screenStack.Peek() : null;
			long StartTimestamp = UiTelemetry.LogNavigationStarted(ServiceRef.LogService, ActionName, SourcePage, TopPage);
			List<BaseContentPage> RemovedPages = new();

			while (this.screenStack.Count > 0)
			{
				BaseContentPage Existing = this.screenStack.Pop();
				RemovedPages.Add(Existing);
				this.RemoveArgsFor(Existing);
			}

			this.navigationArgsStack.Clear();
			this.navigationArgsMap.Clear();
			this.latestArguments = null;

			foreach (BaseContentPage Page in Pages)
			{
				this.navigationArgsStack.Push(null);
				this.screenStack.Push(Page);
			}

			bool TransitionCompleted = false;
			try
			{
				this.isNavigating = true;
				await this.Presenter.ShowScreen(TopPage, TransitionType.None);
				TransitionCompleted = true;
				this.Presenter.UpdateBars(TopPage);

				// A page under the top one that fails to initialize is logged, and never keeps the top page from showing.
				for (int i = 0; i < Pages.Length - 1; i++)
				{
					BaseContentPage LowerPage = Pages[i];
					try
					{
						await EnsureInitializedAsync(LowerPage);
					}
					catch (Exception Ex) when (App.IsLifecycleException(Ex)) { }
					catch (Exception Ex)
					{
						UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, LowerPage, "Initializing", ActionName, Ex);
						ServiceRef.LogService.LogException(Ex);
					}
				}

				Task InitializationTask = EnsureInitializedAsync(TopPage);
				_ = TopPage.Dispatcher.Dispatch(async () =>
				{
					try
					{
						await InitializationTask;
						await Task.Yield();
						await App.WaitForServicesAsync();
						await TopPage.OnAppearingAsync();
						UiTelemetry.LogPageAppeared(ServiceRef.LogService, TopPage, ActionName);
						UiTelemetry.LogNavigationCompleted(ServiceRef.LogService, ActionName, SourcePage, TopPage, StartTimestamp);
					}
					catch (Exception Ex) when (App.IsLifecycleException(Ex)) { }
					catch (Exception Ex)
					{
						UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, TopPage, "Appearing", ActionName, Ex);
						UiTelemetry.LogNavigationFailed(ServiceRef.LogService, ActionName, Ex, SourcePage, TopPage, StartTimestamp);
						ServiceRef.LogService.LogException(Ex);
					}
				});
			}
			catch (Exception Ex) when (App.IsLifecycleException(Ex)) { }
			catch (Exception Ex)
			{
				UiTelemetry.LogNavigationFailed(ServiceRef.LogService, ActionName, Ex, SourcePage, TopPage, StartTimestamp);
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.isNavigating = false;
			}

			await Task.Yield();
			await ReleaseRemovedPagesAsync(RemovedPages, TransitionCompleted, ActionName);
		}

		/// <summary>
		/// Tells pages that have left the stack that they disappear, disposes them and lets go of their native views. The
		/// page that was shown has already heard that it disappears when the transition away from it completed.
		/// </summary>
		/// <param name="RemovedPages">The pages that left the stack, the one that was shown first.</param>
		/// <param name="TransitionCompleted">If the transition away from the page that was shown completed.</param>
		/// <param name="ActionName">The navigation action, for the log.</param>
		private static async Task ReleaseRemovedPagesAsync(List<BaseContentPage> RemovedPages, bool TransitionCompleted,
			string ActionName)
		{
			for (int i = 0; i < RemovedPages.Count; i++)
			{
				BaseContentPage Removed = RemovedPages[i];
				try
				{
					if (!TransitionCompleted || i > 0)
						await Removed.OnDisappearingAsync();

					await Removed.OnDisposeAsync();

					if (Removed is IAsyncDisposable AsyncDisposable)
						await AsyncDisposable.DisposeAsync();
					else if (Removed is IDisposable Disposable)
						Disposable.Dispose();

					ReleaseNativeViews(Removed);
				}
				catch (Exception Ex) when (App.IsLifecycleException(Ex)) { }
				catch (Exception Ex)
				{
					UiTelemetry.LogPageLifecycleFailed(ServiceRef.LogService, Removed, "Cleanup", ActionName, Ex);
					ServiceRef.LogService.LogException(Ex);
				}
			}
		}

        #endregion
    }
}
