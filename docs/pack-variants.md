# Pack variants

A pack variant is a pack that inherits the architecture of another pack and adds parts and rules to it. A VSA variant inherits `VsaDefinition`, adds only, and keeps each decision of the base. The fixture `tests/Fixtures/PackVariant/` is the full example: the pack `Ecs` adds the module kind `EcsFeature`.

## When to write a variant

| Need | Form |
|---|---|
| Some rules about the code of one app | A definition project in the app, for example `src/engine/Definition/` |
| A new module kind, its bases and its rules | A pack variant in `App/Packs/<Name>/` |
| A part in each module of a base kind | A pack variant that overrides a define method |
| A different architecture, not VSA | A new definition that inherits `Definition<TKernel>`, with its own kernel (a block with no app: `Definition`, `tests/Fixtures/Architecture/LayeredApp`) |

## The pack and its two checks

```
PackVariant/                             app block: app class PackVariantApp, definition EcsDefinition
└─ App/                                  the App root
   ├─ PackVariantApp.cs                  public class PackVariantApp : App<EcsKernel>;
   ├─ Features/Inventory/                a feature module
   ├─ EcsFeatures/Combat/                an EcsFeature module
   │  └─ CombatModule.cs, Components/, Systems/
   └─ Packs/Ecs/                         pack block: check entry EcsDefinition, definition PackDefinition
      ├─ Definition/                     Ecs.Definition.csproj: EcsDefinition and its concept records
      ├─ Kernel/                         Ecs.Kernel.csproj: EcsKernel, and EcsSystem, the base of each system
      └─ Tests/                          Ecs.Tests: the tests of EcsDefinition
```

A pack variant is not a package, so the app keeps the default pack `Umpire.Vsa`. A variant has two projects. Its kernel is runtime code, and its architecture names that kernel:

```csharp
// Kernel/EcsKernel.cs: the app names it
public class EcsKernel : VsaKernel;

// Definition/EcsDefinition.cs: check-time only
public sealed class EcsDefinition : VsaDefinition<EcsKernel> { ... }
```

```mermaid
flowchart LR
    App["PackVariant.csproj"] -->|references| Kernel["Ecs.Kernel"]
    Definition["Ecs.Definition"] -->|references| Kernel
    App -.->|builds first| Definition
```

`EcsKernel` derives from `VsaKernel`, so the app class selects VSA, and the VSA analyzers run. The build files of the package `Umpire` add both links of the root project: the reference to each `App/Packs/<Name>/Kernel/*.csproj`, and the build of each `Definition/*.csproj`. A package restore does not see these links, so the build restores their projects itself. If the kernel has its own `PackageReference` items, add the reference to the kernel to the root project yourself, so that the restore of the root project gets these packages. The kernel of the variant is a project, because the definition names it and the definition builds before the app.

| Check | Block folder | Definition | Checks |
|---|---|---|---|
| App | `PackVariant/` | `EcsDefinition`, from the kernel `EcsKernel` | `App/`, `App/Features/`, `App/EcsFeatures/`. `App/Packs/Ecs/` is one part |
| Pack | `PackVariant/App/Packs/Ecs/` | `PackDefinition`, with `EcsDefinition` | `Definition/`, `Kernel/`, `Tests/` |

`VsaDefinition` marks `App/Packs/` with `AddBlockGroup<Pack>("Packs")`. So the app check binds each type of `App/Packs/<Name>/` to the part `Pack`, and the pack check checks its uses. The app class, the app host (`App/Host/`) and each feature and plugin module may use `Pack`. The app views (`Views/`) may not use `Pack`: a view uses only presenters. A pack place uses nothing in the app.

The build of the app also checks the pack block. Run only the pack check by hand:

```bash
dotnet umpire-engine.dll jobs build --project App/Packs/Ecs --bin <host output>
```

## The variant architecture

A variant overrides `Define` and `Rules`, and writes only its additions. It does not call the base: the engine calls each level of the chain, from the base down (`UMP010107`).

```csharp
public sealed class EcsDefinition : VsaDefinition<EcsKernel> {
    protected override void Define(Part root, Part kernel) {
        var ecs = root.AddGroup<EcsFeature>();
        ecs.Add<Components>();
        ecs.Add<Systems>().OfType<EcsSystem>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Systems>().Uses<Components>().And<Pack>();
        rules.For<EcsFeature>(Depth.Self).Uses<EcsFeature>(Access.Internal);
        rules.For<EcsFeature>().Has<Systems>().AtLeast(1);
    }
}
```

`EcsFeature` derives from the record `Module` (`Umpire.Kernels.Blocks`). The rule of `Module` also covers it: exactly one `Umpire.Kernels.Module` class at the top of each `EcsFeature` folder (`HasTypes`).

The concept records are in `Definition/`, next to the architecture:

```csharp
public record EcsFeature : Module {
    public override string Folder => "EcsFeatures";
}
public record Components : Layer;
public record Systems : Layer;
```

The host finds `CombatModule`, because it inherits `Module`. A new module kind needs no host change.

### What a new module kind gets from the base

| Base rule | Applies to `EcsFeature` |
|---|---|
| A rule that names a concept, for example `For<Domain>()` | Yes, if the kind has that part |
| A rule with `Under<Feature>()` or `InOther<Feature>()` | No. Write the rule again with `EcsFeature` |
| A rule with `Feature` as its subject, for example `For<Feature>().And<Plugin>().Uses<Pack>()` | No. `EcsDefinition` writes `Systems` uses `Pack` again |
| The closed boundary of a group | Yes: one `EcsFeature` does not use another `EcsFeature` |
| A rule on `Module`, the base of `EcsFeature` | Yes: a rule on a concept covers each derived concept |
| `For<Module>(Depth.Self).Uses<Kernel>()` | Yes, for the module class of the kind |

## Overlays and derived records

The body of each base group is in its record: `Feature.Define`, `Plugin.Define` and `Slice.Define`. The kernel body is in `VsaDefinition.Define`, on the `kernel` part. A variant adds a part to each placed block of a kind with an overlay:

```csharp
protected override void Define(Part root, Part kernel) {
    root.For<Feature>().Add<Systems>();
}
```

To stack the body of a block record on each found part, use `root.For<Feature>().ExtendedBy<TBlock>()` (see "Extend a base architecture" in `architecture-engine.md`).

A new kind can derive from a base record to get its body: `record EcsFeature : Feature`. Then the new group has the feature parts and adds its own in its `Define`. The rules that name `Feature` also cover it.

A variant does not remove or move a base part. `PackVariantTests` checks that the variant keeps each decision of `VsaDefinition`.

## Tests of the variant

A pack tests its variant in `App/Packs/<Name>/Tests/`, with `VsaArchitectureTest<TDefinition>`. The test project is nested, so the root project of the app does not compile it.

```csharp
public sealed class EcsArchitectureTests : VsaArchitectureTest<EcsDefinition> {
    [Test]
    public void A_system_uses_the_components_of_its_own_module() {
        var system = At<DamageSystem>("App/EcsFeatures/Combat/Systems");

        Assert.That(MayUse(system, At("App/EcsFeatures/Combat/Components")).Permission, Is.EqualTo(Permission.Allow));
        Assert.That(MayUse(system, At("App/EcsFeatures/Loot/Components")).Permission, Is.EqualTo(Permission.Deny));
    }
}
```

See "Tests of a definition" in `architecture-engine.md`.

## The `using` steps

The concept records have the names of folders, so a name can resolve to a namespace or to a framework class. Use the next step only if the step before it is not enough (see "`using` placement" in `architecture-engine.md`):

1. Put the `using` directives inside the namespace.
2. If the file is inside the namespace of the concept records, put some `using` directives outside the namespace.
3. Add an alias inside the namespace.

In the fixture, step 1 is enough. `EcsDefinition` is in `PackVariant.Packs.Ecs.Definition`, and the `using` inside the namespace wins over the sibling namespace `PackVariant.Packs.Ecs.Kernel`:

```csharp
namespace PackVariant.Packs.Ecs.Definition;

using PackVariant.Packs.Ecs.Kernel;
using PackVariant.Packs.Ecs.Kernel.Domain;
using Umpire.Architecture;
using Umpire.Kernels.Blocks;
using Umpire.Vsa.Definition;
```

| Clash | Step |
|---|---|
| `Kernel` is the record `Umpire.Architecture.Blocks.Kernel` and a folder of the pack | 1 |
| `App` is the record and the namespace `<App>.App` | 1 |
| `Module` is the record `Umpire.Kernels.Blocks.Module` and the class `Umpire.Kernels.Module` | 3: `using Module = Umpire.Kernels.Blocks.Module;` |
| `Plugin` is the record and the class `Umpire.Vsa.Composition.Plugin` | 3: `using Plugin = Umpire.Vsa.Definition.Plugin;` |
| A variant in `Umpire.Vsa.Definition.*` | 2 |

Write each real type with its full name, for example `HasTypes<Umpire.Kernels.Module>()`. Then the file does not import its namespace.

## A plugin with its own folders

A plugin module has the layer folders of the framework. A type in another folder is unmapped: it has no part. The definition is in the architecture, not in the module, so the app architecture adds the folder:

| Case | Form |
|---|---|
| Each plugin can have the folder | Add the concept with `For<Plugin>().Add<T>()`, and write rules with `Under<Plugin>()` |
| Only some plugins have the folder | Add a new plugin kind with its own group folder, as `EcsFeature` |

```csharp
protected override void Define(Part root, Part kernel) {
    root.For<Plugin>().Add<Runners>();
}

protected override void Rules(RuleBook rules) {
    rules.For<Runners>().Under<Plugin>().Uses<Handlers.Commands>();
}
```

## `umpire add pack`

`umpire add pack <Name>` writes five files in `App/Packs/<Name>/`: the four files of the table and a `.umpireconfig`, because a facts file binds to the block of its nearest `.umpireconfig` (#610 proposes a binding with no `.umpireconfig`).

| File | Content |
|---|---|
| `Kernel/<Name>.Kernel.csproj` | `netstandard2.0`, so a root with each target can reference it |
| `Kernel/<Name>Kernel.cs` | `public class <Name>Kernel : VsaKernel;` |
| `Definition/<Name>.Definition.csproj` | `netstandard2.0`, and a reference to `../Kernel/<Name>.Kernel.csproj` |
| `Definition/<Name>Definition.cs` | `public class <Name>Definition : VsaDefinition<<Name>Kernel>;` |

Then do these steps:

1. Change the app class to `App<<Name>Kernel>`.
2. Add the concept records to `Definition/`.
3. Add the parts and the rules to `<Name>Definition`.
4. Put the bases of the new module kind in `Kernel/`.

## Non-goals

- No edit API that removes or moves a base part. Reason: a variant keeps each decision of its base.
- No rule methods for each group (`FeatureRules<TFeature>`). Reason: no use needs them before the composition review.
- No plugin with its own piece of definition. Reason: that is composition of packs, after 0.1.0.
