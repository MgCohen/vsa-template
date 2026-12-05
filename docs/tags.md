# Tags

A tag is a record type. The type of the tag is its key. The tag code is in `src/architecture/Tags/`, in the namespace `Umpire.Architecture`.

## Types

| Type | Use |
|---|---|
| `ITag` | The base of all tags. A `TagSet<T>` takes only an `ITag` |
| `Tag` | The base record of all tag types. `&` of two tags gives a `TagSet<Tag>` |
| `Tag<TFamily>` | The base record of a family. `&` of two members gives a `TagSet<TFamily>` |
| `TagSet<T>` | A set of tags that can change |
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
| Two values of one key | A normal set |

## Unity

The tag forms compile with C# 9, the C# version of Unity. A tag with data (a positional record) needs `System.Runtime.CompilerServices.IsExternalInit` in the Unity code. Flags, keys and families do not need it. The test is `UnityTagTests` in `tests/Architecture.Tests/Tags/`.
