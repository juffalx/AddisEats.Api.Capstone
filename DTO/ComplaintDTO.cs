namespace AddisEats.Api.DTOs;

public record ComplaintDTO(
    int Id, int OrderId, string Text, DateTime CreatedUtc,
    string? Category, double? Confidence, string Queue, bool NeedsReview);