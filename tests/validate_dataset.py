#!/usr/bin/env python3
"""Validate data/sailor-moon-dub.json schema, completeness, and dub terminology."""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA_PATH = os.path.join(ROOT, "data", "sailor-moon-dub.json")

FORBIDDEN_JP_NAMES = re.compile(
    r"\b("
    r"Usagi|Mamoru|Ami|Rei|Makoto|Minako|Chibiusa|Chibi-Usa|"
    r"Haruka|Michiru|Setsuna|Naru|Umino|Shingo|Motoki|Unazuki|Yuichiro|"
    r"Jadeite|Nephrite|Kunzite|Metalia|Metallia|"
    r"Ail|Seijuro|Natsumi|Demande|Saphir|Esmeraude|Koan|Berthier|Calaveras|Petz|"
    r"Kaolinite|Tellu|Viluy|Sailor Senshi|Sailor Guardians|Dark Kingdom|Black Moon|Black Lady"
    r")\b"
)


def main() -> int:
    with open(DATA_PATH, encoding="utf-8") as f:
        data = json.load(f)

    assert data["series"]["tvdbId"] == "78500", "Expected TVDB ID 78500"
    seasons = data["seasons"]
    episodes = data["episodes"]
    movies = data["movies"]

    assert len(seasons) == 4, f"Expected 4 seasons, got {len(seasons)}"
    assert len(episodes) == 159, f"Expected 159 episodes, got {len(episodes)}"
    assert len(movies) == 3, f"Expected 3 movies, got {len(movies)}"

    expected_per_season = {1: 40, 2: 42, 3: 38, 4: 39}
    counts = {1: 0, 2: 0, 3: 0, 4: 0}
    seen_tvdb = set()
    seen_dub = set()
    leaks = []

    for ep in episodes:
        s = ep["season"]
        e = ep["episode"]
        d = ep["dubEpisode"]
        studio = ep["dubStudio"]
        title = ep["title"].strip()
        overview = ep["overview"].strip()

        assert s in expected_per_season, f"Invalid season: {s}"
        assert studio == ("DiC" if s in (1, 2) else "Cloverway"), f"Studio mismatch on S{s:02d}E{e:02d}"
        assert title, f"Empty title on S{s:02d}E{e:02d}"
        assert len(overview) >= 40, f"Overview too short on S{s:02d}E{e:02d}: {overview!r}"
        assert "moreless" not in overview.lower(), f"Scraping artifact 'moreless' in S{s:02d}E{e:02d}"
        assert overview.endswith((".", "!", "?", '"', "'", ")")), (
            f"Unexpected overview ending on S{s:02d}E{e:02d}: {overview[-30:]!r}"
        )
        assert (s, e) not in seen_tvdb, f"Duplicate TVDB key S{s:02d}E{e:02d}"
        assert d not in seen_dub, f"Duplicate dubEpisode {d}"

        seen_tvdb.add((s, e))
        seen_dub.add(d)
        counts[s] += 1

        for field_name, text in [("title", title), ("overview", overview)]:
            m = FORBIDDEN_JP_NAMES.findall(text)
            if m:
                leaks.append((f"S{s:02d}E{e:02d}.{field_name}", m))

    assert counts == expected_per_season, f"Season counts mismatch: {counts} != {expected_per_season}"
    assert seen_dub == set(range(1, 160)), "dubEpisode numbers must be contiguous 1..159"

    for mv in movies:
        assert mv["title"].strip() and len(mv["overview"].strip()) >= 40
        assert "moreless" not in mv["overview"].lower(), f"Scraping artifact 'moreless' in movie {mv['title']}"
        m = FORBIDDEN_JP_NAMES.findall(mv["overview"])
        if m:
            leaks.append((f"movie:{mv['title']}", m))

    for sn in seasons:
        assert sn["name"].strip() and len(sn["overview"].strip()) >= 30
        assert "moreless" not in sn["overview"].lower(), f"Scraping artifact 'moreless' in season {sn['season']}"
        m = FORBIDDEN_JP_NAMES.findall(sn["overview"])
        if m:
            leaks.append((f"season:{sn['season']}", m))

    if leaks:
        print("FAILED: Japanese/VIZ terminology leaks found:", leaks, file=sys.stderr)
        return 1

    print(
        f"OK: Validated {len(seasons)} seasons, {len(episodes)} episodes "
        f"(S1={counts[1]}, S2={counts[2]}, S3={counts[3]}, S4={counts[4]}), "
        f"{len(movies)} movies — 0 schema errors, 0 terminology leaks."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
