using System.Text.RegularExpressions;

namespace AcademicRisk.Application.Common;

/// <summary>
/// A period is a calendar year and term, for example 2025-1, so results of different batches can be put in time order.
/// Assumption: every batch starts in term 1 and takes one semester per term. Confirm this with the department.
/// </summary>
public static partial class Period
{
    public const int LastSemester = 6;

    [GeneratedRegex(@"^[0-9]{4}-[12]\z")]
    private static partial Regex Pattern();

    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);

    /// <summary>Batch 2023 has semester 1 in 2023-1, semester 2 in 2023-2, semester 3 in 2024-1, and so on.</summary>
    public static string For(int intakeYear, int semester) => $"{intakeYear + (semester - 1) / 2:0000}-{(semester - 1) % 2 + 1}";

    /// <summary>The semester a batch was in during a period. Can be below 1 or above 6.</summary>
    public static int SemesterIn(int intakeYear, string period) => (int.Parse(period[..4]) - intakeYear) * 2 + (period[5] - '0');
}
