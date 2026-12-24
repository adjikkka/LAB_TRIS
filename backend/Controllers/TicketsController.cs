using backend.Auth;
using backend.Data;
using backend.Dtos;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketService _tickets;
    private readonly AppDbContext _db;

    public TicketsController(ITicketService tickets, AppDbContext db)
    {
        _tickets = tickets;
        _db = db;
    }

    [HttpGet("lookups")]
    [Authorize(Roles = TicketRoles.Commandant)]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken)
    {
        var rooms = await _db.Rooms.AsNoTracking().OrderBy(r => r.Name)
            .Select(r => new { id = r.Id, name = r.Name }).ToListAsync(cancellationToken);
        var executors = await _db.Users.AsNoTracking()
            .Where(u => u.Role == TicketRoles.Plumber || u.Role == TicketRoles.Electrician)
            .OrderBy(u => u.Role).ThenBy(u => u.Name)
            .Select(u => new { id = u.Id, name = u.Name, role = u.Role }).ToListAsync(cancellationToken);
        return Ok(new { rooms, executors });
    }

    [HttpPost]
    [Authorize(Roles = TicketRoles.Commandant)]
    public async Task<ActionResult<TicketResponse>> Create(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _tickets.CreateAsync(request, User.GetUserId(), cancellationToken);
        if (!result.Success) return Problem(statusCode: result.StatusCode!.Value, title: result.Error);
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketResponse>>> GetAll(
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await _tickets.GetTicketsAsync(
            User.GetUserId(), User.GetUserRole(), status, cancellationToken);
        if (!result.Success)
            return Problem(statusCode: result.StatusCode!.Value, title: result.Error);
        return Ok(result.Value);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _tickets.GetTicketAsync(id, User.GetUserId(), User.GetUserRole(), cancellationToken);
        if (!result.Success) return Problem(statusCode: result.StatusCode!.Value, title: result.Error);
        return Ok(result.Value);
    }

    [HttpPatch("{id:int}/assignee")]
    [Authorize(Roles = TicketRoles.Commandant)]
    public async Task<ActionResult<TicketResponse>> Assign(int id, AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _tickets.AssignAsync(id, request, User.GetUserId(), User.GetUserRole(), cancellationToken);
        if (!result.Success) return Problem(statusCode: result.StatusCode!.Value, title: result.Error);
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = TicketRoles.Commandant)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null) return NotFound(new { title = "Обращение не найдено" });

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TicketResponse>> ChangeStatus(int id, UpdateTicketStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await _tickets.ChangeStatusAsync(id, request, User.GetUserId(), User.GetUserRole(), cancellationToken);
        if (!result.Success) return Problem(statusCode: result.StatusCode!.Value, title: result.Error);
        return Ok(result.Value);
    }
}
