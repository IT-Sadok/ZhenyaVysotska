namespace BookingWeb.Domain.Entities;

public enum ImportJobStatus
{
    Pending,
    Running,
    Completed,
    CompletedWithErrors,
    Failed,
    Cancelled
}