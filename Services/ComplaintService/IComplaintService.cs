using AddisEats.Api.Ai;
using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services.ComplaintService;

public interface IComplaintService
{
    Result<Complaint> Add(int orderId, string text);
    Result<Complaint> GetById(int id);
    void ApplyClassification(int id, Classification classification, string queue, bool needsReview);
}