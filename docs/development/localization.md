# Add or change app text

Search [AppResources.resx](../../NeuroAccessMaui/Resources/Languages/AppResources.resx) for the English text first. If you reuse a key, check the other places it appears. A button label may need a different translation from a page title.

## Update a resource

Keep these files in [Resources/Languages](../../NeuroAccessMaui/Resources/Languages) together in the same change.

1. Add or edit the English entry in `AppResources.resx`.
2. Update the same key by hand in `AppResources.sv.resx`, `AppResources.es.resx` and `AppResources.pt.resx`. Keep format placeholders consistent.
3. Check that `AppResources.Designer.cs` exposes the matching property. Visual Studio can regenerate it. In other editors, add the property by hand.
4. Reference the key as `ServiceRef.Localizer[nameof(AppResources.MyKey)]` in C# or `{l:Localize MyKey}` in XAML.

Run the [localization checks](../../tests/NeuroAccessMaui.UnitTests/Localization/LocalizationResourceTests.cs) in isolation while editing.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj --filter FullyQualifiedName~LocalizationResourceTests
```

Use `nameof` for fixed C# keys, including constructor arguments and switch expressions. Map known values explicitly. Build a key at runtime only when an external value, such as a server message code, determines it.

## Check the result

Switch languages and check the view with larger text. Verify that long labels can wrap and that buttons remain reachable.

<details>
<summary>Generating the other eight app translations</summary>

[TranslateResources.bat](../../Translation/TranslateResources.bat) generates Danish, Finnish, French, German, Norwegian, Romanian, Russian and Serbian. Run it from the `Translation` folder on Windows with the translation utility built in a sibling [IoT Gateway](https://github.com/PeterWaher/IoTGateway) checkout. The script also updates iOS permission resources. Review the resulting diff separately.

</details>

---

[All documentation](../README.md)
