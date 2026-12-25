using System.Globalization;
using System.Security.Claims;
using System.Text;

namespace MajstorBooking.Api.Common;

public static class Helpers
{
    public static int UserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>"Čačak" -> "cacak", "Inđija" -> "indjija".</summary>
    public static string ToSearchText(string value)
    {
        var text = value.Trim().ToLowerInvariant().Replace("đ", "dj").Normalize(NormalizationForm.FormD);
        return string.Concat(text.Where(c =>
            CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    }
}
