using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.SailorMoonDub.Data;
using Jellyfin.Plugin.SailorMoonDub.Providers;
using MediaBrowser.Controller.Providers;
using Xunit;

namespace Jellyfin.Plugin.SailorMoonDub.Tests;

public class DubMetadataStoreTests
{
    [Fact]
    public void LoadsAllSeasonsEpisodesAndMovies()
    {
        var store = DubMetadataStore.Instance;
        Assert.Equal("78500", store.Series.TvdbId);
        Assert.Equal(4, store.AllSeasons.Count);
        Assert.Equal(159, store.AllEpisodes.Count);
        Assert.Equal(3, store.AllMovies.Count);
    }

    [Theory]
    [InlineData(1, 1, "A Moon Star is Born")]
    [InlineData(1, 41, "Tuxedo Unmasked")]
    [InlineData(1, 45, "Day of Destiny")]
    [InlineData(1, 46, "Day of Destiny")]
    [InlineData(2, 1, "The Return of Sailor Moon")]
    [InlineData(2, 14, "Serena Times Two")]
    [InlineData(2, 19, "A Charmed Life")]
    [InlineData(2, 43, "Follow The Leader")]
    [InlineData(3, 1, "Star Struck, Bad Luck")]
    [InlineData(3, 14, "Hello, Sailor Mini Moon")]
    [InlineData(4, 1, "Dreams Take Flight")]
    [InlineData(4, 39, "The Sweetest Dream")]
    public void FindsEpisodeByTvdbNumbering(int season, int episode, string expectedTitle)
    {
        var entry = DubMetadataStore.Instance.FindEpisode(season, episode, null, useDubNumbering: false);
        Assert.NotNull(entry);
        Assert.Equal(expectedTitle, entry!.Title);
        Assert.False(string.IsNullOrWhiteSpace(entry.Overview));
    }

    [Fact]
    public void SkippedUncutEpisodeReturnsNullInTvdbMode()
    {
        Assert.Null(DubMetadataStore.Instance.FindEpisode(2, 21, null, useDubNumbering: false));
        Assert.Null(DubMetadataStore.Instance.FindEpisode(1, 2, null, useDubNumbering: false));
    }

    [Fact]
    public void FindsEpisodeByFilenameDicHint()
    {
        var entry = DubMetadataStore.Instance.FindEpisode(
            2, 99, "/anime/Sailor Moon R - E14 (DiC 54) - Serena Times Two.mkv", useDubNumbering: false);
        Assert.NotNull(entry);
        Assert.Equal("Serena Times Two", entry!.Title);
    }

    [Fact]
    public void FindsEpisodeByDubInSeasonNumbering()
    {
        // In DiC broadcast order, S02E21 is "Naughty 'N' Nice" (TVDB S02E22)
        var entry = DubMetadataStore.Instance.FindEpisode(2, 21, null, useDubNumbering: true);
        Assert.NotNull(entry);
        Assert.Equal("Naughty 'N' Nice", entry!.Title);
    }

    [Fact]
    public async Task EpisodeProviderIgnoresOtherShows()
    {
        var provider = new SailorMoonEpisodeProvider();
        var info = new EpisodeInfo
        {
            ParentIndexNumber = 2,
            IndexNumber = 14,
            SeriesProviderIds = new Dictionary<string, string> { ["Tvdb"] = "76703" }, // Pokemon
            Path = "/data/Pokemon/Season 02/Pokemon - S02E14.mkv",
        };
        var result = await provider.GetMetadata(info, CancellationToken.None);
        Assert.False(result.HasMetadata);
    }

    [Fact]
    public async Task EpisodeProviderMatchesSailorMoonByTvdbId()
    {
        var provider = new SailorMoonEpisodeProvider();
        var info = new EpisodeInfo
        {
            ParentIndexNumber = 2,
            IndexNumber = 19,
            SeriesProviderIds = new Dictionary<string, string> { ["Tvdb"] = "78500" },
            Path = "/data/Sailor Moon/Season 02/Sailor Moon - S02E19.mkv",
        };
        var result = await provider.GetMetadata(info, CancellationToken.None);
        Assert.True(result.HasMetadata);
        Assert.Equal("A Charmed Life", result.Item.Name);
        Assert.Contains("Lita", result.Item.Overview);
        Assert.Contains("Mina", result.Item.Overview);
    }

    [Fact]
    public async Task EpisodeProviderMatchesShokoGroupCloverwayAndSkipsDicSeasons()
    {
        var provider = new SailorMoonEpisodeProvider();
        var shokoGroupIds = new Dictionary<string, string>
        {
            ["AniDB"] = "2539",
            ["Shoko Group"] = "29",
            ["Shoko Series"] = "38",
        };

        // Season 3 (Sailor Moon S) -> matched
        var s3 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 3,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
        }, CancellationToken.None);
        Assert.True(s3.HasMetadata);
        Assert.Equal("Star Struck, Bad Luck", s3.Item.Name);

        // Season 4 (Sailor Moon SuperS) -> matched
        var s4 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 4,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
        }, CancellationToken.None);
        Assert.True(s4.HasMetadata);
        Assert.Equal("Dreams Take Flight", s4.Item.Name);

        // Seasons 1 & 2 -> skipped by default when ShokoCloverwayOnly is true
        var s1 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 1,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
        }, CancellationToken.None);
        Assert.False(s1.HasMetadata);

        var s2 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 2,
            IndexNumber = 14,
            SeriesProviderIds = shokoGroupIds,
        }, CancellationToken.None);
        Assert.False(s2.HasMetadata);

        // Season 5 (Sailor Stars) & Specials -> untouched
        var s5 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 5,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
        }, CancellationToken.None);
        Assert.False(s5.HasMetadata);
    }

    [Fact]
    public async Task EpisodeProviderMatchesUngroupedShokoSailorMoonS()
    {
        var provider = new SailorMoonEpisodeProvider();
        var info = new EpisodeInfo
        {
            ParentIndexNumber = 1,
            IndexNumber = 14,
            SeriesProviderIds = new Dictionary<string, string>
            {
                ["AniDB"] = "2538",
                ["Shoko Series"] = "36",
            },
        };
        var result = await provider.GetMetadata(info, CancellationToken.None);
        Assert.True(result.HasMetadata);
        Assert.Equal("Hello, Sailor Mini Moon", result.Item.Name);
    }

    [Fact]
    public async Task EpisodeProviderMatchesShiftedShokoSuperSByAniDbEpisodeIdAndIgnoresMemorial()
    {
        var provider = new SailorMoonEpisodeProvider();
        var shokoGroupIds = new Dictionary<string, string>
        {
            ["AniDB"] = "2539",
            ["Shoko Group"] = "29",
            ["Shoko Series"] = "38",
        };

        // Shokofin shifted SuperS to Season 5, but AniDB episode ID 23301 is SuperS Ep 1
        var superS1 = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 5,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
            ProviderIds = new Dictionary<string, string> { ["AniDB"] = "23301" },
        }, CancellationToken.None);
        Assert.True(superS1.HasMetadata);
        Assert.Equal("Dreams Take Flight", superS1.Item.Name);

        // Shokofin placed Sailor Moon S Memorial at Season 4 Ep 1 (AniDB 119997) -> must NOT match SuperS Ep 1
        var memorial = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 4,
            IndexNumber = 1,
            SeriesProviderIds = shokoGroupIds,
            ProviderIds = new Dictionary<string, string> { ["AniDB"] = "119997" },
        }, CancellationToken.None);
        Assert.False(memorial.HasMetadata);
    }
}
