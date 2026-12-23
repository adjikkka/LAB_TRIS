namespace backend.Models;

public sealed class Ticket
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = TicketStatuses.New;
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public int? AssigneeUserId { get; set; }
    public User? Assignee { get; set; }
    public string? CompletionComment { get; set; }
}