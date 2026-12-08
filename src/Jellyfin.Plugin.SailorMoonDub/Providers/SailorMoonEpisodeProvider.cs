using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.SailorMoonDub.Data;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;

namespace Jellyfin.Plugin.SailorMoonDub.Providers;

public sealed class SailorMoonEpisodeProvider : IRemoteMetadataProvider<Episode, EpisodeInfo>, IHasOrder
{
    public string Name => "Sailor Moon (DiC & Cloverway Dub)";

    public int Order => 1;

    public Task<MetadataResult<Episode>> GetMetadata(EpisodeInfo info, CancellationToken cancellationToken)
    {
        var result = new MetadataResult<Episode> { HasMetadata = false };
        var store = DubMetadataStore.Instance;

        if (!store.IsSailorMoonSeries(info.SeriesProviderIds, info.Path))
        {
            return Task.FromResult(result);
        }

        var config = Plugin.Instance?.Configuration;
        bool useDubNumbering = config?.UseDubEpisodeNumbering ?? false;
        bool overrideOverview = config?.OverrideOverview ?? true;
        bool shokoCloverwayOnly = config?.ShokoCloverwayOnly ?? true;
        bool isShoko = store.IsShokoSeries(info.SeriesProviderIds);

        EpisodeEntry? entry;
        if (isShoko && info.ProviderIds != null && info.ProviderIds.ContainsKey("AniDB"))
        {
            // Shokofin inserts "(Alternate Version)" seasons for Memorials/Others, which shifts
            // Jellyfin season numbers (e.g. SuperS can land on Season 5). Matching by immutable
            // AniDB episode ID is 100% immune to season shifting and never touches Memorials/Specials.
            entry = store.FindEpisodeByAniDbId(info.ProviderIds);
            if (entry is null || (shokoCloverwayOnly && entry.Season is 1 or 2))
            {
                return Task.FromResult(result);
            }
        }
        else
        {
            int? effectiveSeason = store.ResolveEffectiveSeason(info.ParentIndexNumber, info.SeriesProviderIds);
            if (shokoCloverwayOnly && isShoko && effectiveSeason is 1 or 2)
            {
                return Task.FromResult(result);
            }

            entry = store.FindEpisode(effectiveSeason, info.IndexNumber, info.Path, useDubNumbering);
        }

        if (entry is null)
        {
            return Task.FromResult(result);
        }

        var episode = new Episode
        {
            Name = entry.Title,
            IndexNumber = info.IndexNumber,
            ParentIndexNumber = info.ParentIndexNumber,
        };

        if (overrideOverview && !string.IsNullOrWhiteSpace(entry.Overview))
        {
            episode.Overview = entry.Overview;
        }

        result.Item = episode;
        result.HasMetadata = true;
        return Task.FromResult(result);
    }

    public Task<IEnumerable<RemoteSearchResult>> GetSearchResults(EpisodeInfo searchInfo, CancellationToken cancellationToken)
    {
        var results = new List<RemoteSearchResult>();
        var store = DubMetadataStore.Instance;

        if (!store.IsSailorMoonSeries(searchInfo.SeriesProviderIds, searchInfo.Path))
        {
            return Task.FromResult<IEnumerable<RemoteSearchResult>>(results);
        }

        bool useDubNumbering = Plugin.Instance?.Configuration.UseDubEpisodeNumbering ?? false;
        var entry = store.FindEpisode(searchInfo.ParentIndexNumber, searchInfo.IndexNumber, searchInfo.Path, useDubNumbering);
        if (entry is not null)
        {
            results.Add(new RemoteSearchResult
            {
                Name = entry.Title,
                Overview = entry.Overview,
                IndexNumber = entry.Episode,
                ParentIndexNumber = entry.Season,
                SearchProviderName = Name,
            });
        }

        return Task.FromResult<IEnumerable<RemoteSearchResult>>(results);
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
    {
        throw new NotSupportedException("Images are delegated to TVDB/TMDB providers.");
    }
}
