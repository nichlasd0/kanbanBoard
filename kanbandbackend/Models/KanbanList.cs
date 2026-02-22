namespace KanbanBackend.Models
{
    public class KanbanList
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public double Order { get; set; }
        public int BoardId { get; set; }
        public Board Board { get; set; } = null!;
        public bool IsArchived { get; set; }

        public ICollection<Card> Cards { get; set; } = [];
    }
}
