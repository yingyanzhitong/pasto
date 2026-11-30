namespace Pasto.Windows;

internal static class HistoryRetention
{
    internal const int DefaultDays = 7;
    internal static readonly int[] Choices = [1, 2, 3, 4, 5, 6, 7, 14, 21, 30, 60, 90, 120, 150, 180, 210, 240, 270, 300, 330, 365, 0];

    internal static double Position(int days) => days switch
    {
        >= 1 and < 7 => 1 + (days - 1) / 6.0,
        >= 7 and < 30 => 2 + (days / 7.0 - 1) / 3,
        >= 30 and < 365 => 3 + (days / 30.0 - 1) / 11,
        365 => 4,
        _ => 5
    };

    internal static int DaysAt(double position)
    {
        // A slider position selects the last capacity reached, including year until the final stop.
        for (var index = Choices.Length - 1; index >= 1; index--)
            if (position >= Position(Choices[index]) - 1e-9) return Choices[index];
        return Choices[0];
    }
}
