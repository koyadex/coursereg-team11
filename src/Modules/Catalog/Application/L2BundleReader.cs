using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CourseReg.Contracts.Catalog;
using CourseReg.Contracts.Common;

namespace CourseReg.Modules.Catalog.Application;

// Adapter chuyển đổi gói dữ liệu L2 vật lý (JSON hoặc CSV đa loại dòng) sang L2BundleDto trung lập.
public sealed class L2BundleReader : IL2BundleSource
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<OperationResult<L2BundleDto>> ReadAsync(
        Stream content,
        L2BundleFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (!Enum.IsDefined(format))
        {
            return OperationResult.Failure<L2BundleDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }

        return format switch
        {
            L2BundleFormat.Json => await ReadJsonAsync(content, cancellationToken).ConfigureAwait(false),
            L2BundleFormat.Csv => await ReadCsvAsync(content, cancellationToken).ConfigureAwait(false),
            _ => OperationResult.Failure<L2BundleDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid)
        };
    }

    private static async Task<OperationResult<L2BundleDto>> ReadJsonAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        try
        {
            L2BundleDto? raw = await JsonSerializer
                .DeserializeAsync<L2BundleDto>(content, JsonOptions, cancellationToken)
                .ConfigureAwait(false);

            if (raw is null)
            {
                return OperationResult.Failure<L2BundleDto>(
                    CatalogContractErrorCodes.BundleInvalid,
                    CatalogMessageKeys.BundleInvalid);
            }

            L2BundleDto normalized = raw with
            {
                SourceVersion = raw.SourceVersion?.Trim() ?? string.Empty,
                ChecksumSha256 = raw.ChecksumSha256?.Trim() ?? string.Empty,
                Faculties = raw.Faculties ?? [],
                Majors = raw.Majors ?? [],
                Cohorts = raw.Cohorts ?? [],
                Courses = raw.Courses ?? [],
                Prerequisites = raw.Prerequisites ?? [],
                Offerings = raw.Offerings ?? [],
                Scopes = raw.Scopes ?? [],
                Sections = raw.Sections ?? [],
                Schedules = raw.Schedules ?? [],
                PassedCourses = raw.PassedCourses ?? [],
                FeeRates = raw.FeeRates ?? []
            };

            return OperationResult.Success(normalized);
        }
        catch (JsonException)
        {
            return OperationResult.Failure<L2BundleDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }
    }

    private static async Task<OperationResult<L2BundleDto>> ReadCsvAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        using StreamReader reader = new(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);

        Guid schoolYearId = Guid.Empty;
        Guid termId = Guid.Empty;
        string sourceVersion = string.Empty;
        string checksumSha256 = string.Empty;
        bool hasManifest = false;

        List<L2FacultyRow> faculties = [];
        List<L2MajorRow> majors = [];
        List<L2CohortRow> cohorts = [];
        List<L2CourseRow> courses = [];
        List<L2PrerequisiteRow> prerequisites = [];
        List<L2OfferingRow> offerings = [];
        List<L2ScopeRow> scopes = [];
        List<L2SectionRow> sections = [];
        List<L2ScheduleRow> schedules = [];
        List<L2PassedCourseRow> passedCourses = [];
        List<L2FeeRateRow> feeRates = [];

        int lineNumber = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                break;
            }

            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            List<string> fields = ParseCsvLine(line);
            if (fields.Count == 0)
            {
                continue;
            }

            string recordType = fields[0].Trim().ToUpperInvariant();
            if (recordType == "RECORD_TYPE")
            {
                // Bỏ qua dòng tiêu đề nếu file CSV có header.
                continue;
            }

            bool parsed = recordType switch
            {
                "MANIFEST" => TryParseManifest(fields, out schoolYearId, out termId, out sourceVersion, out checksumSha256, out hasManifest),
                "FACULTY" => TryAddFaculty(fields, lineNumber, faculties),
                "MAJOR" => TryAddMajor(fields, lineNumber, majors),
                "COHORT" => TryAddCohort(fields, lineNumber, cohorts),
                "COURSE" => TryAddCourse(fields, lineNumber, courses),
                "PREREQUISITE" => TryAddPrerequisite(fields, lineNumber, prerequisites),
                "OFFERING" => TryAddOffering(fields, lineNumber, offerings),
                "SCOPE" => TryAddScope(fields, lineNumber, scopes),
                "SECTION" => TryAddSection(fields, lineNumber, sections),
                "SCHEDULE" => TryAddSchedule(fields, lineNumber, schedules),
                "PASSED_COURSE" => TryAddPassedCourse(fields, lineNumber, passedCourses),
                "FEE_RATE" => TryAddFeeRate(fields, lineNumber, feeRates),
                _ => false
            };

            if (!parsed)
            {
                return OperationResult.Failure<L2BundleDto>(
                    CatalogContractErrorCodes.BundleInvalid,
                    CatalogMessageKeys.BundleInvalid);
            }
        }

        if (!hasManifest)
        {
            return OperationResult.Failure<L2BundleDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }

        return OperationResult.Success(new L2BundleDto(
            schoolYearId,
            termId,
            sourceVersion,
            checksumSha256,
            faculties,
            majors,
            cohorts,
            courses,
            prerequisites,
            offerings,
            scopes,
            sections,
            schedules,
            passedCourses,
            feeRates));
    }

    private static bool TryParseManifest(
        List<string> fields,
        out Guid schoolYearId,
        out Guid termId,
        out string sourceVersion,
        out string checksumSha256,
        out bool hasManifest)
    {
        schoolYearId = Guid.Empty;
        termId = Guid.Empty;
        sourceVersion = string.Empty;
        checksumSha256 = string.Empty;
        hasManifest = false;

        if (fields.Count < 5 ||
            !Guid.TryParse(fields[1], out schoolYearId) ||
            !Guid.TryParse(fields[2], out termId))
        {
            return false;
        }

        sourceVersion = fields[3].Trim();
        checksumSha256 = fields[4].Trim();
        hasManifest = true;
        return true;
    }

    private static bool TryAddFaculty(List<string> fields, int lineNumber, List<L2FacultyRow> target)
    {
        if (fields.Count < 3 || !TryParseOptionalGuid(fields, 3, out Guid? id))
        {
            return false;
        }

        target.Add(new L2FacultyRow(lineNumber, fields[1].Trim(), fields[2].Trim(), id));
        return true;
    }

    private static bool TryAddMajor(List<string> fields, int lineNumber, List<L2MajorRow> target)
    {
        if (fields.Count < 4 || !TryParseOptionalGuid(fields, 4, out Guid? id))
        {
            return false;
        }

        target.Add(new L2MajorRow(lineNumber, fields[1].Trim(), fields[2].Trim(), fields[3].Trim(), id));
        return true;
    }

    private static bool TryAddCohort(List<string> fields, int lineNumber, List<L2CohortRow> target)
    {
        if (fields.Count < 4 ||
            !int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int entryYear) ||
            !TryParseOptionalGuid(fields, 4, out Guid? id))
        {
            return false;
        }

        target.Add(new L2CohortRow(lineNumber, fields[1].Trim(), fields[2].Trim(), entryYear, id));
        return true;
    }

    private static bool TryAddCourse(List<string> fields, int lineNumber, List<L2CourseRow> target)
    {
        if (fields.Count < 5 ||
            !int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int credits) ||
            !TryParseOptionalGuid(fields, 5, out Guid? id))
        {
            return false;
        }

        target.Add(new L2CourseRow(lineNumber, fields[1].Trim(), fields[2].Trim(), credits, fields[4].Trim(), id));
        return true;
    }

    private static bool TryAddPrerequisite(List<string> fields, int lineNumber, List<L2PrerequisiteRow> target)
    {
        if (fields.Count < 3)
        {
            return false;
        }

        target.Add(new L2PrerequisiteRow(lineNumber, fields[1].Trim(), fields[2].Trim()));
        return true;
    }

    private static bool TryAddOffering(List<string> fields, int lineNumber, List<L2OfferingRow> target)
    {
        if (fields.Count < 4 ||
            !int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int credits) ||
            !TryParseOptionalGuid(fields, 4, out Guid? id))
        {
            return false;
        }

        target.Add(new L2OfferingRow(lineNumber, fields[1].Trim(), fields[2].Trim(), credits, id));
        return true;
    }

    private static bool TryAddScope(List<string> fields, int lineNumber, List<L2ScopeRow> target)
    {
        if (fields.Count < 3 || !Enum.TryParse(fields[2].Trim(), ignoreCase: true, out CatalogScopeKind scopeType))
        {
            return false;
        }

        string? targetCode = fields.Count > 3 && !string.IsNullOrWhiteSpace(fields[3])
            ? fields[3].Trim()
            : null;
        target.Add(new L2ScopeRow(lineNumber, fields[1].Trim(), scopeType, targetCode));
        return true;
    }

    private static bool TryAddSection(List<string> fields, int lineNumber, List<L2SectionRow> target)
    {
        if (fields.Count < 6 ||
            !int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int capacity) ||
            !TryParseOptionalGuid(fields, 6, out Guid? id))
        {
            return false;
        }

        target.Add(new L2SectionRow(lineNumber, fields[1].Trim(), fields[2].Trim(), fields[3].Trim(), fields[4].Trim(), capacity, id));
        return true;
    }

    private static bool TryAddSchedule(List<string> fields, int lineNumber, List<L2ScheduleRow> target)
    {
        if (fields.Count < 6 ||
            !Enum.TryParse(fields[3].Trim(), ignoreCase: true, out DayOfWeek day) ||
            !TimeOnly.TryParse(fields[4].Trim(), CultureInfo.InvariantCulture, out TimeOnly start) ||
            !TimeOnly.TryParse(fields[5].Trim(), CultureInfo.InvariantCulture, out TimeOnly end))
        {
            return false;
        }

        string? roomCode = fields.Count > 6 && !string.IsNullOrWhiteSpace(fields[6])
            ? fields[6].Trim()
            : null;
        target.Add(new L2ScheduleRow(lineNumber, fields[1].Trim(), fields[2].Trim(), day, start, end, roomCode));
        return true;
    }

    private static bool TryAddPassedCourse(List<string> fields, int lineNumber, List<L2PassedCourseRow> target)
    {
        if (fields.Count < 4 ||
            !Guid.TryParse(fields[1], out Guid studentId) ||
            !Guid.TryParse(fields[3], out Guid termId))
        {
            return false;
        }

        target.Add(new L2PassedCourseRow(lineNumber, studentId, fields[2].Trim(), termId));
        return true;
    }

    private static bool TryAddFeeRate(List<string> fields, int lineNumber, List<L2FeeRateRow> target)
    {
        if (fields.Count < 4 ||
            !Guid.TryParse(fields[1], out Guid schoolYearId) ||
            !decimal.TryParse(fields[2], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount) ||
            !TryParseOptionalGuid(fields, 4, out Guid? id))
        {
            return false;
        }

        target.Add(new L2FeeRateRow(lineNumber, schoolYearId, amount, fields[3].Trim(), id));
        return true;
    }

    private static bool TryParseOptionalGuid(List<string> fields, int index, out Guid? result)
    {
        if (fields.Count <= index || string.IsNullOrWhiteSpace(fields[index]))
        {
            result = null;
            return true;
        }

        if (Guid.TryParse(fields[index].Trim(), out Guid parsed) && parsed != Guid.Empty)
        {
            result = parsed;
            return true;
        }

        result = null;
        return false;
    }

    // Tách dòng CSV chuẩn RFC 4180 (hỗ trợ dấu phẩy và dấu ngoặc kép escape "" bên trong giá trị).
    private static List<string> ParseCsvLine(string line)
    {
        List<string> fields = [];
        StringBuilder current = new();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }
            }
            else if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
