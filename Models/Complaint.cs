using AddisEats.Api.Ai;

namespace AddisEats.Api.Models;

public class Complaint
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }

    public ComplaintCategory? Category { get; set; }
    public double? Confidence { get; set; }

    public string Queue { get; set; } = QueueRouter.DefaultQueue;
    public bool NeedsReview { get; set; }
}