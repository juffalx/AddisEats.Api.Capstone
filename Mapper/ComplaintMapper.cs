using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Mappers;

public static class ComplaintMapper
{
    public static ComplaintDTO ToDTO(this Complaint c) => new(
        c.Id, c.OrderId, c.Text, c.CreatedUtc,
        c.Category?.ToString(), c.Confidence, c.Queue, c.NeedsReview);
}