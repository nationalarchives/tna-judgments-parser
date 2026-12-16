#nullable enable

using System.Text.RegularExpressions;

namespace UK.Gov.Legislation.Judgments;

public interface ICitations
{
    string? Normalize(string cite);
    string? MakeUriComponent(string normalized);
    bool IsValidUriComponent(string uri);
    int? YearFromUriComponent(string? uri);
    int? NumberFromUriComponent(string? uri);
    int? YearFromNcn(string? normalizedNcn);
    int? NumberFromNcn(string? normalizedNcn);
}

public class Citations : ICitations
{
    public string? Normalize(string cite)
    {
        cite = Regex.Replace(cite, @"\s+", " ").Trim();
        var match = Regex.Match(cite, @"^\[(\d{4})\] (UKSC|UKPC) (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {num}";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})[\]\[] (EWCA) (Civ|Crim) (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var subdivision = match.Groups[3].Value.Substring(0, 1).ToUpper() + match.Groups[3].Value.Substring(1).ToLower();
            var num = match.Groups[4].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {subdivision} {num}";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] (EWCA) (\d+) \(?(Civ|Crim)\)?$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            var subdivision = match.Groups[4].Value.Substring(0, 1).ToUpper() + match.Groups[4].Value.Substring(1).ToLower();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {subdivision} {num}";
            }
        }

        match = Regex.Match(cite,
            @"^\[?(\d{4})\]? (EWHC|EWCH|EHWC) \[?(\d+)\]? \(?(Admin|Admlty|Ch|Comm|Costs|Fam|Pat)\)?$",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            var subdivision = match.Groups[4].Value.Substring(0, 1).ToUpper() + match.Groups[4].Value.Substring(1).ToLower();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {"EWHC"} {num} ({subdivision})";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] (EWHC|EWCH|EHWC) \[?(\d+)\]? \(?(BP|IPEC|KB|QB|SCCO|TCC)\)?$",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            var subdivision = match.Groups[4].Value.ToUpper();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {"EWHC"} {num} ({subdivision})";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] (EWFC|EWCOP) (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {num}";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] EWFC (\d+) \(B\)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] EWFC {num} (B)";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] EWCOP (\d+) \((T[1-3])\)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            var subdivision = match.Groups[3].Value.ToUpper();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] EWCOP {num} ({subdivision})";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] EWCC (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] EWCC {num}";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] EWCR (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] EWCR {num}";
            }
        }

        match = Regex.Match(cite, $@"^\[?(\d{{4}})[\]\[] UKUT (\d+) ?\(({Courts.UpperTribunalChamberCodesPattern})\)$",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            var subdivision = match.Groups[3].Value.ToUpper();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] UKUT {num} ({subdivision})";
            }
        }

        match = Regex.Match(cite, @"^\[?(\d{4})\]? (UKAIT) (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {num}";
            }
        }

        match = Regex.Match(cite, @"^\[?(\d{4})\]? (EAT) (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[3].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] {match.Groups[2].Value.ToUpper()} {num}";
            }
        }

        match = Regex.Match(cite, $@"^\[(\d{{4}})\] UKFTT (\d+) \(({Courts.FirstTierTribunalChamberCodesPattern})\)$",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            var subdivision = match.Groups[3].Value.ToUpper();
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] UKFTT {num} ({subdivision})";
            }
        }

        match = Regex.Match(cite, @"^\[(\d{4})\] UKIPTrib (\d+)$", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var num = match.Groups[2].Value.TrimStart('0');
            if (!string.IsNullOrEmpty(num))
            {
                return $"[{match.Groups[1].Value}] UKIPTrib {num}";
            }
        }

        return null;
    }

    private (string court, int year, int number, string? subdivision)? ParseNcn(string normalizedNcn)
    {
        Match match;
        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (UKSC|UKPC) (\d+)$");

        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (EWCA) (Civ|Crim) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var subdivision = match.Groups[3].Value;
            var number = int.Parse(match.Groups[4].Value);
            return (court, year, number, subdivision);
        }

        match = Regex.Match(normalizedNcn, $@"^\[(\d{{4}})\] (EWHC) (\d+) \(({Courts.EwhcCodesPattern})\)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            var subdivision = match.Groups[4].Value;
            return (court, year, number, subdivision);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (EWFC|EWCOP) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] EWFC (\d+) \(B\)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var number = int.Parse(match.Groups[2].Value);
            return (court: "EWFC", year, number, subdivision: "B");
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] EWCOP (\d+) \((T[1-3])\)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var number = int.Parse(match.Groups[2].Value);
            var subdivision = match.Groups[3].Value;
            return (court: "EWCOP", year, number, subdivision);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] EWCC (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var number = int.Parse(match.Groups[2].Value);
            return (court: "EWCC", year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] EWCR (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var number = int.Parse(match.Groups[2].Value);
            return (court: "EWCR", year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn,
            $@"^\[(\d{{4}})\] (UKUT) (\d+) \(({Courts.UpperTribunalChamberCodesPattern})\)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            var subdivision = match.Groups[4].Value;
            return (court, year, number, subdivision);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (UKAIT) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (EAT) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn,
            $@"^\[(\d{{4}})\] (UKFTT) (\d+) \(({Courts.FirstTierTribunalChamberCodesPattern})\)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            var subdivision = match.Groups[4].Value;
            return (court, year, number, subdivision);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (UKIPTrib) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        match = Regex.Match(normalizedNcn, @"^\[(\d{4})\] (UKPC) (\d+)$");
        if (match.Success)
        {
            var year = int.Parse(match.Groups[1].Value);
            var court = match.Groups[2].Value;
            var number = int.Parse(match.Groups[3].Value);
            return (court, year, number, subdivision: null);
        }

        return null;
    }

    public string? MakeUriComponent(string normalized)
    {
        if (ParseNcn(normalized) is not var (court, year, number, subdivision))
        {
            return null;
        }

        var uri = subdivision is null ? $"{court}/{year}/{number}" : $"{court}/{subdivision}/{year}/{number}";
        return uri.ToLower();
    }

    public bool IsValidUriComponent(string uri)
    {
        return Regex.IsMatch(uri, @"^[a-z]+(/[a-z]+[1-3]?)?/\d{4}/\d+(/press-summary/\d+)?$");
    }

    public int? YearFromUriComponent(string? uri)
    {
        if (uri is null)
        {
            return null;
        }

        var year = Regex.Match(uri, @"^[a-z]+(/[a-z]+[1-3]?)?/(\d{4})/\d+").Groups[2].Value;
        return int.Parse(year);
    }

    public int? NumberFromUriComponent(string? uri)
    {
        if (uri is null)
        {
            return null;
        }

        var num = Regex.Match(uri, @"^[a-z]+(/[a-z]+[1-3]?)?/\d{4}/(\d+)").Groups[2].Value;
        return int.Parse(num);
    }

    public int? YearFromNcn(string? normalizedNcn)
    {
        return normalizedNcn is null ? null : ParseNcn(normalizedNcn)?.year;
    }

    public int? NumberFromNcn(string? normalizedNcn)
    {
        return normalizedNcn is null ? null : ParseNcn(normalizedNcn)?.number;
    }
}
