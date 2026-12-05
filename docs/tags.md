# Tags

A tag is a record type. The type of the tag is its key. The tag code is in `src/architecture/Tags/`, in the namespace `Umpire.Architecture`.

## Types

| Type | Use |
|---|---|
| `ITag` | The base of all tags. A `TagSet<T>` takes only an `ITag` |
| `Tag` | The base record of all tag types. `&` of two tags gives a `TagSet<Tag>` |
| `Tag<TFamily>` | The base record of a family. `&` of two members gives a `TagSet<TFamily>` |
| `TagSet<T>` | A set of tags that can change |
| `TagSetOptions<T>` | The options of a set |
| `TagError` | One error of `Validate()` |
| `IReadOnlyTagSet<out T>` | The reads of a set. A reader takes this interface |

## Declare tags

```csharp
public abstract record TypeTag : Tag<TypeTag>;          // a family
public abstract record PartTag : Tag<PartTag>;          // a family
public abstract record UseTag : PartTag {                // a nested family
    public static TagSet<UseTag> operator &(UseTag a, UseTag b) => new TagSet<UseTag>().Add(a).Add(b);
}

public sealed record Sealed : TypeTag;                   // a flag
public abstract record Feature : TypeTag;                // a key with value types
public sealed record Billing : Feature;
public abstract record Gate : UseTag {                   // a key with value instances
    public static Gate Open { get; } = new OpenValue();
    private sealed record OpenValue : Gate;
}
public abstract record Reach : UseTag {                  // a key with value instances
    public static Reach Self { get; } = new SelfValue();
    public static Reach WithChildren { get; } = new WithChildrenValue();
    private sealed record SelfValue : Reach;
    private sealed record WithChildrenValue : Reach;
}
public sealed record Mutable(IReadOnlyList<string> Members) : TypeTag;   // a tag with data
```

A nested family declares its own `&`. Else `&` of two members gives a set of the parent family.

## Make and read a set

```csharp
TagSet<TypeTag> tags = new Sealed() & new Billing();
tags &= new Mutable(["Names"]);                          // & gives a new set
tags.Add(new Billing());                                 // Add changes the set
tags.Remove<Feature>();                                  // removes all values of the key

tags.Has<Sealed>();                                      // a tag type
tags.Has<Feature>();                                     // any value of the key
tags.Has(Gate.Open);                                     // a value
tags.All<Feature>();                                     // all values of the key
tags.Find<Mutable>();                                    // the first, or null

IReadOnlyTagSet<TypeTag> copy = tags.ToReadOnly();       // a copy that does not change
IReadOnlyTagSet<PartTag> parts = new TagSet<UseTag>();   // the interface is covariant
var typed = (TagSet<TypeTag>)(new Sealed() & (Tag)new Billing());   // throws on a tag of another family
```

| Rule | Value |
|---|---|
| Equal tags | Records compare by value. A set holds an equal tag one time |
| Order | A set keeps the order of the adds |
| Two values of one key | A normal set, if the options of the set do not say other |

## Options of a set

The options of a set give its cardinality and its closed lists. A tag has no options: one tag can be in sets with different options.

```csharp
static readonly TagSetOptions<UseTag> UseOptions = new TagSetOptions<UseTag>().One<Reach>();

var tags = new TagSet<UseTag>(UseOptions, Reach.Self & Reach.WithChildren);
tags.Validate();                                         // duplicate: Reach (Self, WithChildren)

var closed = new TagSetOptions<UseTag>().Only(Gate.Open);              // Gate.Open is the only gate value
```

| Option | Effect |
|---|---|
| `One<TKey>()` | One value of the key. `Validate()` gives a `Duplicate` error for two values |
| `Only<TKey>(values)` | A closed list. `Validate()` gives a `NotAllowed` error for a value of the key out of the list |
| `OnConflict = TagConflict.Error` | The default. `Add` keeps each value, and `Validate()` gives the error |
| `OnConflict = TagConflict.Replace` | `Add` of a value of a `One` key removes the other values of the key |

`Validate()` gives all errors of the set. Each `TagError` has the `Kind`, the `Key` and the `Tags`. The `&` operator keeps the options of the set.

## Unity

The tag forms compile with C# 9, the C# version of Unity. A tag with data (a positional record) needs `System.Runtime.CompilerServices.IsExternalInit` in the Unity code. Flags, keys and families do not need it. The test is `UnityTagTests` in `tests/Architecture.Tests/Tags/`.
