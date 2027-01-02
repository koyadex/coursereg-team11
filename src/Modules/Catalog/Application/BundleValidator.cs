using CourseReg.Contracts.Catalog;
using CourseReg.Modules.Catalog.Domain;
using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.Services;
using CourseReg.Modules.Catalog.Domain.ValueObjects;

namespace CourseReg.Modules.Catalog.Application;

// Kiểm duyệt toàn vẹn dữ liệu, liên kết tham chiếu, độ đủ và vòng lặp tiên quyết cho gói L2 trước khi kích hoạt.
public sealed class BundleValidator
{
    private readonly IPrerequisiteCycleValidator _cycleValidator;

    public BundleValidator(IPrerequisiteCycleValidator cycleValidator)
    {
        ArgumentNullException.ThrowIfNull(cycleValidator);
        _cycleValidator = cycleValidator;
    }

    public ValidationReport Validate(
        L2BundleDto bundle,
        IReadOnlyDictionary<string, Guid> existingFacultyIdsByCode,
        IReadOnlyDictionary<string, Guid> existingMajorIdsByCode,
        IReadOnlyDictionary<string, Guid> existingCourseIdsByCode,
        IReadOnlyList<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingPrerequisiteEdges)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(existingFacultyIdsByCode);
        ArgumentNullException.ThrowIfNull(existingMajorIdsByCode);
        ArgumentNullException.ThrowIfNull(existingCourseIdsByCode);
        ArgumentNullException.ThrowIfNull(existingPrerequisiteEdges);

        List<ValidationIssue> errors = [];
        Guid termId = bundle.TermId;
        string sourceVersion = bundle.SourceVersion?.Trim() ?? string.Empty;
        string checksum = NormalizeHex(bundle.ChecksumSha256);

        ValidateManifest(bundle, checksum, errors);

        HashSet<string> facultyCodes = new(existingFacultyIdsByCode.Keys, StringComparer.OrdinalIgnoreCase);
        ValidateFaculties(termId, bundle.Faculties, facultyCodes, errors);

        HashSet<string> majorCodes = new(existingMajorIdsByCode.Keys, StringComparer.OrdinalIgnoreCase);
        ValidateMajors(termId, bundle.Majors, facultyCodes, majorCodes, errors);

        ValidateCohorts(termId, bundle.Cohorts, errors);

        Dictionary<string, Guid> courseIdsByCode = new(existingCourseIdsByCode, StringComparer.OrdinalIgnoreCase);
        ValidateCourses(termId, bundle.Courses, facultyCodes, courseIdsByCode, errors);

        ValidatePrerequisites(termId, bundle.Prerequisites, courseIdsByCode, existingPrerequisiteEdges, errors);

        HashSet<string> offeringCourseCodes = new(StringComparer.OrdinalIgnoreCase);
        ValidateOfferings(termId, bundle.Offerings, courseIdsByCode, offeringCourseCodes, errors);

        HashSet<string> scopedOfferings = new(StringComparer.OrdinalIgnoreCase);
        ValidateScopes(termId, bundle.Scopes, offeringCourseCodes, facultyCodes, majorCodes, scopedOfferings, errors);

        HashSet<(string CourseCode, string SectionCode)> sectionKeys = [];
        ValidateSections(termId, bundle.Sections, offeringCourseCodes, sectionKeys, errors);

        HashSet<(string CourseCode, string SectionCode)> scheduledSections = [];
        ValidateSchedules(termId, bundle.Schedules, sectionKeys, scheduledSections, errors);

        ValidatePassedCourses(termId, bundle.PassedCourses, courseIdsByCode, errors);
        ValidateFeeRates(bundle, errors);

        // Kiểm tra độ đủ bắt buộc: mọi offering có ít nhất 1 scope; mọi section có ít nhất 1 buổi học.
        foreach (L2OfferingRow offering in bundle.Offerings)
        {
            string normalizedCode = NormalizeCode(offering.CourseCode);
            if (normalizedCode.Length > 0 && !scopedOfferings.Contains(normalizedCode))
            {
                AddIssue(errors, termId, "CourseScope", offering.LineNumber, normalizedCode, CatalogContractErrorCodes.BundleInvalid,
                    "Offering must declare at least one course scope.");
            }
        }

        foreach (L2SectionRow section in bundle.Sections)
        {
            string courseCode = NormalizeCode(section.CourseCode);
            string sectionCode = NormalizeCode(section.SectionCode);
            if (courseCode.Length > 0 && sectionCode.Length > 0 && !scheduledSections.Contains((courseCode, sectionCode)))
            {
                AddIssue(errors, termId, "SectionSchedule", section.LineNumber, $"{courseCode}-{sectionCode}", CatalogContractErrorCodes.BundleInvalid,
                    "Section must declare at least one schedule slot.");
            }
        }

        return errors.Count == 0
            ? ValidationReport.CreateValid(termId, sourceVersion, checksum)
            : ValidationReport.CreateInvalid(termId, sourceVersion, checksum, errors);
    }

    private static void ValidateManifest(L2BundleDto bundle, string checksum, List<ValidationIssue> errors)
    {
        if (bundle.SchoolYearId == Guid.Empty)
        {
            AddIssue(errors, bundle.TermId, "Manifest", 0, null, CatalogContractErrorCodes.BundleInvalid,
                "SchoolYearId is required.");
        }

        if (bundle.TermId == Guid.Empty)
        {
            AddIssue(errors, bundle.TermId, "Manifest", 0, null, CatalogContractErrorCodes.BundleInvalid,
                "TermId is required.");
        }

        if (string.IsNullOrWhiteSpace(bundle.SourceVersion) || bundle.SourceVersion.Trim().Length > L2ImportBatch.SourceVersionMaxLength)
        {
            AddIssue(errors, bundle.TermId, "Manifest", 0, null, CatalogContractErrorCodes.BundleInvalid,
                $"SourceVersion must be between 1 and {L2ImportBatch.SourceVersionMaxLength} characters.");
        }

        if (checksum.Length != L2ImportBatch.ChecksumMaxLength || !checksum.All(char.IsAsciiHexDigit))
        {
            AddIssue(errors, bundle.TermId, "Manifest", 0, null, CatalogErrorCodes.InvalidChecksum,
                "ChecksumSha256 must be a 64-character hexadecimal string.");
        }
    }

    private static void ValidateFaculties(
        Guid termId,
        IReadOnlyList<L2FacultyRow> faculties,
        HashSet<string> knownFacultyCodes,
        List<ValidationIssue> errors)
    {
        HashSet<string> batchCodes = new(StringComparer.OrdinalIgnoreCase);
        foreach (L2FacultyRow row in faculties)
        {
            string code = NormalizeCode(row.Code);
            if (!IsValidText(code, Faculty.CodeMaxLength))
            {
                AddIssue(errors, termId, "Faculty", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Faculty code is required and within max length.");
                continue;
            }

            if (!batchCodes.Add(code))
            {
                AddIssue(errors, termId, "Faculty", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Duplicate faculty code in bundle.");
            }

            if (!IsValidText(row.Name, Faculty.NameMaxLength))
            {
                AddIssue(errors, termId, "Faculty", row.LineNumber, code, CatalogErrorCodes.InvalidName,
                    "Faculty name is required and within max length.");
            }

            knownFacultyCodes.Add(code);
        }
    }

    private static void ValidateMajors(
        Guid termId,
        IReadOnlyList<L2MajorRow> majors,
        HashSet<string> knownFacultyCodes,
        HashSet<string> knownMajorCodes,
        List<ValidationIssue> errors)
    {
        HashSet<string> batchCodes = new(StringComparer.OrdinalIgnoreCase);
        foreach (L2MajorRow row in majors)
        {
            string code = NormalizeCode(row.Code);
            string facultyCode = NormalizeCode(row.FacultyCode);

            if (!IsValidText(code, Major.CodeMaxLength))
            {
                AddIssue(errors, termId, "Major", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Major code is required and within max length.");
                continue;
            }

            if (!batchCodes.Add(code))
            {
                AddIssue(errors, termId, "Major", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Duplicate major code in bundle.");
            }

            if (!IsValidText(row.Name, Major.NameMaxLength))
            {
                AddIssue(errors, termId, "Major", row.LineNumber, code, CatalogErrorCodes.InvalidName,
                    "Major name is required and within max length.");
            }

            if (!knownFacultyCodes.Contains(facultyCode))
            {
                AddIssue(errors, termId, "Major", row.LineNumber, code, CatalogContractErrorCodes.BundleInvalid,
                    $"Referenced faculty '{facultyCode}' does not exist.");
            }

            knownMajorCodes.Add(code);
        }
    }

    private static void ValidateCohorts(
        Guid termId,
        IReadOnlyList<L2CohortRow> cohorts,
        List<ValidationIssue> errors)
    {
        HashSet<string> batchCodes = new(StringComparer.OrdinalIgnoreCase);
        foreach (L2CohortRow row in cohorts)
        {
            string code = NormalizeCode(row.Code);
            if (!IsValidText(code, Cohort.CodeMaxLength))
            {
                AddIssue(errors, termId, "Cohort", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Cohort code is required and within max length.");
                continue;
            }

            if (!batchCodes.Add(code))
            {
                AddIssue(errors, termId, "Cohort", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Duplicate cohort code in bundle.");
            }

            if (!IsValidText(row.Name, Cohort.NameMaxLength))
            {
                AddIssue(errors, termId, "Cohort", row.LineNumber, code, CatalogErrorCodes.InvalidName,
                    "Cohort name is required and within max length.");
            }

            if (row.EntryYear is < Cohort.MinEntryYear or > Cohort.MaxEntryYear)
            {
                AddIssue(errors, termId, "Cohort", row.LineNumber, code, CatalogErrorCodes.InvalidEntryYear,
                    $"Entry year must be between {Cohort.MinEntryYear} and {Cohort.MaxEntryYear}.");
            }
        }
    }

    private static void ValidateCourses(
        Guid termId,
        IReadOnlyList<L2CourseRow> courses,
        HashSet<string> knownFacultyCodes,
        Dictionary<string, Guid> courseIdsByCode,
        List<ValidationIssue> errors)
    {
        HashSet<string> batchCodes = new(StringComparer.OrdinalIgnoreCase);
        foreach (L2CourseRow row in courses)
        {
            string code = NormalizeCode(row.Code);
            string facultyCode = NormalizeCode(row.ManagingFacultyCode);

            if (!IsValidText(code, CourseIdentity.CodeMaxLength))
            {
                AddIssue(errors, termId, "CourseIdentity", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Course code is required and within max length.");
                continue;
            }

            if (!batchCodes.Add(code))
            {
                AddIssue(errors, termId, "CourseIdentity", row.LineNumber, code, CatalogErrorCodes.InvalidCode,
                    "Duplicate course code in bundle.");
            }

            if (!IsValidText(row.DefaultName, CourseIdentity.NameMaxLength))
            {
                AddIssue(errors, termId, "CourseIdentity", row.LineNumber, code, CatalogErrorCodes.InvalidName,
                    "Course name is required and within max length.");
            }

            if (!Credits.TryCreate(row.DefaultCredits, out _))
            {
                AddIssue(errors, termId, "CourseIdentity", row.LineNumber, code, CatalogErrorCodes.InvalidCredits,
                    "Default credits must be greater than zero.");
            }

            if (!knownFacultyCodes.Contains(facultyCode))
            {
                AddIssue(errors, termId, "CourseIdentity", row.LineNumber, code, CatalogContractErrorCodes.BundleInvalid,
                    $"Managing faculty '{facultyCode}' does not exist.");
            }

            if (!courseIdsByCode.ContainsKey(code))
            {
                courseIdsByCode[code] = row.Id is { } id && id != Guid.Empty ? id : Guid.NewGuid();
            }
        }
    }

    private void ValidatePrerequisites(
        Guid termId,
        IReadOnlyList<L2PrerequisiteRow> prerequisites,
        Dictionary<string, Guid> courseIdsByCode,
        IReadOnlyList<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingEdges,
        List<ValidationIssue> errors)
    {
        List<(Guid, Guid)> edges = [.. existingEdges];
        HashSet<(Guid, Guid)> pairSet = [.. existingEdges];

        foreach (L2PrerequisiteRow row in prerequisites)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            string prereqCode = NormalizeCode(row.PrerequisiteCourseCode);
            string itemCode = $"{courseCode}->{prereqCode}";

            if (!courseIdsByCode.TryGetValue(courseCode, out Guid courseId))
            {
                AddIssue(errors, termId, "CoursePrerequisite", row.LineNumber, itemCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Course '{courseCode}' does not exist.");
                continue;
            }

            if (!courseIdsByCode.TryGetValue(prereqCode, out Guid prereqId))
            {
                AddIssue(errors, termId, "CoursePrerequisite", row.LineNumber, itemCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Prerequisite course '{prereqCode}' does not exist.");
                continue;
            }

            if (courseId == prereqId)
            {
                AddIssue(errors, termId, "CoursePrerequisite", row.LineNumber, itemCode, CatalogErrorCodes.SelfPrerequisite,
                    "A course cannot require itself as a prerequisite.");
                continue;
            }

            if (pairSet.Contains((courseId, prereqId)))
            {
                continue;
            }

            if (_cycleValidator.WouldCreateCycle(courseId, prereqId, edges))
            {
                AddIssue(errors, termId, "CoursePrerequisite", row.LineNumber, itemCode, CatalogErrorCodes.PrerequisiteCycle,
                    "Prerequisite relationship introduces a circular dependency.");
                continue;
            }

            edges.Add((courseId, prereqId));
            pairSet.Add((courseId, prereqId));
        }
    }

    private static void ValidateOfferings(
        Guid termId,
        IReadOnlyList<L2OfferingRow> offerings,
        Dictionary<string, Guid> courseIdsByCode,
        HashSet<string> offeringCourseCodes,
        List<ValidationIssue> errors)
    {
        foreach (L2OfferingRow row in offerings)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            if (!IsValidText(courseCode, TermCourseOffering.CodeMaxLength))
            {
                AddIssue(errors, termId, "TermCourseOffering", row.LineNumber, courseCode, CatalogErrorCodes.InvalidCode,
                    "Offering course code is required and within max length.");
                continue;
            }

            if (!offeringCourseCodes.Add(courseCode))
            {
                AddIssue(errors, termId, "TermCourseOffering", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    "Duplicate course offering in the same term bundle.");
            }

            if (!courseIdsByCode.ContainsKey(courseCode))
            {
                AddIssue(errors, termId, "TermCourseOffering", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Referenced course '{courseCode}' does not exist.");
            }

            if (!IsValidText(row.CourseName, TermCourseOffering.NameMaxLength))
            {
                AddIssue(errors, termId, "TermCourseOffering", row.LineNumber, courseCode, CatalogErrorCodes.InvalidName,
                    "Offering course name is required and within max length.");
            }

            if (!Credits.TryCreate(row.Credits, out _))
            {
                AddIssue(errors, termId, "TermCourseOffering", row.LineNumber, courseCode, CatalogErrorCodes.InvalidCredits,
                    "Offering credits must be greater than zero.");
            }
        }
    }

    private static void ValidateScopes(
        Guid termId,
        IReadOnlyList<L2ScopeRow> scopes,
        HashSet<string> offeringCourseCodes,
        HashSet<string> knownFacultyCodes,
        HashSet<string> knownMajorCodes,
        HashSet<string> scopedOfferings,
        List<ValidationIssue> errors)
    {
        HashSet<(string, CatalogScopeKind, string)> uniqueScopes = [];
        foreach (L2ScopeRow row in scopes)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            string targetCode = NormalizeCode(row.TargetCode);

            if (!offeringCourseCodes.Contains(courseCode))
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Offering '{courseCode}' does not exist in bundle.");
                continue;
            }

            if (!Enum.IsDefined(row.ScopeType))
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogErrorCodes.InvalidScope,
                    "Course scope type is invalid.");
                continue;
            }

            if (row.ScopeType == CatalogScopeKind.University && targetCode.Length > 0)
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogErrorCodes.InvalidScope,
                    "University scope must not specify a target code.");
                continue;
            }

            if (row.ScopeType == CatalogScopeKind.Faculty && !knownFacultyCodes.Contains(targetCode))
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Scope faculty '{targetCode}' does not exist.");
                continue;
            }

            if (row.ScopeType == CatalogScopeKind.Major && !knownMajorCodes.Contains(targetCode))
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Scope major '{targetCode}' does not exist.");
                continue;
            }

            if (!uniqueScopes.Add((courseCode, row.ScopeType, targetCode)))
            {
                AddIssue(errors, termId, "CourseScope", row.LineNumber, courseCode, CatalogErrorCodes.InvalidScope,
                    "Duplicate course scope entry in bundle.");
                continue;
            }

            scopedOfferings.Add(courseCode);
        }
    }

    private static void ValidateSections(
        Guid termId,
        IReadOnlyList<L2SectionRow> sections,
        HashSet<string> offeringCourseCodes,
        HashSet<(string CourseCode, string SectionCode)> sectionKeys,
        List<ValidationIssue> errors)
    {
        foreach (L2SectionRow row in sections)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            string sectionCode = NormalizeCode(row.SectionCode);
            string itemCode = $"{courseCode}-{sectionCode}";

            if (!offeringCourseCodes.Contains(courseCode))
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Offering '{courseCode}' does not exist in bundle.");
                continue;
            }

            if (!IsValidText(sectionCode, Section.CodeMaxLength))
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogErrorCodes.InvalidCode,
                    "Section code is required and within max length.");
                continue;
            }

            if (!sectionKeys.Add((courseCode, sectionCode)))
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogContractErrorCodes.BundleInvalid,
                    "Duplicate section code for the same course offering.");
            }

            if (!IsValidText(row.InstructorName, Section.InstructorNameMaxLength))
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogErrorCodes.InvalidName,
                    "Instructor name is required and within max length.");
            }

            if (!IsValidText(row.RoomCode, Section.RoomCodeMaxLength))
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogErrorCodes.InvalidCode,
                    "Room code is required and within max length.");
            }

            if (row.Capacity <= 0)
            {
                AddIssue(errors, termId, "Section", row.LineNumber, itemCode, CatalogErrorCodes.InvalidCapacity,
                    "Section capacity must be greater than zero.");
            }
        }
    }

    private static void ValidateSchedules(
        Guid termId,
        IReadOnlyList<L2ScheduleRow> schedules,
        HashSet<(string CourseCode, string SectionCode)> sectionKeys,
        HashSet<(string CourseCode, string SectionCode)> scheduledSections,
        List<ValidationIssue> errors)
    {
        foreach (L2ScheduleRow row in schedules)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            string sectionCode = NormalizeCode(row.SectionCode);
            string itemCode = $"{courseCode}-{sectionCode}";

            if (!sectionKeys.Contains((courseCode, sectionCode)))
            {
                AddIssue(errors, termId, "SectionSchedule", row.LineNumber, itemCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Section '{itemCode}' does not exist in bundle.");
                continue;
            }

            if (!ScheduleSlot.TryCreate(row.DayOfWeek, row.StartTime, row.EndTime, out _))
            {
                AddIssue(errors, termId, "SectionSchedule", row.LineNumber, itemCode, CatalogErrorCodes.InvalidScheduleSlot,
                    "Schedule slot must have a valid day and end time strictly after start time.");
                continue;
            }

            if (!string.IsNullOrWhiteSpace(row.RoomCode) && row.RoomCode.Trim().Length > SectionSchedule.RoomCodeMaxLength)
            {
                AddIssue(errors, termId, "SectionSchedule", row.LineNumber, itemCode, CatalogErrorCodes.InvalidCode,
                    "Schedule room code exceeds max length.");
                continue;
            }

            scheduledSections.Add((courseCode, sectionCode));
        }
    }

    private static void ValidatePassedCourses(
        Guid termId,
        IReadOnlyList<L2PassedCourseRow> passedCourses,
        Dictionary<string, Guid> courseIdsByCode,
        List<ValidationIssue> errors)
    {
        foreach (L2PassedCourseRow row in passedCourses)
        {
            string courseCode = NormalizeCode(row.CourseCode);
            if (row.StudentId == Guid.Empty)
            {
                AddIssue(errors, termId, "PassedCourse", row.LineNumber, courseCode, CatalogErrorCodes.InvalidIdentifier,
                    "StudentId is required.");
            }

            if (row.TermId == Guid.Empty)
            {
                AddIssue(errors, termId, "PassedCourse", row.LineNumber, courseCode, CatalogErrorCodes.InvalidIdentifier,
                    "Passed term ID is required.");
            }

            if (!courseIdsByCode.ContainsKey(courseCode))
            {
                AddIssue(errors, termId, "PassedCourse", row.LineNumber, courseCode, CatalogContractErrorCodes.BundleInvalid,
                    $"Passed course '{courseCode}' does not exist.");
            }
        }
    }

    private static void ValidateFeeRates(L2BundleDto bundle, List<ValidationIssue> errors)
    {
        bool hasRateForSchoolYear = false;
        HashSet<(Guid, string)> uniqueRates = [];

        foreach (L2FeeRateRow row in bundle.FeeRates)
        {
            string version = row.SourceVersion?.Trim() ?? string.Empty;
            if (row.SchoolYearId == Guid.Empty)
            {
                AddIssue(errors, bundle.TermId, "FeeRate", row.LineNumber, version, CatalogErrorCodes.InvalidIdentifier,
                    "Fee rate school year ID is required.");
                continue;
            }

            if (!IsValidText(version, FeeRate.SourceVersionMaxLength))
            {
                AddIssue(errors, bundle.TermId, "FeeRate", row.LineNumber, version, CatalogErrorCodes.InvalidName,
                    "Fee rate source version is required and within max length.");
            }

            if (!Money.TryCreate(row.AmountPerCreditVnd, out _))
            {
                AddIssue(errors, bundle.TermId, "FeeRate", row.LineNumber, version, CatalogErrorCodes.InvalidMoney,
                    "Fee rate amount must be zero or positive.");
            }

            if (!uniqueRates.Add((row.SchoolYearId, version.ToUpperInvariant())))
            {
                AddIssue(errors, bundle.TermId, "FeeRate", row.LineNumber, version, CatalogContractErrorCodes.BundleInvalid,
                    "Duplicate fee rate for the same school year and source version.");
            }

            if (row.SchoolYearId == bundle.SchoolYearId)
            {
                hasRateForSchoolYear = true;
            }
        }

        if (!hasRateForSchoolYear)
        {
            AddIssue(errors, bundle.TermId, "FeeRate", 0, bundle.SourceVersion, CatalogContractErrorCodes.BundleInvalid,
                "Bundle must include a fee rate for the target school year.");
        }
    }

    private static void AddIssue(
        List<ValidationIssue> errors,
        Guid termId,
        string entity,
        int lineNumber,
        string? itemCode,
        string errorCode,
        string message) =>
        errors.Add(new ValidationIssue(termId, entity, lineNumber, itemCode, errorCode, message));

    private static string NormalizeCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    private static string NormalizeHex(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();

    private static bool IsValidText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;
}
