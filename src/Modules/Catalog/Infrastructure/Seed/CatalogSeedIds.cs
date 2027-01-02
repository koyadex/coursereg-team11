namespace CourseReg.Modules.Catalog.Infrastructure.Seed;

// Định danh GUID cố định phục vụ seed dữ liệu mẫu idempotent cho module Catalog.
public static class CatalogSeedIds
{
    // Khớp định danh năm học và học kỳ của module Periods.
    public static readonly Guid SchoolYear20242025 = new("10000000-0000-0000-0000-000000002024");
    public static readonly Guid SchoolYear20252026 = new("10000000-0000-0000-0000-000000002025");
    public static readonly Guid Term20242025Hk2 = new("20000000-0000-0000-0000-000000002402");
    public static readonly Guid Term20252026Hk1 = new("20000000-0000-0000-0000-000000002501");

    // 3 Khoa
    public static readonly Guid FacultyCntt = new("40000000-0000-0000-0000-000000000001");
    public static readonly Guid FacultyToan = new("40000000-0000-0000-0000-000000000002");
    public static readonly Guid FacultyKt = new("40000000-0000-0000-0000-000000000003");

    // 4 Ngành
    public static readonly Guid MajorCnttKhdl = new("50000000-0000-0000-0000-000000000001");
    public static readonly Guid MajorCnttHttt = new("50000000-0000-0000-0000-000000000002");
    public static readonly Guid MajorToanUd = new("50000000-0000-0000-0000-000000000003");
    public static readonly Guid MajorKtsTmdt = new("50000000-0000-0000-0000-000000000004");

    // 3 Khóa
    public static readonly Guid CohortK23 = new("60000000-0000-0000-0000-000000000023");
    public static readonly Guid CohortK24 = new("60000000-0000-0000-0000-000000000024");
    public static readonly Guid CohortK25 = new("60000000-0000-0000-0000-000000000025");

    // Lô nạp L2
    public static readonly Guid ImportBatch2025Hk1 = new("70000000-0000-0000-0000-000000000001");

    // 6 Học phần
    public static readonly Guid CourseCs101 = new("80000000-0000-0000-0000-000000000101");
    public static readonly Guid CourseCs102 = new("80000000-0000-0000-0000-000000000102");
    public static readonly Guid CourseCs201 = new("80000000-0000-0000-0000-000000000201");
    public static readonly Guid CourseMa101 = new("80000000-0000-0000-0000-000000001101");
    public static readonly Guid CourseMa202 = new("80000000-0000-0000-0000-000000001202");
    public static readonly Guid CourseEc101 = new("80000000-0000-0000-0000-000000002101");

    // Offerings HK1 2025-2026
    public static readonly Guid OfferingCs101 = new("81000000-0000-0000-0000-000000000101");
    public static readonly Guid OfferingCs102 = new("81000000-0000-0000-0000-000000000102");
    public static readonly Guid OfferingCs201 = new("81000000-0000-0000-0000-000000000201");
    public static readonly Guid OfferingMa101 = new("81000000-0000-0000-0000-000000001101");
    public static readonly Guid OfferingMa202 = new("81000000-0000-0000-0000-000000001202");
    public static readonly Guid OfferingEc101 = new("81000000-0000-0000-0000-000000002101");

    // 8 Lớp học phần
    public static readonly Guid SectionCs10101 = new("82000000-0000-0000-0000-000000000101");
    public static readonly Guid SectionCs10102 = new("82000000-0000-0000-0000-000000000102");
    public static readonly Guid SectionCs10201 = new("82000000-0000-0000-0000-000000000201");
    public static readonly Guid SectionCs10202 = new("82000000-0000-0000-0000-000000000202");
    public static readonly Guid SectionCs20101 = new("82000000-0000-0000-0000-000000000301");
    public static readonly Guid SectionMa10101 = new("82000000-0000-0000-0000-000000000401");
    public static readonly Guid SectionMa20201 = new("82000000-0000-0000-0000-000000000501");
    public static readonly Guid SectionEc10101 = new("82000000-0000-0000-0000-000000000601");

    // Fee Rates
    public static readonly Guid FeeRate20242025 = new("83000000-0000-0000-0000-000000002024");
    public static readonly Guid FeeRate20252026 = new("83000000-0000-0000-0000-000000002025");

    // 12 Sinh viên giả (synthetic)
    public static readonly Guid Student01 = new("90000000-0000-0000-0000-000000000001");
    public static readonly Guid Student02 = new("90000000-0000-0000-0000-000000000002");
    public static readonly Guid Student03 = new("90000000-0000-0000-0000-000000000003");
    public static readonly Guid Student04 = new("90000000-0000-0000-0000-000000000004");
    public static readonly Guid Student05 = new("90000000-0000-0000-0000-000000000005");
    public static readonly Guid Student06 = new("90000000-0000-0000-0000-000000000006");
    public static readonly Guid Student07 = new("90000000-0000-0000-0000-000000000007");
    public static readonly Guid Student08 = new("90000000-0000-0000-0000-000000000008");
    public static readonly Guid Student09 = new("90000000-0000-0000-0000-000000000009");
    public static readonly Guid Student10 = new("90000000-0000-0000-0000-000000000010");
    public static readonly Guid Student11 = new("90000000-0000-0000-0000-000000000011");
    public static readonly Guid Student12 = new("90000000-0000-0000-0000-000000000012");

    // 4 Tài khoản Admin demo (1 SystemAdmin + 3 FacultyAdmin)
    public static readonly Guid AdminSystem = new("91000000-0000-0000-0000-000000000001");
    public static readonly Guid AdminFacultyCntt = new("91000000-0000-0000-0000-000000000002");
    public static readonly Guid AdminFacultyToan = new("91000000-0000-0000-0000-000000000003");
    public static readonly Guid AdminFacultyKt = new("91000000-0000-0000-0000-000000000004");
}
