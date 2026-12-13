namespace JoeBlogs.Web.Site;

/// <summary>
/// How dates read on the site. A card's date line is
/// <c>{Time}  |  {DateBeforeSuffix}<sup>{OrdinalSuffix}</sup> {DateAfterSuffix}</c>,
/// e.g. "09:14  |  Friday 11<sup>th</sup> December 2026".
/// </summary>
public static class DisplayFormats
{
    /// <summary>The publish time, e.g. "09:14".</summary>
    public const string Time = "HH:mm";

    /// <summary>The part of a full date before its ordinal suffix, e.g. "Friday 11".</summary>
    public const string DateBeforeSuffix = "dddd d";

    /// <summary>The part of a full date after its ordinal suffix, e.g. "December 2026".</summary>
    public const string DateAfterSuffix = "MMMM yyyy";

    /// <summary>The English ordinal suffix for a number: 1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st…</summary>
    public static string OrdinalSuffix(int number) =>
        (number % 100) is 11 or 12 or 13 ? "th" : (number % 10) switch
        {
            1 => "st",
            2 => "nd",
            3 => "rd",
            _ => "th",
        };
}
