using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ResumeRag.Core.Models;

namespace ResumeRag.Infrastructure.Data;

public sealed class JobCsvLoader
{
    public IReadOnlyList<Job> LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Jobs CSV file not found at '{filePath}'.", filePath);
        }

        using var reader = new StreamReader(filePath);
        return LoadFromReader(reader);
    }

    public IReadOnlyList<Job> LoadFromReader(TextReader reader)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null
        };

        using var csv = new CsvReader(reader, config);
        var rows = csv.GetRecords<JobCsvRow>();
        var jobs = new List<Job>();

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.JobId) || string.IsNullOrWhiteSpace(row.Title))
            {
                continue;
            }

            jobs.Add(new Job
            {
                JobId = row.JobId.Trim(),
                Title = row.Title.Trim(),
                Company = row.Company?.Trim() ?? string.Empty,
                Location = row.Location?.Trim() ?? string.Empty,
                Skills = row.Skills?.Trim() ?? string.Empty,
                Description = row.Description?.Trim() ?? string.Empty,
                ExperienceLevel = row.ExperienceLevel?.Trim() ?? string.Empty
            });
        }

        return jobs;
    }

    private sealed class JobCsvRow
    {
        public string JobId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ExperienceLevel { get; set; } = string.Empty;
    }
}
