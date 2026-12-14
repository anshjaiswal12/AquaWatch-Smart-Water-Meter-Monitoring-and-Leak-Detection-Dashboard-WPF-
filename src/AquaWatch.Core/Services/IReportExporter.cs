using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Services;

/// <summary>
/// Writes a <see cref="ReportTable"/> in one format. The CSV and PDF exporters implement this, and a factory picks one by format (Factory pattern).
/// </summary>
public interface IReportExporter
{
    /// <summary>The format this exporter writes.</summary>
    ReportFormat Format { get; }

    /// <summary>Writes the report to <paramref name="destination"/>. The caller owns and disposes the stream.</summary>
    Task ExportAsync(ReportTable table, Stream destination, CancellationToken cancellationToken = default);
}
