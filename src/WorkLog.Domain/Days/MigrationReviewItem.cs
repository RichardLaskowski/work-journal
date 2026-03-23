using WorkLog.Domain.Tasks;

namespace WorkLog.Domain.Days;

public sealed record MigrationReviewItem(WorkTask Task, CarryForwardDecision Decision);