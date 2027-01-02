namespace CourseReg.Modules.Catalog.Domain;

// Mã lỗi nghiệp vụ ổn định của module Catalog (dữ liệu L2 chỉ đọc).
public static class CatalogErrorCodes
{
    public const string InvalidIdentifier = "Catalog.InvalidIdentifier";
    public const string InvalidCode = "Catalog.InvalidCode";
    public const string InvalidName = "Catalog.InvalidName";
    public const string InvalidCredits = "Catalog.InvalidCredits";
    public const string InvalidMoney = "Catalog.InvalidMoney";
    public const string InvalidScheduleSlot = "Catalog.InvalidScheduleSlot";
    public const string InvalidCapacity = "Catalog.InvalidCapacity";
    public const string InvalidEntryYear = "Catalog.InvalidEntryYear";
    public const string InvalidScope = "Catalog.InvalidScope";
    public const string SelfPrerequisite = "Catalog.SelfPrerequisite";
    public const string PrerequisiteCycle = "Catalog.PrerequisiteCycle";
    public const string InvalidBatchTransition = "Catalog.InvalidBatchTransition";
    public const string InvalidChecksum = "Catalog.InvalidChecksum";
}
