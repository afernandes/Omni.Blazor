# Omni.Localization

`AndersonN.Omni.Localization` is the UI-framework-independent localization engine used by Omni.Blazor.
It provides typed resource boundaries, deterministic culture fallback, plural forms, catalog validation,
pseudolocales and adapters for the standard .NET `IStringLocalizer<T>` pipeline.

```csharp
public sealed class AppResource;

services.AddOmniLocalization();
services.AddOmniLocalizationResource<AppResource>(
    defaultCulture: "pt-BR",
    referenceCulture: "pt-BR",
    referenceTranslations: new Dictionary<string, string>
    {
        ["Home.Title"] = "Início"
    });
services.AddOmniTranslations<AppResource>("en", new Dictionary<string, string>
{
    ["Home.Title"] = "Home"
});
```

Inject `IOmniLocalizer<AppResource>` in any .NET application. The package has no dependency on
Blazor, Razor, JavaScript or static web assets.

Cardinal plural rules are compiled from the pinned Unicode CLDR 48 data. Decimal scale is significant: `1m` and `1.0m` can select different categories. Locale inheritance includes regional parents such as `pt-AO` → `pt-PT`; fallback catalogs select the category using their effective culture. Compact-number exponents are zero because this API accepts decimal values rather than compact notation.

The repository includes the source data and generator under `tools/data/cldr-48` and `tools/generate-plural-rules.py`, with 5,937 published CLDR sample checks. The generated rule/parent methods are marked `GeneratedCode` under the existing coverage policy; handwritten resolution and operand logic remain instrumented. The NuGet package includes `licenses/Unicode-LICENSE.txt` (Unicode License V3).
