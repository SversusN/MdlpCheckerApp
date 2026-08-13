namespace MdlpCheckerApp.Services;

public static class CisParser
{
    /// <summary>
    /// Разбивает входную строку на отдельные КИЗ.
    /// Разделитель — только переводы строк (\r, \n).
    /// Символ GS (\x1D) является частью DataMatrix и НЕ используется как разделитель КИЗ.
    /// </summary>
    public static List<string> SplitCis(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new List<string>();

        var lines = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        return lines
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrEmpty(l))
            .ToList();
    }
}
