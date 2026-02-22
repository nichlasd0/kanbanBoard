namespace KanbanBackend.DTOs
{
    public record CreateBoardRequest(string Title, string? Description);
    public record UpdateBoardRequest(string? Title, string? Description);

    public record BoardSummaryResponse(
        int Id,
        string Title,
        string? Description,
        DateTime CreatedAt
    );

    public record BoardDetailResponse(
        int Id,
        string Title,
        string? Description,
        DateTime CreatedAt,
        IEnumerable<ListResponse> Lists
    );
}
