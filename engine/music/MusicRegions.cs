using Godot;
using System.Collections.Generic;

// "Which song plays in which room" for ONE map, stored as data on the map instead of
// hard-coded in a class. One letter per room, one text row per row of rooms, row 0 at the top.

[GlobalClass]
public partial class MusicRegions : Resource
{
	// Used for any room outside the grid and for any letter missing from the Legend.
	[Export] public MusicTrack Default { get; set; } = MusicTrack.None;

	// Original: until Link finds the sword the whole overworld plays one song.
	// Set this on the overworld's table only; leave None everywhere else.
	[Export] public MusicTrack SwordlessTrack { get; set; } = MusicTrack.None;

	[Export(PropertyHint.MultilineText)]
	public string Grid
	{
		get => _grid;
		set { _grid = value; _rows = null; }
	}

	[Export]
	public Godot.Collections.Array<MusicRegionEntry> Legend
	{
		get => _legend;
		set { _legend = value; _tracks = null; }
	}

	private string _grid = "";
	private Godot.Collections.Array<MusicRegionEntry> _legend = new();

	// Parsed lazily and thrown away whenever Grid or Legend is edited, so changing them
	// in the Inspector while the game runs still works.
	private string[] _rows;
	private Dictionary<char, MusicTrack> _tracks;

	// 'room' is an absolute room coordinate (from ScreenScroller.RoomChanged);
	// 'origin' is the map's MinRoom (should always be 0,0).
	public MusicTrack ForRoom(Vector2I room, Vector2I origin)
	{
		_rows ??= Grid.Split('\n', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);

		if (_tracks == null)
		{
			_tracks = new Dictionary<char, MusicTrack>();
			foreach (MusicRegionEntry e in Legend)
				if (e != null && !string.IsNullOrEmpty(e.Letter))
					_tracks[e.Letter[0]] = e.Track;
		}

		int col = room.X - origin.X;
		int row = room.Y - origin.Y;

		if (row < 0 || row >= _rows.Length || col < 0 || col >= _rows[row].Length)
			return Default;

		return _tracks.TryGetValue(_rows[row][col], out MusicTrack track) ? track : Default;
	}
}
