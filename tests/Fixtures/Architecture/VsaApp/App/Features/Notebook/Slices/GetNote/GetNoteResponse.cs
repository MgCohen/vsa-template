namespace VsaApp.Features.Notebook.Slices.GetNote;

using Umpire.Messages.Contracts;
using VsaApp.Features.Notebook.Slices.Shared;

public sealed record GetNoteResponse(NoteTitle Title) : IResponse;
