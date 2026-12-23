using System.ComponentModel.DataAnnotations;

namespace backend.Dtos;

public sealed class UpdateTicketStatusRequest
{
    [Required(ErrorMessage = "Статус обязателен")]
    public string Status { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Комментарий не должен превышать 500 символов")]
    public string? CompletionComment { get; set; }
}