[Neuro-Access](../README.md) / [Handbook](README.md)

# Contribute to Neuro-Access

A good pull request lets a reviewer reproduce one change. Describe the starting state, what to do and what should happen. For a UI change, include the platform, theme and text size you tried.

[Report a bug](#reporting-issues) / [Start a branch](#start-a-branch) / [Translate text](#translations) / [Run checks](#check-your-change) / [Open a pull request](#open-a-pull-request)

## Reporting issues

Search [GitHub Issues](https://github.com/Trust-Anchor-Group/NeuroAccessMaui/issues) first. Include the app and OS versions, steps, expected result and actual result. For a feature request, describe the task you want to complete.

Keep identity documents, invite codes, phone numbers and account details out of screenshots and logs. **Report security concerns privately** through [Trust Anchor Group](https://trustanchorgroup.com/).

## Start a branch

Start from [a working checkout](getting-started.md#get-the-code). For a direct clone, fetch the integration branch and create your working branch.

```sh
git fetch origin dev
git switch -c feature/contract-search origin/dev
```

For a fork, keep `origin` pointing to your fork. Add the main repository once and branch from its `dev`.

```sh
git remote add upstream https://github.com/Trust-Anchor-Group/NeuroAccessMaui.git
git fetch upstream dev
git switch -c fix/contract-search upstream/dev
```

| Work | Branch from | Merge into |
| --- | --- | --- |
| `feature/*`, `bugfix/*` or `fix/*` | `dev` | `dev` |
| `release/*` | `dev` | `main` |
| `hotfix/*` for an urgent production fix | `main` | `main` and `dev` |

## Make a focused change

Read the [guide for the feature](README.md#change-a-feature) and the [repository rules](../AGENTS.md). Local variables and parameters use PascalCase. Use explicit types and `this.` on instance members. The [style exceptions](../AGENTS.md#code-style) cover test and automation code.

| Change | Where it belongs |
| --- | --- |
| Layout or visual behavior | [Page XAML and code-behind](../NeuroAccessMaui/UI/Pages) or a [shared control](../NeuroAccessMaui/UI/Controls) |
| State and actions | The page's view model. Bind to observable properties and commands. |
| Shared behavior, network or storage | Check the [service catalog](services.md#service-catalog) before adding a service. |
| Plain .NET rule | Test the production type directly. The [unit project](../tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj) can link files without MAUI dependencies. |
| UI test selector | Add a stable key to [AutomationIds.cs](../NeuroAccessMaui/UI/Automation/AutomationIds.cs) and follow the [ID contract](../tests/contracts/automation-ids.md). |

## Translations

Keep these files in [Resources/Languages](../NeuroAccessMaui/Resources/Languages) together in the same change.

1. Add or edit the English entry in `AppResources.resx`.
2. Update the same key by hand in `AppResources.sv.resx`, `AppResources.es.resx` and `AppResources.pt.resx`. Keep format placeholders consistent.
3. Check that `AppResources.Designer.cs` exposes the matching property. Visual Studio can regenerate it. In other editors, add the property by hand.
4. Reference the key as `ServiceRef.Localizer[nameof(AppResources.MyKey)]` in C# or `{l:Localize MyKey}` in XAML.

Run the [localization checks](../tests/NeuroAccessMaui.UnitTests/Localization/LocalizationResourceTests.cs) in isolation while editing.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj --filter FullyQualifiedName~LocalizationResourceTests
```

<details>
<summary>Generating the other eight app translations</summary>

[TranslateResources.bat](../Translation/TranslateResources.bat) generates Danish, Finnish, French, German, Norwegian, Romanian, Russian and Serbian. Run it from the `Translation` folder on Windows with the translation utility built in a sibling [IoT Gateway](https://github.com/PeterWaher/IoTGateway) checkout. The script also updates iOS permission resources. Review the resulting diff separately.

</details>

## Check your change

From the repository root, replace the example path with the C# files you edited. Review names by hand because naming diagnostics are suggestions.

```sh
dotnet format style NeuroAccessMaui.sln --verify-no-changes --include path/to/File.cs
dotnet format whitespace . --folder --verify-no-changes --include path/to/File.cs
```

Run the [unit suites](getting-started.md#run-the-tests). For app changes, build Android and check the affected flow. For UI work, validate the selectors too.

```sh
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-android
pwsh -File tests/scripts/validate-automation-contract.ps1
```

The [test workflow](../.github/workflows/tests.yml) runs the app unit suite and automation contract for matching pull requests. Device runs are manual. For documentation, check local links, heading anchors and any commands you changed.

## Open a pull request

1. Review `git diff` and `git status --short`. Remove unrelated changes from the proposed diff and keep secrets and Firebase configuration local.
2. Push your branch and target **dev** for ordinary changes. Fill in the [pull request template](../.github/pull_request_template.md) with the reason, testing results, limitations and related issues.
3. Under **Changelog**, keep one line per change under **Added**, **Changed**, **Fixed** or **Removed**. Delete unused categories and empty bullets.

For example, a user-facing fix might read “Fixed the message field moving twice when the keyboard opens on iOS.”

After merge to `dev`, the [changelog workflow](../.github/workflows/aggregate-changelog.yml) opens a follow-up pull request for the Unreleased section of [CHANGELOG.md](../CHANGELOG.md). Leave that file to the workflow.
