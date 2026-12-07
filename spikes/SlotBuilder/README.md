# Slot builder spike

A draft of a component builder with slots. It does not use the pipeline or other framework code. It has no validation.

```bash
dotnet run --project spikes/SlotBuilder
```

| File | Content |
|---|---|
| `Slots.cs` | The base: `Slot<TComponent>`, `ISlot<in TComponent>`, `SlotBuilder<TSelf, TResult>` |
| `Sentence.cs` | The built-in slots A, B and C, and their slot methods |
| `Notes.cs` | Slot D, which code outside the builder adds |
| `Program.cs` | Five call sites and their output |

| Slot | Order | Count | Default |
|---|---|---|---|
| A `GreetingSlot` | 100 | One | `Hello` |
| B `NameSlot` | 200 | Many | None |
| C `MarkSlot` | 300 | One | `!` |
| D `NoteSlot` | 250 | Many | None |

`Build()` makes a new result and applies the components of each slot in slot order. An empty slot applies its defaults. A slot with the count `One` keeps the last component.
