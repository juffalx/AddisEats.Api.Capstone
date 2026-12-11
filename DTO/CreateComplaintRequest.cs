using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.DTOs;

public class CreateComplaintRequest
{
    /// <example>My food was late by an hour.</example>
    [Required]
    [StringLength(1000, MinimumLength = 5)]
    public string Text { get; set; } = string.Empty;
}