namespace HabitManager.DataModels;

public sealed record MobileChangeRequest(
    Guid OperationId,
    Guid HabitId,
    string Operation,
    string PayloadJson);