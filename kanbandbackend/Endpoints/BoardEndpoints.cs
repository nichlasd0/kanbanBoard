using KanbanBackend.Data;
using KanbanBackend.Models;
using System.Security.Claims;
using KanbanBackend.DTOs;
using Microsoft.EntityFrameworkCore;

namespace KanbanBackend.Endpoints
{
    public static class BoardEndpoints
    {
        public static void MapBoardEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/boards").RequireAuthorization(); // 👈 applies to all in group

            group.MapGet("/", GetBoards);
            group.MapPost("/", CreateBoard);
            group.MapGet("/{id}", GetBoard);
            group.MapPut("/{id}", UpdateBoard);
            group.MapDelete("/{id}", ArchiveBoard);
        }

        private static async Task<IResult> GetBoards(
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var boards = await db.Boards
                .Where(b => b.OwnerId == userId && !b.IsArchived)
                .Select(b => new { b.Id, b.Title, b.Description })
                .ToListAsync();

            return Results.Ok(boards);
        }

        private static async Task<IResult> CreateBoard(
            CreateBoardRequest request,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var board = new Board
            {
                Title = request.Title,
                Description = request.Description,
                OwnerId = userId
            };

            db.Boards.Add(board);
            await db.SaveChangesAsync();

            return Results.Created($"/api/boards/{board.Id}", board);
        }

        private static async Task<IResult> GetBoard(
            int id,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var board = await db.Boards
                .Include(b => b.Lists.Where(l => !l.IsArchived))
                    .ThenInclude(l => l.Cards.Where(c => !c.IsArchived))
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsArchived);

            if (board is null) return Results.NotFound();

            // Make sure user is owner or member
            var isMember = board.OwnerId == userId ||
                           await db.BoardMembers.AnyAsync(bm => bm.BoardId == id && bm.UserId == userId);

            if (!isMember) return Results.Forbid();

            return Results.Ok(board);
        }

        private static async Task<IResult> UpdateBoard(
            int id,
            UpdateBoardRequest request,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == id && b.OwnerId == userId);
            if (board is null) return Results.NotFound();

            board.Title = request.Title ?? board.Title;
            board.Description = request.Description ?? board.Description;

            await db.SaveChangesAsync();
            return Results.Ok(board);
        }

        private static async Task<IResult> ArchiveBoard(
            int id,
            ClaimsPrincipal principal,
            AppDbContext db)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == id && b.OwnerId == userId);
            if (board is null) return Results.NotFound();

            board.IsArchived = true;
            await db.SaveChangesAsync();

            return Results.NoContent();
        }
    }
}
