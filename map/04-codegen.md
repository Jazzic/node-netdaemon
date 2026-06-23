# 04 · HassModel CodeGenerator — `src/HassModel/NetDaemon.HassModel.CodeGenerator`

A **command‑line tool** that connects to a live Home Assistant instance and emits strongly‑typed C#
`Entities` and `Services` classes. This is what gives you `entities.Light.HallwayLight` and
`light.TurnOn(...)` with full IntelliSense. The generated classes derive from the base types in
HassModel ([03](03-hassmodel.md)); the tool itself talks to HA through the Client ([02](02-client.md)).

Run by users at dev time (or via the `nd-codegen` tool) and regenerated whenever their HA entities
or services change.

## Pipeline at a glance

```
Program.cs ─ parse args / appsettings ─▶ Controller.RunAsync()
   1. HaRepositry.GetHaData()              fetch /api/states + /api/services   (via IHomeAssistantClient)
   2. EntityMetaDataGenerator              group states by (domain, isNumeric); build attribute schema
      + EntityMetaDataMerger               merge with previous metadata to keep attribute hints
   3. ServiceMetaDataParser                HA services JSON → HassServiceDomain[] / HassService[]
   4. Generator.GenerateTypes()            emit C# (Roslyn syntax) for entities + services + helpers
   5. save .cs output (+ metadata JSON for next run)
```

## Files

| File | Role |
|------|------|
| `Program.cs` | Entry point. Flags: `-o` output file, `-f` folder, `-ns` namespace, `-fpe` one‑file‑per‑entity; HA conn: `-host -port -ssl -token -bypass-cert`. Reads `appsettings.json` + env + args |
| `Controller.cs` | Orchestrates the pipeline above |
| `HaRepositry.cs` | Connects via `IHomeAssistantClient`; pulls `/api/states` and `/api/services` → `HaData` |
| `CodeGenerationSettings.cs` | `OutputFile`, `OutputFolder`, `Namespace`, `GenerateOneFilePerEntity`, `UseAttributeBaseClasses` (experimental) |
| `DependencyValidator.cs` | Validates required inputs/deps before generating |

### Metadata — `MetaData/`

- `EntityMetaData/EntityMetaDataGenerator.cs` — analyzes `HassState` list; groups by **(domain, isNumeric)**
  (numeric detected via `EntityIdHelper.NumericDomains` or presence of `unit_of_measurement`); builds
  `EntityDomainMetadata` with per‑entity ids/names and an attribute schema from `AttributeMetaDataGenerator`.
  De‑duplicates PascalCase C# names.
- `EntityMetaData/EntityDomainMetadata.cs` — per‑domain model; computes `EntityClassName`,
  `AttributesClassName`, `CoreInterfaceName` (e.g. `ILightEntityCore`).
- `EntityMetaDataMerger` — merges current HA state with previously generated metadata so manual
  attribute customizations survive regeneration.
- `ServiceMetaDataParser` — parses HA services metadata into domain/service models.

### Code generation — `CodeGeneration/`

| Generator | Emits |
|-----------|-------|
| `Generator.cs` (`GenerateTypes`) | Top‑level fan‑out to the generators below |
| `EntitiesGenerator.cs` | `IEntities` + root `Entities` class; per‑domain (`LightEntities`) and per‑entity (`LightEntity : Entity<…>` or `NumericEntity<…>`) classes; attribute records |
| `ServicesGenerator.cs` | `IServices` + root `Services`; per‑domain service classes; request records (e.g. `LightTurnOnRequest`) with `[JsonPropertyName]` |
| `ExtensionMethodsGenerator.cs` | Convenience methods on entities (e.g. `light.TurnOn()` → `CallService(...)`) |
| `EntityFactoryGenerator.cs` | `EntityFactory` to instantiate the correct typed entity |
| `HelpersGenerator.cs` | Helper classes/enums |
| `AttributeTypeGenerator` / `AttributeMetaDataGenerator` | Per‑entity attribute record types |
| `SyntaxFactoryHelper` | Roslyn `SyntaxFactory` builder utilities |

## Why two‑phase (metadata → generation)?

Separating **metadata extraction** from **emission** lets the tool (a) merge with prior runs to keep
attribute typing stable, and (b) keep the Roslyn‑heavy emission logic independent of how HA happens to
report data today. Output is deterministic and diff‑friendly.

## Design patterns

Pipeline / staged transformation · Roslyn `SyntaxFactory` code emission · metadata merge for
idempotent regeneration · template‑method style generator fan‑out.

**Tests:** `src/HassModel/NetDaemon.HassModel.Tests/CodeGenerator/` — includes `TestFiles/RawVersions`
and `TestFiles/SubstitutedVersions` fixture projects used to verify generated output.
