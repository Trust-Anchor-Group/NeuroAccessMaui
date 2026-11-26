using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Chats;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts;
using NeuroAccessMaui.UI.Pages.Wallet.MyWallet;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// The main page: the connection bar, the page of the selected tab, and the tab bar with Home, Wallet, Scan, Contacts
	/// and Chats. Each tab keeps its page, and the page's state, while another tab is shown. The contracts open as a page of
	/// their own, from Home.
	/// </summary>
	public partial class MainPage
	{
		private bool isFirstAppear = true;

		/// <summary>
		/// Creates the main page.
		/// </summary>
		/// <param name="ViewModel">The view model of the tabs and the connection bar.</param>
		public MainPage(MainViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel ?? throw new ArgumentNullException(nameof(ViewModel));
			this.InitializeTabs();
			this.ShapeTabBar();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();
			try
			{
				this.ApplyNavigationArgs();

				if (this.ContentSwitcher is not null && !this.isFirstAppear)
					await this.ContentSwitcher.NotifyHostAppearingAsync();
				else
					this.isFirstAppear = false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			try
			{
				if (this.ContentSwitcher is not null)
					await this.ContentSwitcher.NotifyHostDisappearingAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				await base.OnDisappearingAsync();
			}
		}

		/// <inheritdoc/>
		/// <remarks>
		/// <para>The switcher keeps the pages of the tabs for as long as the main page lives, and never disposes them, so they
		/// are disposed with it. That ends the subscriptions of their view models when the main page is replaced, for example
		/// after a change of language.</para>
		/// <para>The switcher initializes both a tab's page and the page's view model, so both are disposed, as the switcher
		/// itself does. A tab's native views are let go too, since a cached tab that is not shown may no longer be part of
		/// the page.</para>
		/// </remarks>
		public override async Task OnDisposeAsync()
		{
			View[] TabViews = this.ContentSwitcher.Views.ToArray();

			foreach (View TabView in TabViews)
			{
				object? TabViewModel = TabView.BindingContext;

				if (TabView is ILifeCycleView TabPage)
					await DisposeLoggedAsync(TabPage);

				if (TabViewModel is ILifeCycleView TabLifeCycle && !ReferenceEquals(TabViewModel, TabView))
					await DisposeLoggedAsync(TabLifeCycle);

				try
				{
					TabView.DisconnectHandlers();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			await base.OnDisposeAsync();

			// Disposes a tab's page or view model, and logs a failure, so the other tabs are still disposed.
			static async Task DisposeLoggedAsync(ILifeCycleView Target)
			{
				try
				{
					await Target.OnDisposeAsync();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}
		}

		/// <summary>
		/// Rounds the tab bar's top corners, and pads it with the bottom safe area, since the page leaves that edge to the
		/// tab bar.
		/// </summary>
		private void ShapeTabBar()
		{
			double Radius = KitShapes.Radius("CardCornerRadius");
			this.TabBar.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(Radius, Radius, 0, 0) };

			Thickness BarPadding = this.TabBar.Padding;
			BarPadding.Bottom += SafeArea.ResolveInsetsForMode(SafeAreaMode.Bottom).Bottom;
			this.TabBar.Padding = BarPadding;
		}

		/// <summary>
		/// Creates the pages of the tabs, in the order of <see cref="MainTabKeys.Order"/>.
		/// </summary>
		private void InitializeTabs()
		{
			if (this.ContentSwitcher.Views.Count >= MainTabKeys.Order.Count)
			{
				this.EnsureSelectedTabIndex();
				return;
			}

			this.ContentSwitcher.Views.Clear();

			foreach (string Key in MainTabKeys.Order)
				this.ContentSwitcher.Views.Add(this.CreateTabView(Key));

			this.EnsureSelectedTabIndex();
		}

		/// <summary>
		/// Creates the page a tab shows. Scan opens the scanner instead, so it gets an empty view that is never shown.
		/// </summary>
		/// <param name="Key">The tab's key, from <see cref="MainTabKeys"/>.</param>
		/// <returns>The tab's page.</returns>
		private View CreateTabView(string Key)
		{
			switch (Key)
			{
				case MainTabKeys.Home:
					return this.ResolveView<HomePage>(Key);

				case MainTabKeys.Wallet:
					View WalletView = this.ResolveView<WalletPage>(Key);
					if (WalletView.BindingContext is WalletViewModel WalletViewModel)
						WalletViewModel.ShowBottomNavigation = false;

					return WalletView;

				case MainTabKeys.Contacts:
					return this.CreateContactsView();

				case MainTabKeys.Chats:
					return this.ResolveView<ChatsPage>(Key);

				default:
					return new ContentView();
			}
		}

		/// <summary>
		/// Creates the user's contacts, the same list the contacts page shows, without its Back button.
		/// </summary>
		/// <remarks>
		/// The list is given its arguments here, so it doesn't take the arguments of the navigation that opens the main page.
		/// </remarks>
		/// <returns>The list.</returns>
		private View CreateContactsView()
		{
			try
			{
				MyContactsPage ContactsPage = new(null);
				if (ContactsPage.BindingContext is ContactListViewModel ContactsViewModel)
					ContactsViewModel.ShowsBackButton = false;

				return ContactsPage;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return this.CreateFallbackView(MainTabKeys.Contacts);
			}
		}

		/// <summary>
		/// Shows the tab that the navigation arguments ask for, if any. A request for the Contracts tab the bar had before opens
		/// the contracts page over the tabs instead.
		/// </summary>
		private void ApplyNavigationArgs()
		{
			MainNavigationArgs? Args = ServiceRef.NavigationService.PopLatestArgs<MainNavigationArgs>();
			if (Args is null || this.BindingContext is not MainViewModel ViewModel)
				return;

			if (MainTabKeys.OpensContracts(Args.TargetTabKey))
			{
				_ = OpenContractsAsync();
				return;
			}

			int? Index = MainTabKeys.Resolve(Args.TargetTabKey, Args.TargetTabIndex);
			if (Index.HasValue)
				ViewModel.SelectedTabIndex = Index.Value;
		}

		/// <summary>
		/// Opens the user's contracts as a page of their own. Back returns to the tabs.
		/// </summary>
		private static async Task OpenContractsAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContractsPage),
					new MyContractsNavigationArgs(ContractsListMode.Contracts), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private View ResolveView<T>(string viewKey)
			where T : View
		{
			try
			{
				View? Resolved = ServiceHelper.GetService<T>();
				if (Resolved is not null)
					return Resolved;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return this.CreateFallbackView(viewKey);
		}

		private View CreateFallbackView(string viewKey)
		{
			return new ContentView
			{
				Content = new Label
				{
					Text = $"Unable to load {viewKey} view.",
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center
				}
			};
		}

		private void EnsureSelectedTabIndex()
		{
			int MaxIndex = this.ContentSwitcher.Views.Count - 1;
			if (MaxIndex < 0)
			{
				this.ContentSwitcher.SelectedIndex = 0;
				return;
			}

			if (this.ContentSwitcher.SelectedIndex > MaxIndex || this.ContentSwitcher.SelectedIndex < 0)
				this.ContentSwitcher.SelectedIndex = 0;
		}
	}
}
