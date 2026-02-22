namespace KanbanBackend.Models
{
    public class BoardMember
    {
        public int BoardId { get; set; }
        public Board Board { get; set; } = null!;
        public string UserId { get; set; } =string.Empty;
        public User User { get; set; } = null!;
        public BoardRole Role { get; set; } = BoardRole.Member;

    }

    public enum BoardRole
    {
        Admin,
        Member
    }
}
