#!/usr/bin/env python3
"""
Generate Kodi/Jellyfin/Plex/Emby-compatible .nfo sidecars for the 1990s DiC & Cloverway
English dubs of Sailor Moon (Seasons 1-4) from data/sailor-moon-dub.json.

Zero external dependencies (Python 3 stdlib only).
"""
import argparse
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

VIDEO_EXTS = {".mkv", ".mp4", ".avi", ".m4v", ".mov", ".ts"}
SE_RE = re.compile(r"[Ss](\d{1,2})[Ee](\d{1,3})")
DIC_HINT_RE = re.compile(r"\b(?:DiC|CWi)\s*(\d{1,3})\b", re.IGNORECASE)


def load_dataset(json_path: str) -> dict:
    with open(json_path, encoding="utf-8") as f:
        return json.load(f)


def build_indexes(dataset: dict):
    by_tvdb = {}
    by_dub_abs = {}
    by_dub_season = {}
    per_season = {}

    for ep in sorted(dataset["episodes"], key=lambda x: x["dubEpisode"]):
        s, e, d = ep["season"], ep["episode"], ep["dubEpisode"]
        by_tvdb[(s, e)] = ep
        if "episodeEnd" in ep:
            for extra in range(e + 1, ep["episodeEnd"] + 1):
                by_tvdb[(s, extra)] = ep
        by_dub_abs[d] = ep
        per_season[s] = per_season.get(s, 0) + 1
        by_dub_season[(s, per_season[s])] = ep

    return by_tvdb, by_dub_abs, by_dub_season


def main() -> int:
    default_json = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "data",
        "sailor-moon-dub.json",
    )

    parser = argparse.ArgumentParser(
        description="Generate Sailor Moon DiC & Cloverway dub .nfo sidecars."
    )
    parser.add_argument("media_dir", help="Path to your Sailor Moon series directory")
    parser.add_argument(
        "--dataset",
        default=default_json,
        help="Path to sailor-moon-dub.json (default: bundled data/sailor-moon-dub.json)",
    )
    parser.add_argument(
        "--numbering",
        choices=["tvdb", "dic"],
        default="tvdb",
        help="Episode numbering scheme of your files: 'tvdb' (default, uncut S##E##) or 'dic' (broadcast order)",
    )
    parser.add_argument(
        "--titles-only",
        action="store_true",
        help="Only write/lock episode titles, leaving descriptions to your media server's scraper",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Print planned .nfo writes without modifying any files",
    )
    args = parser.parse_args()

    if not os.path.isdir(args.media_dir):
        print(f"Error: directory not found: {args.media_dir}", file=sys.stderr)
        return 1

    dataset = load_dataset(args.dataset)
    by_tvdb, by_dub_abs, by_dub_season = build_indexes(dataset)

    matched = 0
    skipped = 0

    for dirpath, dirnames, filenames in os.walk(args.media_dir):
        dirnames.sort()
        for fn in sorted(filenames):
            ext = os.path.splitext(fn)[1].lower()
            if ext not in VIDEO_EXTS:
                continue

            entry = None
            m_hint = DIC_HINT_RE.search(fn)
            if m_hint:
                entry = by_dub_abs.get(int(m_hint.group(1)))

            m_se = SE_RE.search(fn)
            if entry is None and m_se:
                s_num, e_num = int(m_se.group(1)), int(m_se.group(2))
                lookup = by_dub_season if args.numbering == "dic" else by_tvdb
                entry = lookup.get((s_num, e_num))

            if entry is None:
                skipped += 1
                if args.dry_run:
                    print(f"[SKIP]  {os.path.relpath(os.path.join(dirpath, fn), args.media_dir)}")
                continue

            nfo_path = os.path.splitext(os.path.join(dirpath, fn))[0] + ".nfo"
            s_out = int(m_se.group(1)) if m_se else entry["season"]
            e_out = int(m_se.group(2)) if m_se else entry["episode"]

            if args.dry_run:
                print(
                    f"[MATCH] S{s_out:02d}E{e_out:02d} ({entry['dubStudio']} #{entry['dubEpisode']:03d}) -> "
                    f"{entry['title']!r} ({os.path.basename(nfo_path)})"
                )
            else:
                root = ET.Element("episodedetails")
                ET.SubElement(root, "title").text = entry["title"]
                ET.SubElement(root, "season").text = str(s_out)
                ET.SubElement(root, "episode").text = str(e_out)
                if not args.titles_only:
                    ET.SubElement(root, "plot").text = entry["overview"]
                    ET.SubElement(root, "lockedfields").text = "Name|Overview"
                else:
                    ET.SubElement(root, "lockedfields").text = "Name"
                ET.indent(root, space="  ")
                xml_bytes = (
                    b'<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n'
                    + ET.tostring(root, encoding="utf-8")
                    + b"\n"
                )
                with open(nfo_path, "wb") as out:
                    out.write(xml_bytes)

            matched += 1

    mode = "Dry-run complete" if args.dry_run else "Done"
    print(f"{mode}: {matched} matched, {skipped} skipped (uncut/unmatched).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
