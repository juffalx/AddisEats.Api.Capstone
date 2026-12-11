namespace AddisEats.Api.Ai;

public static class QueueRouter
{
    public const string DefaultQueue = "General";
    private const double MinConfidence = 0.5;

    public static string Route(Classification c, bool suspicious)
    {
        if (suspicious || c.Confidence < MinConfidence)
            return DefaultQueue;

        return c.Category switch
        {
            ComplaintCategory.Late => "Delivery",
            ComplaintCategory.MissingItem => "Orders",
            ComplaintCategory.FoodQuality => "Quality",
            ComplaintCategory.Payment => "Billing",
            ComplaintCategory.Courier => "Couriers",
            _ => DefaultQueue
        };
    }
}