namespace KanbanBackend.DTOs
{
    public record CreateListRequest(string Title);
    public record UpdateListRequest(string Title);
    public record UpdateListOrderRequest(double Order);

    public record ListResponse(
        int Id,
        string Title,
        double Order,
        int BoardId,
        IEnumerable<CardResponse> Cards
    );
}
