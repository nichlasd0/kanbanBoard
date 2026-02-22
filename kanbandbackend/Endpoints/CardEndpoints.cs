using KanbanBackend.Data;
using KanbanBackend.DTOs;
using KanbanBackend.Models;
using KanbanBackend.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace KanbanBackend.Endpoints
{
    // Endpoints/CardEndpoints.cs
    public static class CardEndpoints
    {
        public static void MapCardEndpoints(this WebApplication app)
        {
            var listGroup = app.MapGroup("/api/boards/{boardId}/lists/{listId}/cards").RequireAuthorization();
            listGroup.MapGet("/", GetCards);

            var cardGroup = app.MapGroup("/api/cards").RequireAuthorization();
            cardGroup.MapPost("/", CreateCard);
            cardGroup.MapPut("/{cardId}", UpdateCard);
            cardGroup.MapDelete("/{cardId}", DeleteCard);
            cardGroup.MapPatch("/{cardId}/move", MoveCard);
        }

        private static async Task<IResult> GetCards(
            int boardId,
            int listId,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var hasAccess = await db.Boards.AnyAsync(b =>
                b.Id == boardId && !b.IsArchived &&
                (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

            if (!hasAccess) return Results.Forbid();

            var cards = await db.Cards
                .Include(c => c.AssignedUser)
                .Where(c => c.ListId == listId && !c.IsArchived)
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
                .ToListAsync();

            return Results.Ok(cards);
        }

        private static async Task<IResult> CreateCard(
            CreateCardRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var list = await db.Lists
                .Include(l => l.Board)
                .FirstOrDefaultAsync(l => l.Id == request.ListId && !l.IsArchived);

            if (list is null) return Results.NotFound();

            var hasAccess = list.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == list.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            // Place new card at the bottom of the list
            var maxOrder = await db.Cards
                .Where(c => c.ListId == request.ListId)
                .MaxAsync(c => (double?)c.Order) ?? 0;

            var card = new Card
            {
                Title = request.Title,
                Description = request.Description,
                Label = request.Label,
                DueDate = request.DueDate,
                AssignedUserId = request.AssignedUserId,
                ListId = request.ListId,
                Order = maxOrder + 1000
            };

            db.Cards.Add(card);
            await db.SaveChangesAsync();

            await db.Entry(card).Reference(c => c.AssignedUser).LoadAsync();

            var response = new CardResponse(
                card.Id, card.Title, card.Description, card.Label,
                card.DueDate, card.Order, card.ListId,
                card.AssignedUserId,
                card.AssignedUser?.DisplayName,
                card.CreatedAt);

            await notifier.CardCreated(list.BoardId, response);

            return Results.Created($"/api/cards/{card.Id}", response);
            
        }

        private static async Task<IResult> UpdateCard(
            int cardId,
            UpdateCardRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var card = await db.Cards
                .Include(c => c.List)
                    .ThenInclude(l => l.Board)
                .Include(c => c.AssignedUser)
                .FirstOrDefaultAsync(c => c.Id == cardId && !c.IsArchived);

            if (card is null) return Results.NotFound();

            var hasAccess = card.List.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == card.List.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            card.Title = request.Title ?? card.Title;
            card.Description = request.Description ?? card.Description;
            card.Label = request.Label ?? card.Label;
            card.DueDate = request.DueDate ?? card.DueDate;
            card.AssignedUserId = request.AssignedUserId ?? card.AssignedUserId;

            await db.SaveChangesAsync();

            await notifier.CardUpdated(card.List.BoardId, new CardResponse(
                card.Id, card.Title, card.Description, card.Label,
                card.DueDate, card.Order, card.ListId,
                card.AssignedUserId,
                card.AssignedUser?.DisplayName, 
                card.CreatedAt));

            return Results.Ok(new CardResponse(
                card.Id, card.Title, card.Description, card.Label,
                card.DueDate, card.Order, card.ListId,
                card.AssignedUserId,
                card.AssignedUser?.DisplayName,
                card.CreatedAt));
        }

        private static async Task<IResult> MoveCard(
            int cardId,
            MoveCardRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var card = await db.Cards
                .Include(c => c.List)
                    .ThenInclude(l => l.Board)
                .FirstOrDefaultAsync(c => c.Id == cardId && !c.IsArchived);

            if (card is null) return Results.NotFound();

            var hasAccess = card.List.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == card.List.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            // Verify the target list belongs to the same board
            var targetList = await db.Lists.FirstOrDefaultAsync(l =>
                l.Id == request.NewListId &&
                l.BoardId == card.List.BoardId &&
                !l.IsArchived);

            if (targetList is null) return Results.BadRequest("Target list not found on this board.");

            card.ListId = request.NewListId;
            card.Order = request.NewOrder;

            await db.SaveChangesAsync();

            await notifier.CardMoved(card.List.BoardId, card.Id, request.NewListId, request.NewOrder);

            return Results.NoContent();
        }

        private static async Task<IResult> DeleteCard(
            int cardId,
            ClaimsPrincipal principal,
            AppDbContext db,
            BoardNotifier notifier)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var card = await db.Cards
                .Include(c => c.List)
                    .ThenInclude(l => l.Board)
                .FirstOrDefaultAsync(c => c.Id == cardId && !c.IsArchived);

            if (card is null) return Results.NotFound();

            var hasAccess = card.List.Board.OwnerId == userId ||
                            await db.BoardMembers.AnyAsync(bm =>
                                bm.BoardId == card.List.BoardId && bm.UserId == userId);

            if (!hasAccess) return Results.Forbid();

            card.IsArchived = true;
            await db.SaveChangesAsync();

            await notifier.CardDeleted(card.List.BoardId, card.Id);

            return Results.NoContent();
        }
    }
}
