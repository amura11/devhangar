using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public static class OperationDtoExtensions
{
    public static OperationDto ToDto(this Operation operation)
    {
        return new OperationDto(
            operation.Id,
            operation.WorkspaceId,
            operation.Kind,
            operation.State,
            operation.QueuedAt,
            operation.StartedAt,
            operation.FinishedAt,
            operation.Summary);
    }
}
