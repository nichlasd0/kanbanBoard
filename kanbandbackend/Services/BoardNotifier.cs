using KanbanBackend.DTOs;
using KanbanBackend.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace KanbanBackend.Services
{
    public class BoardNotifier
    {
        private readonly IHubContext<BoardHub> _hub;

        public BoardNotifier(IHubContext<BoardHub> hub)
        {
            _hub = hub;
        }

        public Task CardCreated(int boardId, CardResponse card) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("CardCreated", card);

        public Task CardUpdated(int boardId, CardResponse card) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("CardUpdated", card);

        public Task CardMoved(int boardId, int cardId, int newListId, double newOrder) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("CardMoved", new { cardId, newListId, newOrder });

        public Task CardDeleted(int boardId, int cardId) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("CardDeleted", cardId);

        public Task ListCreated(int boardId, ListResponse list) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("ListCreated", list);

        public Task ListUpdated(int boardId, ListResponse list) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("ListUpdated", list);

        public Task ListDeleted(int boardId, int listId) =>
            _hub.Clients.Group($"board-{boardId}").SendAsync("ListDeleted", listId);
    }
}
