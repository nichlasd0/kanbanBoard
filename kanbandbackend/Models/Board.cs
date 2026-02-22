namespace KanbanBackend.Models
{
    public class Board
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty; 
        public string? Description { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public User Owner { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsArchived { get; set; }

        public ICollection<KanbanList> Lists { get; set; } = [];
        public ICollection<BoardMember> Members { get; set; } = [];

    }
}
