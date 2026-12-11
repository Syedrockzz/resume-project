using ResumeRag.Core.Models;

namespace ResumeRag.Core.Interfaces;

public interface ITailorService
{
    Task<TailoredResumeResponse> TailorAsync(TailorResumeRequest request, CancellationToken ct = default);
}

public interface IPdfExportService
{
    byte[] ExportTailoredResumePdf(TailoredResumeResponse tailored);
}
