using System.Text.Json;
using System.Text.RegularExpressions;

namespace ApiConnect;
internal class Program 
{
    static async Task Main()
    {
        Console.WriteLine("********************************");
        Console.WriteLine("** Star Wars API Film Buddies **");
        Console.WriteLine("********************************");
        using var httpClient = new HttpClient();
        var people = await GetAllPeopleAsync(httpClient, "https://swapi.dev/api/people");

        var groups = people
            .GroupBy(p => NormaliseFilms(p.Films))
            .Where(g => g.Count() > 1)
            .ToList();

        if (groups.Count == 0)
        {
            Console.WriteLine("No buddy pairs were found");
            return;
        }

        foreach (var g in groups)
        {
            var filmSet = g.First().Films;
            Console.WriteLine($"Films: {DisplayFilms(filmSet)}");

            // print all unordered pairs inside the group
            var arr = g.Select(p => p.Name).OrderBy(n => n).ToArray();
            for (var i = 0; i < arr.Length; i++)
            {
                for (var j = i + 1; j < arr.Length; j++)
                {
                    Console.WriteLine($"  {arr[i]} ↔ {arr[j]}");
                }
            }

            Console.WriteLine();
        }

        Console.ReadKey();
    }

    internal static string DisplayFilms(IEnumerable<string> films)
    {
        var ids = films
            .Select(f => Regex.Match(f, @"films/(\d+)/?").Groups[1].Value)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(int.Parse)
            .OrderBy(id => id)
            .ToArray();
        return string.Join(", ", ids);
    }

    internal static string NormaliseFilms(IEnumerable<string> films) =>
        string.Join("|", films.Distinct().OrderBy(f => f, StringComparer.Ordinal));

    internal static async Task<List<Person>> GetAllPeopleAsync(HttpClient httpClient, string url)
    {
        var all = new List<Person>();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        while (!string.IsNullOrWhiteSpace(url))
        {
            using var resp = await httpClient.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            var page = JsonSerializer.Deserialize<PeoplePage>(json, options) ??
                       throw new InvalidOperationException("Failed to parse SWAPI response");
            all.AddRange(page.Results);
            url = page.Next ?? "";
        }
        return all;
    }

    internal sealed class PeoplePage
    {
        public string? Next { get; set; }
        public List<Person> Results { get; set; } = [];
    }

    internal sealed class Person
    {
        public string Name { get; set; } = "";
        public List<string> Films { get; set; } = [];
    }
}