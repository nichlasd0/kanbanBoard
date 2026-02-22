namespace KanbanBackend.DTOs
{
    public record CreateCardRequest(
    int ListId,
    string Title,
    string? Description,
    string? Label,
    DateTime? DueDate,
    string? AssignedUserId
);

    public record UpdateCardRequest(
        string? Title,
        string? Description,
        string? Label,
        DateTime? DueDate,
        string? AssignedUserId
    );

    public record MoveCardRequest(
        int NewListId,
        double NewOrder
    );

    public record CardResponse(
        int Id,
        string Title,
        string? Description,
        string? Label,
        DateTime? DueDate,
        double Order,
        int ListId,
        string? AssignedUserId,
        string? AssignedUserDisplayName,
        DateTime CreatedAt
    );
}
