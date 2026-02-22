using KanbanBackend.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace KanbanBackend.Hubs
{
    public class BoardHub : Hub
    {
        private readonly AppDbContext _db;

        public BoardHub(AppDbContext db)
        {
            _db = db;
        }

        public override async Task OnConnectedAsync()
        {
            var boardId = Context.GetHttpContext()?.Request.Query["boardId"];
            if (string.IsNullOrEmpty(boardId))
            {
                Context.Abort();
                return;
            }

            var userId = Context.UserIdentifier;

            // Verify user has access to this board
            var hasAccess = await _db.Boards.AnyAsync(b =>
                b.Id == int.Parse(boardId!) && !b.IsArchived &&
                (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

            if (!hasAccess)
            {
                Context.Abort();
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"board-{boardId}");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var boardId = Context.GetHttpContext()?.Request.Query["boardId"];
            if (!string.IsNullOrEmpty(boardId))
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"board-{boardId}");

            await base.OnDisconnectedAsync(exception);
        }
    }
}
