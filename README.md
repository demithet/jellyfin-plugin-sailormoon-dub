# Sailor Moon (DiC & Cloverway Dub) — Metadata Plugin & NFO Generator

Offline, zero-API metadata for the classic 1990s **DiC & Cloverway English dubs of *Sailor Moon*** (Seasons 1–4, all 159 dubbed episodes + 3 movies).

Major metadata providers (TheTVDB, TMDB, AniDB, Wikipedia) standardized *Sailor Moon* on the 2014 VIZ/Japanese uncut episode titles and names (*Usagi*, *Mamoru*, *Rei*, *Sailor Guardians*). This project restores authentic 90s dub titles (*Serena Times Two*, *A Charmed Life*, *Star Struck, Bad Luck*, *Hello, Sailor Mini Moon*) and dub-terminology descriptions (*Serena*, *Darien*, *Amy*, *Raye*, *Lita*, *Mina*, *Rini*, *Amara*, *Michelle*, *Trista*, *Sailor Scouts*, *Negaverse*, *Negamoon*, *Heart Snatchers*) while letting TheTVDB/TMDB keep handling posters, backdrops, cast, air dates, and episode thumbnails.

---

## Option 1: Jellyfin Plugin (Recommended for Jellyfin 12.x)

The plugin embeds `data/sailor-moon-dub.json` directly inside the DLL — **zero external API calls** and immune to upstream API rot.

### Install via Jellyfin Plugin Catalog
1. Open **Jellyfin Dashboard → Plugins → Repositories** and add:
   ```text
   https://raw.githubusercontent.com/demithet/jellyfin-plugin-sailormoon-dub/main/manifest.json
   ```
2. Go to **Catalog → Anime → Sailor Moon (DiC & Cloverway Dub)**, click **Install**, and restart Jellyfin.
3. Open **Dashboard → Libraries → [Your Anime TVDB Library] → Manage Library**:
   - Under **Episode metadata downloaders** and **Season metadata downloaders**, enable **Sailor Moon (DiC & Cloverway Dub)** and drag it **above TheTVDB**.
   - Leave **TheTVDB** enabled below it so artwork, episode thumbnails, air dates, and cast continue to populate automatically.
4. Refresh metadata on *Sailor Moon (1992)* (`Replace all metadata`, keeping existing images).

### Plugin Options
- **Override episode descriptions with dub names** *(default: on)* — turn off to override episode titles only.
- **Use DiC/Cloverway broadcast numbering** *(default: off)* — leave off for TVDB uncut numbering (`S01E01`–`S04E39`, where uncut `S02E21` is skipped by DiC and `S01E45-E46` is *Day of Destiny*); turn on if your Season 1–2 files are numbered sequentially by DiC broadcast order (`S01E01`–`E40`, `S02E01`–`E42`). Filenames containing `(DiC 54)` or `DiC 54` are automatically recognized in either mode.
- **Provide dub season names and overviews** *(default: on)* — labels Seasons 1–4 as *Sailor Moon*, *Sailor Moon R*, *Sailor Moon S*, and *Sailor Moon SuperS*.

> Other shows in the same library are completely unaffected: the provider only matches series with TVDB ID `78500`, TMDB ID `3570`, or `"Sailor Moon"` in the path (excluding *Sailor Moon Crystal*).

---

## Option 2: Universal NFO Generator (Plex, Emby, Kodi, Infuse, Jellyfin 10.x)

For media servers without a Jellyfin 12.x plugin — or if you prefer static `.nfo` sidecars — run the zero-dependency Python 3 script against your *Sailor Moon* directory:

```bash
# Preview matches without writing files
python3 tools/generate_nfo.py "/path/to/Sailor Moon (1992) [tvdbid-78500]" --dry-run

# Write .nfo sidecars (locks Name + Overview; artwork/thumbnails stay with TVDB)
python3 tools/generate_nfo.py "/path/to/Sailor Moon (1992) [tvdbid-78500]"

# Optional flags:
#   --numbering dic   Use DiC/Cloverway broadcast numbering instead of TVDB uncut S##E##
#   --titles-only     Only lock episode titles, leaving descriptions to your scraper
```

---

## Dataset (`data/sailor-moon-dub.json`)

- **Seasons 1–2 (DiC):** 82 episodes (`DiC 01–40` + `DiC 41–82`), accurately mapped to TVDB `78500` uncut numbering (accounting for skipped episodes `S01E02`, `S01E05`, `S01E06`, `S01E20`, `S01E42`, `S02E21`, and the merged finale `S01E45-E46` *Day of Destiny*).
- **Seasons 3–4 (Cloverway):** 77 episodes (`S03E01`–`S03E38` *Sailor Moon S* + `S04E01`–`S04E39` *Sailor Moon SuperS*).
- **Movies:** *The Promise of the Rose*, *Hearts in Ice*, and *Black Dream Hole*.
- **Source & Attribution:** Episode titles and descriptions preserved from the archived 2012–2015 TV.com community *Sailor Moon* episode guides via the Wayback Machine. Code and tooling are MIT-licensed.

## Development & Testing

```bash
# Validate dataset schema, episode counts, and dub terminology
python3 tests/validate_dataset.py

# Build and run .NET 10 xUnit tests
dotnet test -c Release
```
