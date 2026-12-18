using System.Globalization;

namespace VedhanthFoundation.Helpers;

public static class AmountInWords
{
    private static readonly string[] Ones =
    {
        "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten",
        "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
    };

    private static readonly string[] Tens =
    {
        "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"
    };

    public static string IndianRupees(decimal amount)
    {
        var rounded = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        var rupees = (long)Math.Floor(rounded);
        var paise = (int)Math.Round((rounded - rupees) * 100m, MidpointRounding.AwayFromZero);
        var text = $"{IndianNumber(rupees)} {(rupees == 1 ? "Rupee" : "Rupees")}";
        if (paise > 0) text += $" and {IndianNumber(paise)} {(paise == 1 ? "Paisa" : "Paise")}";
        return text + " Only";
    }

    private static string IndianNumber(long number)
    {
        if (number == 0) return Ones[0];
        if (number >= 10_000_000) return Trim($"{IndianNumber(number / 10_000_000)} Crore {IndianNumber(number % 10_000_000)}");
        if (number >= 100_000) return Trim($"{IndianNumber(number / 100_000)} Lakh {IndianNumber(number % 100_000)}");
        if (number >= 1_000) return Trim($"{IndianNumber(number / 1_000)} Thousand {IndianNumber(number % 1_000)}");
        if (number >= 100) return Trim($"{Ones[number / 100]} Hundred {IndianNumber(number % 100)}");
        if (number >= 20) return Trim($"{Tens[number / 10]} {Ones[number % 10]}");
        return Ones[number];
    }

    private static string Trim(string value)
    {
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !string.Equals(p, "Zero", StringComparison.OrdinalIgnoreCase) || value.StartsWith("Zero", StringComparison.OrdinalIgnoreCase));
        return string.Join(' ', parts);
    }
}
