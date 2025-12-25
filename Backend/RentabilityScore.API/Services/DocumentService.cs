using Azure;
using Azure.AI.DocumentIntelligence;
using RentabilityScore.API.DTOs;

namespace RentabilityScore.API.Services;

public class DocumentService
{
    private readonly DocumentIntelligenceClient _client;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(IConfiguration configuration, ILogger<DocumentService> logger)
    {
        var key = configuration["Azure:DocumentIntelligence:Key"];
        var endpoint = configuration["Azure:DocumentIntelligence:Endpoint"];

        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("Azure credentials are missing in appsettings.json");

        _client = new DocumentIntelligenceClient(new Uri(endpoint), new AzureKeyCredential(key));
        _logger = logger;
    }

    public async Task<PayslipData> AnalyzePayslipAsync(Stream fileStream)
    {
        try
        {
            _logger.LogInformation("מתחיל ניתוח תלוש");

            using var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;
            var content = BinaryData.FromStream(memoryStream);

            var operation = await _client.AnalyzeDocumentAsync(
                WaitUntil.Completed, 
                "prebuilt-read", 
                new AnalyzeDocumentContent { Base64Source = content }
            );
            
            var result = operation.Value;
            _logger.LogInformation($"הניתוח הושלם. נמצאו {result.Pages.Count} עמודים");

            return ExtractCriticalFields(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze payslip");
            throw;
        }
    }

    /// <summary>
    /// מעבד מספר תלושים ומחזיר ממוצע/סיכום של הנתונים
    /// </summary>
    public async Task<PayslipData> AnalyzeMultiplePayslipsAsync(List<Stream> payslipStreams)
    {
        var allPayslips = new List<PayslipData>();

        foreach (var stream in payslipStreams)
        {
            var payslip = await AnalyzePayslipAsync(stream);
            allPayslips.Add(payslip);
        }

        // חישוב ממוצע של 3 חודשים (או 6 אם יש בן/בת זוג)
        return new PayslipData
        {
            NetSalary = allPayslips.Average(p => p.NetSalary ?? 0),
            FamilyStatus = allPayslips.FirstOrDefault(p => !string.IsNullOrEmpty(p.FamilyStatus))?.FamilyStatus,
            Children = allPayslips.FirstOrDefault(p => p.Children.HasValue)?.Children,
            PensionGross = allPayslips.Average(p => p.PensionGross ?? 0),
            Seniority = allPayslips.Average(p => p.Seniority ?? 0),
            IdNumber = allPayslips.FirstOrDefault(p => !string.IsNullOrEmpty(p.IdNumber))?.IdNumber,
            Month = allPayslips.FirstOrDefault(p => !string.IsNullOrEmpty(p.Month))?.Month,
            Confidence = allPayslips.Average(p => p.Confidence)
        };
    }

    private PayslipData ExtractCriticalFields(AnalyzeResult result)
    {
        var payslip = new PayslipData();

        var wordsWithPosition = result.Pages
            .SelectMany(p => p.Words ?? [])
            .Select(w => new WordInfo
            {
                Text = w.Content?.Trim() ?? "",
                CenterX = w.Polygon != null && w.Polygon.Count >= 4 ? (w.Polygon[0] + w.Polygon[2]) / 2 : 0,
                CenterY = w.Polygon != null && w.Polygon.Count >= 4 ? (w.Polygon[1] + w.Polygon[5]) / 2 : 0
            })
            .Where(w => !string.IsNullOrEmpty(w.Text))
            .ToList();

        _logger.LogInformation($"זוהו {wordsWithPosition.Count} מילים בתלוש");

        // חילוץ שדות
        payslip.NetSalary = FindValueByPosition(wordsWithPosition, "לתשלום",
            w => decimal.TryParse(w.Replace(",", ""), out var d) && d > 500 ? d : (decimal?)null);

        payslip.FamilyStatus = FindValueByPosition(wordsWithPosition, "משפחתי",
            w => (w == "נשואה" || w == "רווק" || w == "גרוש" || w == "אלמן") ? w : null);

        payslip.Children = FindValueByPosition(wordsWithPosition, "ילדים",
            w => int.TryParse(w, out var i) && i < 20 ? i : (int?)null);

        payslip.PensionGross = FindValueByPosition(wordsWithPosition, "לפנסיה",
            w => decimal.TryParse(w.Replace(",", ""), out var d) && d >= 100 ? d : (decimal?)null);

        payslip.Seniority = FindValueByPosition(wordsWithPosition, "בעבודה",
            w => decimal.TryParse(w, out var d) && d < 50 ? d : (decimal?)null);

        payslip.IdNumber = FindValueByPosition(wordsWithPosition, "זהות",
            w => (w.Length == 9 && w.All(char.IsDigit)) ? w : null);

        payslip.Month = FindValueByPosition(wordsWithPosition, "חודש",
            w => (w.Contains("/") && w.Length >= 7) ? w : null);

        var confidences = result.Pages.SelectMany(p => p.Words).Select(w => (double)w.Confidence);
        payslip.Confidence = confidences.Any() ? confidences.Average() : 0;

        _logger.LogInformation($"שדות שחולצו בהצלחה: NetSalary={payslip.NetSalary}, FamilyStatus={payslip.FamilyStatus}");

        return payslip;
    }

    private T? FindValueByPosition<T>(List<WordInfo> words, string keyword, Func<string, T?> validator) where T : struct
    {
        var header = words.FirstOrDefault(w => w.Text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        if (header == null) return null;

        var candidates = words.Where(w =>
            w.Text != header.Text &&
            (w.CenterX > header.CenterX || w.CenterY > header.CenterY)
        ).ToList();

        var sorted = candidates
            .Select(w => new { Word = w, Distance = Math.Pow(w.CenterX - header.CenterX, 2) + Math.Pow(w.CenterY - header.CenterY, 2) })
            .OrderBy(x => x.Distance)
            .Take(10);

        foreach (var item in sorted)
        {
            var result = validator(item.Word.Text);
            if (result.HasValue) return result;
        }
        return null;
    }

    private string? FindValueByPosition(List<WordInfo> words, string keyword, Func<string, string?> validator)
    {
        var header = words.FirstOrDefault(w => w.Text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        if (header == null) return null;

        var candidates = words.Where(w => w.Text != header.Text && (w.CenterX > header.CenterX || w.CenterY > header.CenterY));
        
        var sorted = candidates
            .Select(w => new { Word = w, Distance = Math.Pow(w.CenterX - header.CenterX, 2) + Math.Pow(w.CenterY - header.CenterY, 2) })
            .OrderBy(x => x.Distance)
            .Take(10);

        foreach (var item in sorted)
        {
            var result = validator(item.Word.Text);
            if (result != null) return result;
        }
        return null;
    }

    private class WordInfo
    {
        public string Text { get; set; } = "";
        public float CenterX { get; set; }
        public float CenterY { get; set; }
    }
}
