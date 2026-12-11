using AddisEats.Api.Ai;
using AddisEats.Api.Services.ComplaintService;

namespace AddisEats.Api.Notifications;

public class ComplaintRaisedHandler : IEventHandler<ComplaintRaised>
{
    private readonly IComplaintService _complaints;
    private readonly IAiClient _ai;
    private readonly ILogger<ComplaintRaisedHandler> _logger;

    public ComplaintRaisedHandler(
        IComplaintService complaints, IAiClient ai, ILogger<ComplaintRaisedHandler> logger)
    {
        _complaints = complaints;
        _ai = ai;
        _logger = logger;
    }

    public async Task HandleAsync(ComplaintRaised e, CancellationToken ct)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = e.CorrelationId ?? "none",
            ["ComplaintId"] = e.ComplaintId
        });

        var found = _complaints.GetById(e.ComplaintId);
        if (!found.IsSuccess) return;

        var complaint = found.Value!;

        var result = await _ai.ClassifyComplaintAsync(complaint.Text, ct);

        if (!result.IsSuccess)
        {
            _logger.LogWarning("AI classification failed with {ErrorCode}; complaint stays in {Queue}",
                result.Error!.Code, complaint.Queue);
            return;
        }

        var suspicious = InjectionHeuristics.LooksLikeInjection(complaint.Text);
        var queue = QueueRouter.Route(result.Value!, suspicious);

        _complaints.ApplyClassification(complaint.Id, result.Value!, queue, needsReview: suspicious);

        _logger.LogInformation(
            "Complaint classified as {Category} ({Confidence}), routed to {Queue}, suspicious={Suspicious}",
            result.Value!.Category, result.Value.Confidence, queue, suspicious);
    }
}