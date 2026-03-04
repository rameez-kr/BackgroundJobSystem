namespace JobEngine.AspNetCore;

/// <summary>
/// Common cron expressions for human-readable scheduling.
/// </summary>
public static class Cron
{
    /// <summary>Every minute</summary>
    public const string Minutely = "0 * * * * *";

    /// <summary>Every 5 minutes</summary>
    public const string Every5Minutes = "0 */5 * * * *";

    /// <summary>Every 15 minutes</summary>
    public const string Every15Minutes = "0 */15 * * * *";

    /// <summary>Every 30 minutes</summary>
    public const string Every30Minutes = "0 */30 * * * *";

    /// <summary>Every hour at minute 0</summary>
    public const string Hourly = "0 0 * * * *";

    /// <summary>Daily at midnight UTC</summary>
    public const string Daily = "0 0 0 * * *";

    /// <summary>Daily at noon UTC</summary>
    public const string DailyAtNoon = "0 0 12 * * *";

    /// <summary>Weekly on Sunday at midnight</summary>
    public const string Weekly = "0 0 0 * * 0";

    /// <summary>Monthly on the 1st at midnight</summary>
    public const string Monthly = "0 0 0 1 * *";

    /// <summary>Every weekday (Mon-Fri) at 9:00 UTC</summary>
    public const string WeekdaysAt9 = "0 0 9 * * 1-5";

    /// <summary>Every weekday at 17:00 UTC (5 PM)</summary>
    public const string WeekdaysAt5PM = "0 0 17 * * 1-5";

    /// <summary>Build a custom cron. Format: second minute hour day month day-of-week (6 fields).</summary>
    public static string Custom(string second = "*", string minute = "*", string hour = "*", string day = "*", string month = "*", string dayOfWeek = "*") =>
        $"{second} {minute} {hour} {day} {month} {dayOfWeek}";
}
