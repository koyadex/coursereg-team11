using CourseReg.Contracts.Common;

namespace CourseReg.Modules.Catalog.Infrastructure.Seed;

// Hồ sơ Sinh viên mẫu (synthetic) dùng để đồng bộ dữ liệu passed_course với module Identity (Mảng 1).
public sealed record SeedStudentProfile(
    Guid StudentId,
    string StudentCode,
    string FullName,
    Guid FacultyId,
    Guid MajorId,
    Guid CohortId);

// Hồ sơ Admin mẫu (synthetic); mật khẩu/hash Argon2id do module Identity (Mảng 1) quản lý qua biến môi trường.
public sealed record SeedAdminProfile(
    Guid AdminId,
    string LoginId,
    string FullName,
    ActorRole Role,
    Guid? FacultyId);

// Danh sách tài khoản mẫu cố định (>= 10 Sinh viên + Admin demo), tuyệt đối không chứa secret hay mật khẩu plaintext.
public static class DemoAccountsManifest
{
    public static IReadOnlyList<SeedStudentProfile> Students { get; } =
    [
        new(CatalogSeedIds.Student01, "SV2024001", "Nguyễn Minh An", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttKhdl, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student02, "SV2024002", "Trần Thảo Vy", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttKhdl, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student03, "SV2024003", "Lê Quốc Bảo", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttHttt, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student04, "SV2024004", "Phạm Ngọc Hân", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttHttt, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student05, "SV2023005", "Hoàng Gia Huy", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttKhdl, CatalogSeedIds.CohortK23),
        new(CatalogSeedIds.Student06, "SV2025006", "Võ Khánh Linh", CatalogSeedIds.FacultyCntt, CatalogSeedIds.MajorCnttKhdl, CatalogSeedIds.CohortK25),
        new(CatalogSeedIds.Student07, "SV2024007", "Đặng Đức Thịnh", CatalogSeedIds.FacultyToan, CatalogSeedIds.MajorToanUd, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student08, "SV2024008", "Bùi Phương Anh", CatalogSeedIds.FacultyToan, CatalogSeedIds.MajorToanUd, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student09, "SV2024009", "Đỗ Tuấn Kiệt", CatalogSeedIds.FacultyToan, CatalogSeedIds.MajorToanUd, CatalogSeedIds.CohortK24),
        new(CatalogSeedIds.Student10, "SV2025010", "Ngô Mỹ Duyên", CatalogSeedIds.FacultyKt, CatalogSeedIds.MajorKtsTmdt, CatalogSeedIds.CohortK25),
        new(CatalogSeedIds.Student11, "SV2025011", "Dương Quang Vinh", CatalogSeedIds.FacultyKt, CatalogSeedIds.MajorKtsTmdt, CatalogSeedIds.CohortK25),
        new(CatalogSeedIds.Student12, "SV2024012", "Lý Nhật Nam", CatalogSeedIds.FacultyKt, CatalogSeedIds.MajorKtsTmdt, CatalogSeedIds.CohortK24)
    ];

    public static IReadOnlyList<SeedAdminProfile> Admins { get; } =
    [
        new(CatalogSeedIds.AdminSystem, "admin.system", "Quản trị Hệ thống", ActorRole.SystemAdmin, null),
        new(CatalogSeedIds.AdminFacultyCntt, "admin.cntt", "Giáo vụ Khoa CNTT", ActorRole.FacultyAdmin, CatalogSeedIds.FacultyCntt),
        new(CatalogSeedIds.AdminFacultyToan, "admin.toan", "Giáo vụ Khoa Toán–Tin", ActorRole.FacultyAdmin, CatalogSeedIds.FacultyToan),
        new(CatalogSeedIds.AdminFacultyKt, "admin.kt", "Giáo vụ Khoa Kinh tế Số", ActorRole.FacultyAdmin, CatalogSeedIds.FacultyKt)
    ];
}
