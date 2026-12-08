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

public sealed class SailorMoonSeasonProvider : IRemoteMetadataProvider<Season, SeasonInfo>, IHasOrder
{
    public string Name => "Sailor Moon (DiC & Cloverway Dub)";

    public int Order => 1;

    public Task<MetadataResult<Season>> GetMetadata(SeasonInfo info, CancellationToken cancellationToken)
    {
        var result = new MetadataResult<Season> { HasMetadata = false };
        var config = Plugin.Instance?.Configuration;
        if (config is { IncludeSeasonMetadata: false })
        {
            return Task.FromResult(result);
        }

        var store = DubMetadataStore.Instance;
        if (!store.IsSailorMoonSeries(info.SeriesProviderIds, info.Path) || !info.IndexNumber.HasValue)
        {
            return Task.FromResult(result);
        }

        bool shokoCloverwayOnly = config?.ShokoCloverwayOnly ?? true;
        int? effectiveSeason = store.ResolveEffectiveSeason(info.IndexNumber, info.SeriesProviderIds);
        if (!effectiveSeason.HasValue)
        {
            return Task.FromResult(result);
        }

        if (shokoCloverwayOnly && store.IsShokoSeries(info.SeriesProviderIds) && effectiveSeason.Value is 1 or 2)
        {
            return Task.FromResult(result);
        }

        var entry = store.FindSeason(effectiveSeason.Value);
        if (entry is null)
        {
            return Task.FromResult(result);
        }

        result.Item = new Season
        {
            Name = entry.Name,
            IndexNumber = info.IndexNumber.Value,
            Overview = (config?.OverrideOverview ?? true) ? entry.Overview : null,
        };
        result.HasMetadata = true;
        return Task.FromResult(result);
    }

    public Task<IEnumerable<RemoteSearchResult>> GetSearchResults(SeasonInfo searchInfo, CancellationToken cancellationToken)
    {
        return Task.FromResult<IEnumerable<RemoteSearchResult>>(Array.Empty<RemoteSearchResult>());
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
    {
        throw new NotSupportedException("Images are delegated to TVDB/TMDB providers.");
    }
}
