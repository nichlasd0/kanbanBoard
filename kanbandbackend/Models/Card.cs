namespace KanbanBackend.Models
{
    public class Card
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public double Order { get; set; } 
        public string? Label { get; set; }
        public DateTime? DueDate { get; set; }
        public int ListId { get; set; }
        public KanbanList List { get; set; } = null!;
        public string? AssignedUserId { get; set; }
        public User? AssignedUser { get; set; }
        public bool IsArchived { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
