using Godot;
using System.Collections.Generic;

// One node that owns the music. Everything else just says what SHOULD be playing;
// this node only changes the song when it is a different one, so crossing from one
// room into another room of the same region never restarts the music.
//
// Setup: add as a child of the Game root, fill in Tracks and Scroller.
//   * MapManager calls EnterMap(map, room) every time a map scene loads. The map decides:
//       - MapInfo.MusicRegions set  -> the song follows the room (any map, not just the overworld)
//       - otherwise                 -> MapInfo.Music plays everywhere on that map
//   * Code that just wants one fixed song can still call EnterMap(MusicTrack.Cave).
//
// Loops: tick "Loop" on each music file's Import tab (ogg/mp3/wav), or let the
// code below set it for streams that support it.
public partial class MusicManager : Node
{
	public static MusicManager Instance { get; private set; }

	[Export] public Godot.Collections.Array<MusicEntry> Tracks { get; set; } = new();
	[Export] public ScreenScroller Scroller { get; set; }

	[Export] public float FadeSeconds { get; set; } = 0.4f;

	public MusicTrack Current { get; private set; } = MusicTrack.None;
	public bool JingleActive => _jingleActive;

	private readonly Dictionary<MusicTrack, AudioStream> _streams = new();
	private AudioStreamPlayer _player;
	private Tween _fade;
	private AudioStreamPlayer _jingle;
	private bool _jingleActive;
	private AudioStream _queued;
	private bool _hasQueued;
	private AudioStream _fadingTo;
	private MusicTrack _baseTrack;
	private MusicTrack _bossTrack;
	private bool _afterBoss;

	private const string Sword1Path = "res://items/data/sword1.tres";
	private const string Sword2Path = "res://items/data/sword2.tres";

	// The loaded map's region table (null = this map has a single song) and the room the
	// table's picture starts at. These replace the old "_overworld" bool: instead of
	// remembering "are we on THE overworld", we remember "which table is active".
	private MusicRegions _regions;
	private Vector2I _origin;

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		foreach (MusicEntry e in Tracks)
			if (e != null && e.Stream != null)
				_streams[e.Track] = e.Stream;
		
		_jingle = new AudioStreamPlayer { Bus = "Music" };
		_jingle.Finished += OnJingleFinished;
		AddChild(_jingle);
		
		_player = new AudioStreamPlayer { Bus = "Master" };
		_player.Finished += OnSongFinished;
		AddChild(_player);

		if (Scroller != null)
			Scroller.RoomChanged += OnRoomChanged;
	}

	private void SetBase(MusicTrack track)
	{
		_baseTrack = track;
		Resolve();
	}

	public void SetBossMusic(MusicTrack track)
	{
		if (_bossTrack == track)
			return;
		_bossTrack = track;
		Resolve();
	}

	public void BeginAfterBoss()
	{
		_afterBoss = true;
		Resolve();
	}

	public void EndAfterBoss()
	{
		_afterBoss = false;
		Resolve();
	}

	private void Resolve()
	{
		if (_bossTrack != MusicTrack.None)
			Play(_bossTrack);
		else if (_afterBoss)
			Play(MusicTrack.AfterBoss);
		else
			Play(_baseTrack);
	}

	private static bool HasSword()
	{
		Inventory inv = Inventory.Instance;
		return inv != null
			&& (inv.Has(GD.Load<ItemData>(Sword1Path)) || inv.Has(GD.Load<ItemData>(Sword2Path)));
	}

	private void OnSongFinished()
	{
		if (Current != MusicTrack.OverworldIntro)
			return;

		Current = MusicTrack.Overworld;
		_streams.TryGetValue(MusicTrack.Overworld, out AudioStream overworld);
		Start(overworld);
	}

	public void PlayJingle(AudioStream jingle)
	{
		if (jingle == null) return;
		if (_fade != null && _fade.IsValid() && _fade.IsRunning())
		{
			_queued = _fadingTo;
			_hasQueued = true;
		}
		_fade?.Kill();
		_player.VolumeDb = 0f;          // a fade might have been mid-way
		_player.StreamPaused = true;    // remembers the playback position
		_jingle.Stream = jingle;
		_jingle.Play();
		_jingleActive = true;
	}
	
	private void OnJingleFinished()
	{
		_jingleActive = false;
		if (_hasQueued) { _hasQueued = false; Start(_queued); } 
		else _player.StreamPaused = false; // pick up where we left off
	}

	public override void _ExitTree()
	{
		if (Instance == this)
			Instance = null;
		if (IsInstanceValid(Scroller))
			Scroller.RoomChanged -= OnRoomChanged;
	}

	// Call when a map loads. 'room' is the room the player is ARRIVING in (the scroller
	// hasn't moved there yet).
	public void EnterMap(MapInfo map, Vector2I room)
	{
		_regions = map.MusicRegions;
		_origin = map.MinRoom;
		_bossTrack = MusicTrack.None;
		if (map.DungeonId < 0)
			_afterBoss = false;
		SetBase(_regions != null ? TrackFor(room) : map.Music);
	}
	
	public void EnterMap(MusicTrack track)
	{
		_regions = null;
		_bossTrack = MusicTrack.None;
		SetBase(track);
	}
	
	private void OnRoomChanged(Vector2I room)
	{
		if (_regions != null)
			SetBase(TrackFor(room));
	}

	private MusicTrack TrackFor(Vector2I room)
	{
		if (_regions.SwordlessTrack != MusicTrack.None && !HasSword())
			return _regions.SwordlessTrack;

		return _regions.ForRoom(room, _origin);
	}

	// Does nothing if this song is already the one playing.
	public void Play(MusicTrack track, bool fade = true)
	{
		if (track == Current)
			return;
		if (track == MusicTrack.Overworld && Current == MusicTrack.OverworldIntro)
			return;

		Current = track;
		_fade?.Kill();

		AudioStream next = null;
		if (track != MusicTrack.None && !_streams.TryGetValue(track, out next))
			GD.PushWarning($"MusicManager: no stream assigned for {track}.");

		if (_jingleActive) { _queued = next; _hasQueued = true; return; }

		if (!fade)
		{
			Start(next);
			return;
		}

		_fadingTo = next;
		_fade = CreateTween();
		if (_player.Playing && FadeSeconds > 0f)
			_fade.TweenProperty(_player, "volume_db", -40f, FadeSeconds);

		_fade.TweenCallback(Callable.From(() => Start(next)));
	}

	private void Start(AudioStream stream)
	{
		_player.Stop();
		_player.VolumeDb = 0f;

		if (stream == null)
			return;

		bool loop = Current != MusicTrack.OverworldIntro;
		switch (stream)
		{
			case AudioStreamOggVorbis ogg: ogg.Loop = loop; break;
			case AudioStreamMP3 mp3: mp3.Loop = loop; break;
			case AudioStreamWav wav:
				wav.LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
				break;
		}

		_player.Stream = stream;
		_player.Play();
	}
}
