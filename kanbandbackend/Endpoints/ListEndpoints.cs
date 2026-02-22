using KanbanBackend.Data;
using KanbanBackend.DTOs;
using KanbanBackend.Models;
using KanbanBackend.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace KanbanBackend.Endpoints
{
    // Endpoints/ListEndpoints.cs
    public static class ListEndpoints
    {
        public static void MapListEndpoints(this WebApplication app)
        {
            var boardGroup = app.MapGroup("/api/boards/{boardId}/lists").RequireAuthorization();
            boardGroup.MapGet("/", GetLists);
            boardGroup.MapPost("/", CreateList);

            var listGroup = app.MapGroup("/api/lists").RequireAuthorization();
            listGroup.MapPut("/{listId}", UpdateList);
            listGroup.MapDelete("/{listId}", DeleteList);
            listGroup.MapPatch("/{listId}/order", UpdateListOrder);
        }

        private static async Task<IResult> GetLists(
            int boardId,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var hasAccess = await db.Boards.AnyAsync(b =>
                b.Id == boardId && !b.IsArchived &&
                (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

            if (!hasAccess) return Results.Forbid();

            var lists = await db.Lists
                .Where(l => l.BoardId == boardId && !l.IsArchived)
                .OrderBy(l => l.Order)
                .Select(l => new ListResponse(
                    l.Id,
                    l.Title,
                    l.Order,
                    l.BoardId,
                    l.Cards
                        .Where(c => !c.IsArchived)
                        .OrderBy(c => c.Order)
                        .Select(c => new CardResponse(
                            c.Id,
                            c.Title,
                            c.Description,
                            c.Label,
                            c.DueDate,
                            c.Order,
                            c.ListId,
                            c.AssignedUserId,
                            c.AssignedUser != null ? c.AssignedUser.DisplayName : null,
                            c.CreatedAt
                        ))
                ))
                .ToListAsync();

            return Results.Ok(lists);
        }

        private static async Task<IResult> CreateList(
            int boardId,
            CreateListRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var board = await db.Boards.FirstOrDefaultAsync(b =>
                b.Id == boardId && !b.IsArchived &&
                (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

            if (board is null) return Results.NotFound();

            // Place new list at the end
            var maxOrder = await db.Lists
                .Where(l => l.BoardId == boardId)
                .MaxAsync(l => (double?)l.Order) ?? 0;

            var list = new KanbanList
            {
                Title = request.Title,
                BoardId = boardId,
                Order = maxOrder + 1000
            };

            db.Lists.Add(list);
            await db.SaveChangesAsync();

            var response = new ListResponse(list.Id, list.Title, list.Order, list.BoardId, []);

            await notifier.ListCreated(boardId, response);
            return Results.Created($"/api/lists/{list.Id}", response);
        }

        private static async Task<IResult> UpdateList(
            int listId,
            UpdateListRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var list = await db.Lists
                .Include(l => l.Board)
                .FirstOrDefaultAsync(l => l.Id == listId && !l.IsArchived);

            if (list is null) return Results.NotFound();

            var hasAccess = list.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == list.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            list.Title = request.Title;
            await db.SaveChangesAsync();

            var response = new ListResponse(list.Id, list.Title, list.Order, list.BoardId, []);
            await notifier.ListUpdated(list.BoardId, response);

            return Results.Ok(response);
        }

        private static async Task<IResult> UpdateListOrder(
            int listId,
            UpdateListOrderRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var list = await db.Lists
                .Include(l => l.Board)
                .FirstOrDefaultAsync(l => l.Id == listId && !l.IsArchived);

            if (list is null) return Results.NotFound();

            var hasAccess = list.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == list.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            list.Order = request.Order;
            await db.SaveChangesAsync();

            await notifier.ListUpdated(list.BoardId, new ListResponse(list.Id, list.Title, list.Order, list.BoardId, []));

            return Results.NoContent();
        }

        private static async Task<IResult> DeleteList(
            int listId,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var list = await db.Lists
                .Include(l => l.Board)
                .FirstOrDefaultAsync(l => l.Id == listId && !l.IsArchived);

            if (list is null) return Results.NotFound();

            // Only board owner can delete lists
            if (list.Board.OwnerId != userId) return Results.Forbid();

            list.IsArchived = true;
            await db.SaveChangesAsync();

            await notifier.ListDeleted(list.BoardId, list.Id);

            return Results.NoContent();
        }
    }
}
