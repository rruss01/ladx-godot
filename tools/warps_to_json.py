"""
Moves warp data out of the map scenes into one JSON file per map, and checks it.

Run from the project root:

    python3 tools/warps_to_json.py            export every scene's warps, then check them
    python3 tools/warps_to_json.py --check    only check the JSON files (run after hand edits)
    python3 tools/warps_to_json.py --strip    also delete the warps from the scenes and point
                                              each MapInfo at its JSON file. Only once MapInfo
                                              can load WarpTable, or the game loses its doors.

Output: maps/data/<map>-warps.json, next to the map's other data files.

One warp per line, so a whole map fits on screen and git shows exactly which warp changed:

    {"name": "Warp_A2_marin_house", "room": [2, 10], "area": [80, 64, 16, 16], "to": "interiors", "toRoom": [0, 0], "toPos": [80, 124]}

  name     what the warp was called in the scene. Only for you: the game ignores it.
  room     the room the trigger is in.
  area     the trigger rectangle, x, y, width, height, in pixels from that room's top-left.
  to       the destination MAP, not a file path: "interiors" means res://maps/interiors.tscn.
           Short names survive a folder move; the loader is the one place that builds the path.
  toRoom   the room Link arrives in.
  toPos    where Link lands, in pixels from that room's top-left.
  sound / silent   only written when set ("sound" is the audio file's name, without folder).

Why the check matters: a typo in JSON isn't caught by the Inspector, it just sends Link
nowhere when he walks through that door. The check catches the common mistakes:
a "to" map that doesn't exist, a room outside the map, a trigger or landing outside the room.
"""
import json
import os
import re
import sys

MAPS = "maps"
DATA = "maps/data"
ROOM_W, ROOM_H = 160, 128

# Scenes that were renamed or merged. A warp still naming the old file is broken until
# it's fixed; these are applied during export and reported, so nothing changes silently.
# Old name -> new name, or (old name, old room) -> (new name, new room).
RENAMED = {
    "caves_interiors": "caves",
}
MOVED_ROOMS = {
    # The cave below Richard's villa pointed at the old South of the Village scene's (0, 0),
    # which was house IndoorsBFE. The villa, IndoorsBC7, is at (2, 3) in interiors.
    ("south_of_the_village_interiors", (0, 0)): ("interiors", (2, 3)),
}

WARP_RE = re.compile(r'\[sub_resource type="Resource" id="([^"]+)"\]\n(.*?)\n\n', re.S)


def vec(body, key, default=(0, 0)):
    """Godot leaves a property out of the file while it has its default value."""
    m = re.search(rf"(?m)^{key} = Vector2i\((-?\d+), (-?\d+)\)", body)
    return [int(m[1]), int(m[2])] if m else list(default)


def scene_info():
    """Every map scene: its uid (warps may name a scene by uid instead of path) and its room range."""
    info = {}
    for f in sorted(os.listdir(MAPS)):
        if not f.endswith(".tscn"):
            continue
        text = open(f"{MAPS}/{f}").read()
        uid = re.search(r'^\[gd_scene[^\]]*uid="([^"]+)"', text)
        info[f[:-5]] = {
            "uid": uid.group(1) if uid else None,
            "min": vec(text, "MinRoom"),
            "max": vec(text, "MaxRoom"),
            "text": text,
        }
    return info


def map_name(dest, info):
    """'res://maps/x.tscn' or 'uid://...' -> 'x'."""
    if dest.startswith("uid://"):
        for name, i in info.items():
            if i["uid"] == dest:
                return name
        return dest  # unknown uid: kept so the check reports it
    return os.path.basename(dest)[:-5] if dest.endswith(".tscn") else dest


def audio_paths(text):
    return {m[1]: m[0] for m in re.findall(r'\[ext_resource type="AudioStream[^"]*"[^\]]*path="([^"]+)" id="([^"]+)"', text)}


def export(info, notes):
    written = {}
    for name, i in info.items():
        text = i["text"]
        sounds = audio_paths(text)
        warps = []
        for wid, body in WARP_RE.findall(text):
            if "DestinationMap" not in body:
                continue
            area = re.search(r"(?m)^Area = Rect2i\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)", body)
            w = {
                "name": re.sub(r"_\d+$", "", wid),
                "room": vec(body, "Room"),
                "area": [int(x) for x in area.groups()] if area else [0, 0, 16, 16],
                "to": map_name(re.search(r'(?m)^DestinationMap = "([^"]*)"', body).group(1), info),
                "toRoom": vec(body, "DestinationRoom"),
                "toPos": vec(body, "DestinationScreenPosition", (80, 64)),
            }
            if w["to"] in RENAMED:
                notes.append(f"{name}: '{w['to']}' -> '{RENAMED[w['to']]}'")
                w["to"] = RENAMED[w["to"]]
            moved = MOVED_ROOMS.get((w["to"], tuple(w["toRoom"])))
            if moved:
                notes.append(f"{name}: {w['name']} went to {w['to']} {w['toRoom']}, now {moved[0]} {list(moved[1])}")
                w["to"], w["toRoom"] = moved[0], list(moved[1])
            snd = re.search(r'(?m)^Sound = ExtResource\("([^"]+)"\)', body)
            if snd:
                w["sound"] = os.path.splitext(os.path.basename(sounds.get(snd.group(1), snd.group(1))))[0]
            if re.search(r"(?m)^Silent = true", body):
                w["silent"] = True
            warps.append(w)
        if not warps:
            continue
        # Sorted by room (row, then column), so warps that sit together are listed together.
        warps.sort(key=lambda w: (w["room"][1], w["room"][0], w["area"][1], w["area"][0]))
        path = f"{DATA}/{name}-warps.json"
        with open(path, "w") as f:
            f.write("[\n" + ",\n".join("  " + json.dumps(w) for w in warps) + "\n]\n")
        written[name] = len(warps)
    return written


def check(info):
    """Returns a list of problems in every maps/data/*-warps.json."""
    problems = []
    for f in sorted(os.listdir(DATA)):
        if not f.endswith("-warps.json"):
            continue
        src = f[: -len("-warps.json")]
        try:
            warps = json.load(open(f"{DATA}/{f}"))
        except json.JSONDecodeError as e:
            problems.append(f"{f}: not valid JSON ({e})")
            continue
        for n, w in enumerate(warps):
            label = f"{f} #{n + 1} {w.get('name', '')}".rstrip()
            missing = [k for k in ("room", "area", "to", "toRoom", "toPos") if k not in w]
            if missing:
                problems.append(f"{label}: missing {', '.join(missing)}")
                continue
            if src in info and not inside(w["room"], info[src]):
                problems.append(f"{label}: room {w['room']} is outside {src} ({info[src]['min']} to {info[src]['max']})")
            x, y, wd, ht = w["area"]
            if x < 0 or y < 0 or x + wd > ROOM_W or y + ht > ROOM_H or wd <= 0 or ht <= 0:
                problems.append(f"{label}: area {w['area']} doesn't fit in a {ROOM_W}x{ROOM_H} room")
            if w["to"] not in info:
                problems.append(f"{label}: map '{w['to']}' doesn't exist (no maps/{w['to']}.tscn)")
            elif not inside(w["toRoom"], info[w["to"]]):
                problems.append(f"{label}: toRoom {w['toRoom']} is outside {w['to']} "
                                f"({info[w['to']]['min']} to {info[w['to']]['max']})")
            px, py = w["toPos"]
            if not (0 <= px <= ROOM_W and 0 <= py <= ROOM_H):
                problems.append(f"{label}: toPos {w['toPos']} is outside the room")
    return problems


def inside(room, i):
    return i["min"][0] <= room[0] <= i["max"][0] and i["min"][1] <= room[1] <= i["max"][1]


def strip(info):
    """Deletes the warp sub-resources from each scene and sets WarpTable instead."""
    for name, i in info.items():
        if not os.path.exists(f"{DATA}/{name}-warps.json"):
            continue
        text = i["text"]
        ids = [wid for wid, body in WARP_RE.findall(text) if "DestinationMap" in body]
        for wid in ids:
            text = re.sub(rf'\[sub_resource type="Resource" id="{re.escape(wid)}"\]\n.*?\n\n', "", text, flags=re.S)
        text = re.sub(r"(?m)^Warps = .*$", f'WarpTable = "res://{DATA}/{name}-warps.json"', text)
        # The WarpData script is no longer used by this scene.
        text = re.sub(r'(?m)^\[ext_resource type="Script"[^\]]*path="res://engine/WarpData.cs"[^\]]*\]\n', "", text)
        open(f"{MAPS}/{name}.tscn", "w").write(text)
        print(f"  stripped {len(ids)} warps from {name}.tscn")


def main():
    args = set(sys.argv[1:])
    info = scene_info()
    if "--check" not in args:
        notes = []
        written = export(info, notes)
        for name, n in written.items():
            print(f"{DATA}/{name}-warps.json: {n} warps")
        # Renames are counted, the rest listed one by one.
        counts = {}
        for line in notes:
            counts[line] = counts.get(line, 0) + 1
        for line, n in counts.items():
            print(f"  fixed: {line}" + (f"  ({n} warps)" if n > 1 else ""))
    problems = check(info)
    print(f"check: {len(problems)} problem(s)")
    for p in problems:
        print("  !", p)
    if "--strip" in args:
        if problems:
            print("not stripping: fix the problems above first")
        else:
            strip(info)


if __name__ == "__main__":
    main()
