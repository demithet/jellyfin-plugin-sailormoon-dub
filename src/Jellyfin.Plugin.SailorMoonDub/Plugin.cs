using System;
using System.Collections.Generic;
using Jellyfin.Plugin.SailorMoonDub.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.SailorMoonDub;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public override string Name => "Sailor Moon (DiC & Cloverway Dub)";

    public override Guid Id => Guid.Parse("b6c4e8a1-3f72-4d95-9e21-8a4c7d0f5b12");

    public override string Description =>
        "Provides authentic 1990s DiC & Cloverway English dub episode titles, season labels, and dub-named descriptions for Sailor Moon (Seasons 1-4).";

    public static Plugin? Instance { get; private set; }

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return new[]
        {
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configPage.html",
            },
        };
    }
}
