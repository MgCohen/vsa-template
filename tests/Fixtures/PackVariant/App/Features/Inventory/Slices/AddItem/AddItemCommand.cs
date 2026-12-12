namespace PackVariant.Features.Inventory.Slices.AddItem;

using Umpire.Messages.Contracts;

public sealed record AddItemCommand(string Name) : ICommand<AddItemResult>;
