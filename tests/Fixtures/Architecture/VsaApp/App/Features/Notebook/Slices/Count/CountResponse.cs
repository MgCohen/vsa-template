namespace VsaApp.Features.Notebook.Slices.Count;

using Umpire.Messages.Contracts;

public sealed record CountResponse(int Notes) : IResponse;
