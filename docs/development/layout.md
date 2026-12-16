# Safe areas, keyboards and bars

A form should keep its actions reachable when the keyboard opens. Test the first and last fields on a device with a cutout, then dismiss the keyboard and check that the original spacing returns.

## Safe areas and the keyboard

`CustomShell` turns off MAUI's own safe-area handling (it sets `SafeAreaEdges` to `None`) and pads the page slot itself. Never hard-code safe-area margins, and do not use MAUI's `SafeAreaEdges` on pages.

### Safe areas

Set the [`SafeArea`](../../NeuroAccessMaui/UI/SafeArea.cs) attached properties on the page root. The shell reads them only from the page, not from views inside it.

| `SafeArea.Mode` | Padding |
| --- | --- |
| `Default` (not set) or `All` | All four insets. |
| `Top`, `Bottom`, `TopAndBottom`, `Left`, `Right`, `RightAndLeft` | Only those edges. |
| `Ignore` | None. The page draws under the system bars. |
| `Custom` | The `SafeArea.CustomPadding` value. |

A page that leaves an edge to its own layout can place single elements with [`SafeInsetsExtension`](../../NeuroAccessMaui/MarkupExtensions/SafeInsetsExtension.cs), which returns a `Thickness` for the edges you name (`Top`, `Bottom`, `TopAndBottom` (the default), `Left`, `Right`, `RightAndLeft` or `All`):

```xml
<base:BaseContentPage
	x:Class="NeuroAccessMaui.UI.Pages.Kyc.KycProfilePhotoCameraPage"
	xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
	xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
	xmlns:ui="clr-namespace:NeuroAccessMaui.UI"
	xmlns:base="clr-namespace:NeuroAccessMaui.UI.Pages"
	xmlns:ext="clr-namespace:NeuroAccessMaui.MarkupExtensions"
	ui:KeyboardInsets.Mode="Ignore"
	ui:SafeArea.Mode="Ignore">
	<Grid>
		<!-- The camera preview fills the whole screen. -->
		<Grid
			VerticalOptions="Start"
			Margin="{ext:SafeInsets Type=Top}" />
	</Grid>
</base:BaseContentPage>
```

`SafeInsetsExtension` reads the insets once, when the XAML loads. The shell's own padding is applied again on every navigation and size change.

### Keyboard insets

[`KeyboardInsetsService`](../../NeuroAccessMaui/Services/UI/KeyboardInsetsService.cs) (`ServiceRef.KeyboardInsetsService`) turns the platform's keyboard events into a `KeyboardHeight`, an `IsKeyboardVisible` flag and a `KeyboardInsetChanged` event, raised on the main thread. `CustomShell` listens to it and adds the keyboard height to the bottom padding of the page, the popup overlay and the toast layer, with a short animation. On iOS it first subtracts the bottom safe area, which the reported keyboard height already includes. Tapping outside an entry hides the keyboard.

Set [`KeyboardInsets.Mode`](../../NeuroAccessMaui/UI/KeyboardInsets.cs) on the page root to change this for a page:

| `KeyboardInsets.Mode` | Effect |
| --- | --- |
| `Automatic` (default) | The shell adds the keyboard height to the page's bottom padding. |
| `Manual` | The shell does not pad the page. The page handles the keyboard itself. |
| `Ignore` | The shell does not pad the page. |

`Manual` and `Ignore` behave the same in the shell. Use `Manual` to say that the page reacts to the keyboard itself. To react, implement [`IKeyboardInsetAware`](../../NeuroAccessMaui/UI/KeyboardInsets.cs) on the page or its view model. The shell calls `OnKeyboardInsetChanged` on the current page and its binding context, on each open popup and its binding context, and on the active toast, whatever the mode. [`KycProcessViewModel`](../../NeuroAccessMaui/UI/Pages/Kyc/KycProcessViewModel.cs) uses it to hide its bottom bar while the keyboard is open:

Popups and toasts sit in their own layers above the page. On Android the shell measures the keyboard for those layers from the bottom of the screen, system bar included, so a popup clears the keyboard also on pages without a bottom safe area, such as the main page and its tabs.

```csharp
/// <inheritdoc/>
public void OnKeyboardInsetChanged(KeyboardInsetChangedEventArgs Args)
{
	bool Visible = Args.IsVisible;
	if (this.isKeyboardVisible == Visible)
		return;

	this.isKeyboardVisible = Visible;
	this.OnPropertyChanged(nameof(this.IsKeyboardVisible));
	this.OnPropertyChanged(nameof(this.ShowBottomBar));
}
```

For a view inside a page that should follow the keyboard on its own, [`KeyboardInsetsPaddingBehavior`](../../NeuroAccessMaui/UI/Behaviors/KeyboardInsetsPaddingBehavior.cs) adds the keyboard height to that view's bottom padding. Nothing uses it yet.

Popups and toasts already move above the keyboard, so leave that alone unless you have a clear reason.

## Top and bottom bars

`CustomShell` has a top bar row above the page and a bottom bar row below it. After each navigation it calls `UpdateBars` for the new page, which reads two attached properties from [`NavigationBars`](../../NeuroAccessMaui/Services/UI/CustomShell.cs) (`TopBarVisible` and `NavBarVisible`, both `false` by default) and, if the page implements `IBarContentProvider`, takes the bar content from its `TopBarContent` and `NavBarContent`. The shell pads the top bar with the top safe area and the bottom bar with the bottom safe area.

Pages draw their own headers and usually bind Back to `GoBackCommand`. [MainPage](../../NeuroAccessMaui/UI/Pages/Main/MainPage.xaml) also draws a connection bar and its own bottom tabs. Scan opens an action. Home, Wallet, Contacts and Chats select views in a `ViewSwitcher`.

- **From another page**, pass [MainNavigationArgs](../../NeuroAccessMaui/UI/Pages/Main/MainNavigationArgs.cs). Set `TargetTabKey` to a [MainTabKeys](../../NeuroAccessMaui/UI/Pages/Main/MainTabKeys.cs) value or use `TargetTabIndex`. The page reads these in `OnAppearingAsync`.
- **From a view inside MainPage**, call `MainViewModel.SelectTab`.

Contracts are not a tab. They open as a page of their own, with Back, from the top of "More in the app" on Home: navigate to `MyContractsPage` with `new MyContractsNavigationArgs(ContractsListMode.Contracts)` and `BackMethod.Pop`. The old key `contracts` still works: the main page opens that page over the tabs instead of selecting a tab (`MainTabKeys.OpensContracts`). The contacts list and the contracts list each have an internal constructor that takes their arguments, for a host that shows them without navigating; the Contacts tab uses it and turns the Back button off (`ContactListViewModel.ShowsBackButton`).

---

[All documentation](../README.md)
