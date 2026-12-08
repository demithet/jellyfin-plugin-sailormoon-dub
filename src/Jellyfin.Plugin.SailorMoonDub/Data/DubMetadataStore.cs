using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.SailorMoonDub.Data;

public sealed class DubDataset
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; }

    [JsonPropertyName("series")]
    public SeriesMetadata Series { get; set; } = new();

    [JsonPropertyName("seasons")]
    public List<SeasonEntry> Seasons { get; set; } = new();

    [JsonPropertyName("episodes")]
    public List<EpisodeEntry> Episodes { get; set; } = new();

    [JsonPropertyName("movies")]
    public List<MovieEntry> Movies { get; set; } = new();
}

public sealed class SeriesMetadata
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("tvdbId")]
    public string TvdbId { get; set; } = string.Empty;

    [JsonPropertyName("tmdbId")]
    public string TmdbId { get; set; } = string.Empty;

    [JsonPropertyName("aliases")]
    public List<string> Aliases { get; set; } = new();
}

public sealed class SeasonEntry
{
    [JsonPropertyName("season")]
    public int Season { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("dubStudio")]
    public string DubStudio { get; set; } = string.Empty;

    [JsonPropertyName("overview")]
    public string Overview { get; set; } = string.Empty;

    [JsonPropertyName("anidbEpisodeId")]
    public string? AnidbEpisodeId { get; set; }
}

public sealed class EpisodeEntry
{
    [JsonPropertyName("season")]
    public int Season { get; set; }

    [JsonPropertyName("episode")]
    public int Episode { get; set; }

    [JsonPropertyName("episodeEnd")]
    public int? EpisodeEnd { get; set; }

    [JsonPropertyName("dubEpisode")]
    public int DubEpisode { get; set; }

    [JsonPropertyName("dubStudio")]
    public string DubStudio { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("overview")]
    public string Overview { get; set; } = string.Empty;

    [JsonPropertyName("anidbEpisodeId")]
    public string? AnidbEpisodeId { get; set; }
}

public sealed class MovieEntry
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("tmdbId")]
    public string TmdbId { get; set; } = string.Empty;

    [JsonPropertyName("year")]
    public int Year { get; set; }

    [JsonPropertyName("dubStudio")]
    public string DubStudio { get; set; } = string.Empty;

    [JsonPropertyName("overview")]
    public string Overview { get; set; } = string.Empty;

    [JsonPropertyName("anidbEpisodeId")]
    public string? AnidbEpisodeId { get; set; }
}

public sealed partial class DubMetadataStore
{
    private const string ResourceName = "Jellyfin.Plugin.SailorMoonDub.Data.sailor-moon-dub.json";

    // AniDB IDs for the 1992-1997 Sailor Moon TV seasons (used by Shokofin / AniDB libraries):
    // 235 = Sailor Moon (S1), 2539 = R (S2), 2538 = S (S3), 2540 = SuperS (S4), 2542 = Sailor Stars (S5)
    private static readonly HashSet<string> SailorMoonAniDbIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "235", "2539", "2538", "2540", "2542",
    };

    private static readonly Lazy<DubMetadataStore> LazyInstance = new(() => new DubMetadataStore());

    private readonly DubDataset _dataset;
    private readonly Dictionary<(int Season, int Episode), EpisodeEntry> _byTvdb;
    private readonly Dictionary<int, EpisodeEntry> _byDubAbsolute;
    private readonly Dictionary<(int Season, int DubInSeason), EpisodeEntry> _byDubInSeason;
    private readonly Dictionary<string, EpisodeEntry> _byAniDbEpisode;
    private readonly Dictionary<int, SeasonEntry> _seasons;

    [GeneratedRegex(@"\b(?:DiC|CWi)\s*(\d{1,3})\b", RegexOptions.IgnoreCase)]
    private static partial Regex DubNumberHintRegex();

    private DubMetadataStore()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' not found.");
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        _dataset = JsonSerializer.Deserialize<DubDataset>(json)
            ?? throw new InvalidOperationException("Failed to deserialize sailor-moon-dub.json.");

        _byTvdb = new Dictionary<(int, int), EpisodeEntry>();
        _byDubAbsolute = new Dictionary<int, EpisodeEntry>();
        _byDubInSeason = new Dictionary<(int, int), EpisodeEntry>();
        _byAniDbEpisode = new Dictionary<string, EpisodeEntry>(StringComparer.OrdinalIgnoreCase);
        _seasons = _dataset.Seasons.ToDictionary(s => s.Season);

        var perSeasonCounter = new Dictionary<int, int>();
        foreach (var ep in _dataset.Episodes.OrderBy(e => e.DubEpisode))
        {
            _byTvdb[(ep.Season, ep.Episode)] = ep;
            if (ep.EpisodeEnd.HasValue)
            {
                for (int extra = ep.Episode + 1; extra <= ep.EpisodeEnd.Value; extra++)
                {
                    _byTvdb[(ep.Season, extra)] = ep;
                }
            }

            _byDubAbsolute[ep.DubEpisode] = ep;
            if (!string.IsNullOrWhiteSpace(ep.AnidbEpisodeId))
            {
                _byAniDbEpisode[ep.AnidbEpisodeId] = ep;
            }

            perSeasonCounter.TryGetValue(ep.Season, out int count);
            count++;
            perSeasonCounter[ep.Season] = count;
            _byDubInSeason[(ep.Season, count)] = ep;
        }
    }

    public static DubMetadataStore Instance => LazyInstance.Value;

    public SeriesMetadata Series => _dataset.Series;

    public IReadOnlyList<EpisodeEntry> AllEpisodes => _dataset.Episodes;

    public IReadOnlyList<SeasonEntry> AllSeasons => _dataset.Seasons;

    public IReadOnlyList<MovieEntry> AllMovies => _dataset.Movies;

    public bool IsSailorMoonSeries(IReadOnlyDictionary<string, string>? seriesProviderIds, string? path)
    {
        if (seriesProviderIds != null)
        {
            if (seriesProviderIds.TryGetValue("Tvdb", out var tvdb) &&
                string.Equals(tvdb, _dataset.Series.TvdbId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (seriesProviderIds.TryGetValue("Tmdb", out var tmdb) &&
                string.Equals(tmdb, _dataset.Series.TmdbId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (seriesProviderIds.TryGetValue("AniDB", out var anidb) &&
                SailorMoonAniDbIds.Contains(anidb))
            {
                return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(path) &&
            path.Contains("Sailor Moon", StringComparison.OrdinalIgnoreCase) &&
            !path.Contains("Sailor Moon Crystal", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    public bool IsShokoSeries(IReadOnlyDictionary<string, string>? seriesProviderIds)
    {
        if (seriesProviderIds is null)
        {
            return false;
        }

        return seriesProviderIds.ContainsKey("Shoko")
            || seriesProviderIds.ContainsKey("Shoko Series")
            || seriesProviderIds.ContainsKey("Shoko Group")
            || seriesProviderIds.ContainsKey("AniDB");
    }

    /// <summary>
    /// Resolves the canonical Sailor Moon season number (1-4) for both standard multi-season layouts
    /// (TVDB/TMDB and Shokofin Group mode) and ungrouped Shokofin/AniDB single-season series.
    /// </summary>
    public int? ResolveEffectiveSeason(int? seasonNumber, IReadOnlyDictionary<string, string>? seriesProviderIds)
    {
        if (!seasonNumber.HasValue)
        {
            return null;
        }

        // In ungrouped Shokofin/AniDB libraries, Sailor Moon R/S/SuperS may appear as separate
        // Season 1 series keyed by their individual AniDB IDs (without a Shoko Group).
        if (seasonNumber.Value == 1 &&
            seriesProviderIds != null &&
            !seriesProviderIds.ContainsKey("Shoko Group") &&
            seriesProviderIds.TryGetValue("AniDB", out var anidb))
        {
            return anidb switch
            {
                "2539" => 2, // Sailor Moon R
                "2538" => 3, // Sailor Moon S
                "2540" => 4, // Sailor Moon SuperS
                "2542" => 5, // Sailor Moon Sailor Stars
                _ => 1,
            };
        }

        return seasonNumber.Value;
    }

    public SeasonEntry? FindSeason(int seasonNumber)
    {
        return _seasons.TryGetValue(seasonNumber, out var entry) ? entry : null;
    }

    public EpisodeEntry? FindEpisodeByAniDbId(IReadOnlyDictionary<string, string>? episodeProviderIds)
    {
        if (episodeProviderIds != null &&
            episodeProviderIds.TryGetValue("AniDB", out var anidbEpId) &&
            !string.IsNullOrWhiteSpace(anidbEpId) &&
            _byAniDbEpisode.TryGetValue(anidbEpId, out var entry))
        {
            return entry;
        }

        return null;
    }

    public EpisodeEntry? FindEpisode(int? seasonNumber, int? episodeNumber, string? path, bool useDubNumbering)
    {
        // Check explicit filename hint like "(DiC 54)" first
        if (!string.IsNullOrWhiteSpace(path))
        {
            var match = DubNumberHintRegex().Match(Path.GetFileName(path));
            if (match.Success && int.TryParse(match.Groups[1].Value, out int dubNum) &&
                _byDubAbsolute.TryGetValue(dubNum, out var byHint))
            {
                return byHint;
            }
        }

        if (!seasonNumber.HasValue || !episodeNumber.HasValue)
        {
            return null;
        }

        if (useDubNumbering)
        {
            return _byDubInSeason.TryGetValue((seasonNumber.Value, episodeNumber.Value), out var byDub)
                ? byDub
                : null;
        }

        return _byTvdb.TryGetValue((seasonNumber.Value, episodeNumber.Value), out var byTvdb)
            ? byTvdb
            : null;
    }
}
