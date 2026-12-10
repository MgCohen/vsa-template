namespace Answers.Slices.ListAll;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Requests;

sealed class ListAllHandler : RequestHandler<ListAllRequest, ListAllResponse> {
    public override Task<Result<ListAllResponse>> HandleAsync(IEnvelope<ListAllRequest> envelope) =>
        Task.FromResult<Result<ListAllResponse>>(new ListAllResponse(3));
}
