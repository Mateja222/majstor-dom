using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Services;

/// <summary>Neprekidan deo posla: od kada do kada majstor radi.</summary>
public record Block(DateTime Start, DateTime End);

public record Estimate(int Minutes, decimal? Price);

/// <summary>Računa cenu, trajanje i raspored posla. Ne koristi bazu, pa se lako proverava.</summary>
public static class WorkPlanner
{
    /// <summary>Najduži posao koji može da se zakaže: 200 sati rada.</summary>
    public const int MaxMinutes = 12_000;

    /// <summary>Posao koji se nastavlja sutra ne vredi početi pred sam kraj dana.</summary>
    private const int MinFirstDayMinutes = 60;

    /// <summary>
    /// trajanje = priprema + količina × vreme po jedinici (naviše na 15 minuta)
    /// cena     = početna cena + količina × cena po jedinici
    /// Usluga bez jedinice mere ima samo prvi deo.
    /// </summary>
    public static Estimate Calculate(CraftsmanService service, decimal quantity)
    {
        if (service.Unit is null)
            return new Estimate(service.DurationMinutes, service.PriceFrom);

        var minutes = service.DurationMinutes + quantity * (service.MinutesPerUnit ?? 0);
        var rounded = (int)Math.Min(Math.Ceiling(minutes / 15) * 15, int.MaxValue - 15);
        decimal? price = service.PricePerUnit is null
            ? null
            : Math.Round((service.PriceFrom ?? 0) + quantity * service.PricePerUnit.Value, 0, MidpointRounding.AwayFromZero);
        return new Estimate(Math.Max(rounded, 15), price);
    }

    /// <summary>
    /// Raspoređuje posao po radnom vremenu. Ako sme da se deli, ono što ne stane u dan prelazi
    /// na sledeći radni dan, a pauze, neradni dani i odsustva se preskaču.
    /// Vraća null ako posao ne može da počne u to vreme.
    /// </summary>
    public static List<Block>? Plan(DateTime start, int minutes, bool canSplit,
        IReadOnlyCollection<WorkingHours> hours, IReadOnlyCollection<Block> timeOff)
    {
        var time = TimeOnly.FromDateTime(start);
        var first = hours.FirstOrDefault(h => h.Day == start.DayOfWeek && h.Start <= time && time < h.End);
        if (first is null) return null;

        if (!canSplit)
        {
            var end = start.AddMinutes(minutes);
            return end <= start.Date + first.End.ToTimeSpan() ? [new Block(start, end)] : null;
        }

        var plan = new List<Block>();
        var left = TimeSpan.FromMinutes(minutes);
        for (var day = 0; day < 366; day++)
        {
            var date = start.Date.AddDays(day);
            foreach (var h in hours.Where(h => h.Day == date.DayOfWeek).OrderBy(h => h.Start))
            {
                foreach (var free in Subtract(new Block(date + h.Start.ToTimeSpan(), date + h.End.ToTimeSpan()), timeOff))
                {
                    var from = free.Start < start ? start : free.Start;
                    if (from >= free.End) continue;
                    var to = free.End - from < left ? free.End : from + left;
                    // Spojeni intervali (npr. 8-12 i 12-16) čine jedan deo.
                    if (plan.Count > 0 && plan[^1].End == from) plan[^1] = plan[^1] with { End = to };
                    else plan.Add(new Block(from, to));
                    left -= to - from;
                    if (left <= TimeSpan.Zero) return plan;
                }
            }
            if (day == 0 && minutes - left.TotalMinutes < MinFirstDayMinutes) return null;
        }
        return null;
    }

    private static IEnumerable<Block> Subtract(Block work, IEnumerable<Block> timeOff)
    {
        var from = work.Start;
        foreach (var off in timeOff.Where(o => o.Start < work.End && o.End > work.Start).OrderBy(o => o.Start))
        {
            if (off.Start > from) yield return new Block(from, off.Start);
            if (off.End > from) from = off.End;
        }
        if (from < work.End) yield return new Block(from, work.End);
    }
}
