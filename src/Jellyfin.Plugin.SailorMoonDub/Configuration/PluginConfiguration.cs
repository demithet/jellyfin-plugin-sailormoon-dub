using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.SailorMoonDub.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether to match episodes by DiC/Cloverway broadcast numbering
    /// (Season 1: 1-40, Season 2: 1-42, Season 3: 1-38, Season 4: 1-39) instead of TVDB uncut numbering.
    /// </summary>
    public bool UseDubEpisodeNumbering { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether to override episode descriptions with dub-terminology synopses.
    /// When false, only episode titles are provided and descriptions fall through to TVDB/TMDB.
    /// </summary>
    public bool OverrideOverview { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to provide dub season names and overviews (Seasons 1-4).
    /// </summary>
    public bool IncludeSeasonMetadata { get; set; } = true;
}
