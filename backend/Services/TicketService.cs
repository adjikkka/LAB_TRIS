using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Dtos;
using backend.Models;

namespace backend.Services;

public sealed class TicketService : ITicketService
{
    private readonly AppDbContext _db;
    public TicketService(AppDbContext db) => _db = db;

    public async Task<ServiceResult<IReadOnlyList<TicketResponse>>> GetTicketsAsync(int userId, string role, CancellationToken cancellationToken = default)
    {
        var query = _db.Tickets.Include(t => t.Room).Include(t => t.Assignee).AsQueryable();
        if (!TicketRoles.IsCommandant(role)) query = query.Where(t => t.AssigneeUserId == userId);
        var tickets = await query.OrderByDescending(t => t.CreatedAt).ToListAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<TicketResponse>>.Ok(tickets.Select(MapToResponse).ToList());
    }

    public async Task<ServiceResult<TicketResponse>> GetTicketAsync(int id, int userId, string role, CancellationToken cancellationToken = default)
    {
        var ticket = await _db.Tickets.Include(t => t.Room).Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null) return ServiceResult<TicketResponse>.Fail(404, "Обращение не найдено");
        if (!TicketRoles.IsCommandant(role) && ticket.AssigneeUserId != userId)
            return ServiceResult<TicketResponse>.Fail(403, "Доступ к чужому обращению запрещён");
        return ServiceResult<TicketResponse>.Ok(MapToResponse(ticket));
    }

    public async Task<ServiceResult<TicketResponse>> CreateAsync(CreateTicketRequest request, int createdByUserId, CancellationToken cancellationToken = default)
    {
        var title = request.Title.Trim();
        var description = request.Description.Trim();
        if (title.Length < 5 || title.Length > 80) return ServiceResult<TicketResponse>.Fail(400, "Тема: от 5 до 80 символов");
        if (description.Length < 10 || description.Length > 500) return ServiceResult<TicketResponse>.Fail(400, "Описание: от 10 до 500 символов");

        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken);
        if (room is null) return ServiceResult<TicketResponse>.Fail(400, "Комната не найдена в справочнике");

        var assignee = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.AssigneeUserId, cancellationToken);
        if (assignee is null || !TicketRoles.IsExecutor(assignee.Role))
            return ServiceResult<TicketResponse>.Fail(400, "Выберите сантехника или электрика");

        var ticket = new Ticket
        {
            Number = await NextNumberAsync(cancellationToken),
            Title = title,
            Description = description,
            Status = TicketStatuses.New,
            RoomId = room.Id,
            Room = room,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            AssigneeUserId = assignee.Id,
            Assignee = assignee
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<TicketResponse>.Ok(MapToResponse(ticket));
    }

    public async Task<ServiceResult<TicketResponse>> AssignAsync(int id, AssignTicketRequest request, int userId, string role, CancellationToken cancellationToken = default)
    {
        if (!TicketRoles.IsCommandant(role)) return ServiceResult<TicketResponse>.Fail(403, "Назначать исполнителя может только комендант");
        var ticket = await _db.Tickets.Include(t => t.Room).Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null) return ServiceResult<TicketResponse>.Fail(404, "Обращение не найдено");
        if (ticket.Status != TicketStatuses.New) return ServiceResult<TicketResponse>.Fail(409, "Назначить исполнителя можно только для новой заявки");
        var assignee = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.AssigneeUserId, cancellationToken);
        if (assignee is null || !TicketRoles.IsExecutor(assignee.Role))
            return ServiceResult<TicketResponse>.Fail(400, "Исполнитель должен быть сантехником или электриком");
        ticket.AssigneeUserId = assignee.Id;
        ticket.Assignee = assignee;
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<TicketResponse>.Ok(MapToResponse(ticket));
    }

    public async Task<ServiceResult<TicketResponse>> ChangeStatusAsync(int id, UpdateTicketStatusRequest request, int userId, string role, CancellationToken cancellationToken = default)
    {
        var ticket = await _db.Tickets.Include(t => t.Room).Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null) return ServiceResult<TicketResponse>.Fail(404, "Обращение не найдено");
        var newStatus = request.Status.Trim();
        if (!TicketStatuses.All.Contains(newStatus))
            return ServiceResult<TicketResponse>.Fail(400, $"Статус должен быть одним из: {string.Join(", ", TicketStatuses.All)}");

        if (TicketRoles.IsCommandant(role))
        {
            if (newStatus != TicketStatuses.Cancelled) return ServiceResult<TicketResponse>.Fail(403, "Комендант может только отменить новую заявку");
            if (ticket.Status != TicketStatuses.New) return ServiceResult<TicketResponse>.Fail(409, "Отменить можно только новую заявку");
        }
        else
        {
            if (ticket.AssigneeUserId != userId) return ServiceResult<TicketResponse>.Fail(403, "Можно менять статус только своей заявки");
            var allowed = (ticket.Status, newStatus) switch
            {
                (TicketStatuses.New, TicketStatuses.InProgress) => true,
                (TicketStatuses.InProgress, TicketStatuses.Closed) => true,
                _ => false
            };
            if (!allowed) return ServiceResult<TicketResponse>.Fail(409, $"Переход {ticket.Status} → {newStatus} не разрешён");
            if (newStatus == TicketStatuses.Closed)
            {
                var comment = request.CompletionComment?.Trim();
                if (!string.IsNullOrWhiteSpace(comment) && comment.Length > 500)
                    return ServiceResult<TicketResponse>.Fail(400, "Комментарий не должен превышать 500 символов");
                ticket.CompletionComment = string.IsNullOrWhiteSpace(comment) ? null : comment;
            }
        }
        ticket.Status = newStatus;
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<TicketResponse>.Ok(MapToResponse(ticket));
    }

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var year = DateTimeOffset.UtcNow.Year;
        var prefix = $"ОБР-{year}-";
        var numbers = await _db.Tickets.Where(t => t.Number.StartsWith(prefix)).Select(t => t.Number).ToListAsync(cancellationToken);
        var max = 0;
        foreach (var number in numbers)
            if (int.TryParse(number[prefix.Length..], out var sequence) && sequence > max) max = sequence;
        return $"{prefix}{(max + 1):D3}";
    }

    private static TicketResponse MapToResponse(Ticket ticket) => new()
    {
        Id = ticket.Id, Number = ticket.Number, Title = ticket.Title, Description = ticket.Description,
        Status = ticket.Status, RoomNumber = ticket.Room?.Name ?? string.Empty, CreatedAt = ticket.CreatedAt,
        CreatedByUserId = ticket.CreatedByUserId, AssigneeUserId = ticket.AssigneeUserId,
        AssigneeName = ticket.Assignee?.Name, CompletionComment = ticket.CompletionComment
    };
}