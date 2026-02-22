using Microsoft.AspNetCore.Identity;

namespace KanbanBackend.Models
{
    public class User : IdentityUser
    {
        public string DisplayName { get; set; } = string.Empty;
        public ICollection<BoardMember> BoardMemberships { get; set; } = [];
        public ICollection<Card> AssignedCards { get; set; } = [];
    }
}
