using System.Text.RegularExpressions;

namespace ChangeTrace.Api.Domain;

// convencao: citar o ticket na mensagem do commit, como "TKT 1234".
// Aceita tambem "#1234" e mais de um junto, como "#2602/2811"
public static class CommitTickets
{
    private static readonly Regex Pattern = new(
        @"(?:\btkt\s*[-#:]?\s*|#)([1-9]\d*(?:/[1-9]\d*)*)\b", RegexOptions.IgnoreCase);

    // devolve "2602, 2811", ou null quando a mensagem nao cita ticket
    public static string? Extract(string message)
    {
        var tickets = new List<string>();

        foreach (Match match in Pattern.Matches(message))
        {
            foreach (var ticket in match.Groups[1].Value.Split('/'))
            {
                if (!tickets.Contains(ticket))
                {
                    tickets.Add(ticket);
                }
            }
        }

        if (tickets.Count == 0)
        {
            return null;
        }

        return string.Join(", ", tickets);
    }
}
