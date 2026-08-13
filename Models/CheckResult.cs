namespace MdlpCheckerApp.Models;

public class CheckResult
{
    public string Sgtin { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string WrongDocs { get; set; } = string.Empty;
    public string RawStatus { get; set; } = string.Empty;
    public string OuterStatus { get; set; } = string.Empty;
    public string Cis { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string RawJson { get; set; } = string.Empty;
    public string SalePoint { get; set; } = string.Empty;
}
