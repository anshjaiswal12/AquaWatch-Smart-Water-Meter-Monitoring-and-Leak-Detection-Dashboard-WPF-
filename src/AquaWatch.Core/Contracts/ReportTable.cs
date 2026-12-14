namespace AquaWatch.Core.Contracts;

/// <summary>
/// A format-neutral report. Exporters (CSV, PDF) render the same table, so adding a format never changes the data code.
/// </summary>
/// <param name="Title">Report title shown at the top of the PDF and as the CSV context.</param>
/// <param name="GeneratedUtc">When the report was generated, in UTC.</param>
/// <param name="Filters">Human-readable list of the filters that were applied.</param>
/// <param name="Columns">Column headers.</param>
/// <param name="Rows">Row values in column order. Numbers stay numeric so exporters can format them invariant-culture.</param>
public sealed record ReportTable(
    string Title,
    DateTime GeneratedUtc,
    IReadOnlyList<string> Filters,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows);
