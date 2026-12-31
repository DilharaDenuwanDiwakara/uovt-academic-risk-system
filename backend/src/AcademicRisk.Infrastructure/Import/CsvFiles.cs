using System.Globalization;
using AcademicRisk.Application.Common;
using AcademicRisk.Application.Data;
using CsvHelper;
using CsvHelper.Configuration;

namespace AcademicRisk.Infrastructure.Import;

public static class CsvFiles
{
    public static List<T> Read<T>(Stream stream, string[] requiredColumns, Func<int, Func<string, string>, T> map)
    {
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
        });
        if (!csv.Read() || !csv.ReadHeader()) throw new InvalidRequestException("The file is empty.");
        var missing = requiredColumns.Except(csv.HeaderRecord!).ToList();
        if (missing.Count > 0) throw new InvalidRequestException($"The file is missing these columns: {string.Join(", ", missing)}.");

        var rows = new List<T>();
        while (csv.Read()) rows.Add(map(csv.Parser.RawRow, name => csv.GetField(name) ?? ""));
        return rows;
    }
}

public class CsvResultFileReader : IResultFileReader
{
    public IReadOnlyList<ResultRow> Read(Stream file)
    {
        try
        {
            return CsvFiles.Read(file, ["student_key", "batch_code", "intake_year", "period", "module_code", "grade", "attempt"],
                (line, get) => new ResultRow(line, get("student_key"), get("batch_code"), get("intake_year"), get("period"),
                    get("module_code"), get("grade"), get("attempt")));
        }
        catch (CsvHelperException)
        {
            throw new InvalidRequestException("The file could not be read as CSV. If it is an Excel file, save it as CSV first.");
        }
    }
}
