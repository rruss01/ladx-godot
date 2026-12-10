using Godot;
using System.Collections.Generic;

public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	[Signal] public delegate void FlagChangedEventHandler(string key);

	private readonly HashSet<string> _flags = [];
	private readonly Dictionary<string, int> _flagValues = [];
	
	// Called when the node enters the scene tree for the first time.
	public override void _EnterTree() => Instance = this;


	public bool Has(string key) => !string.IsNullOrEmpty(key) && _flags.Contains(key);
	
	public void Set(string key) {
		if (string.IsNullOrEmpty(key)) return; 
		if (_flags.Add(key)) EmitSignal(SignalName.FlagChanged, key);
	}

	public void Clear(string key)
	{
		if (_flags.Remove(key)) EmitSignal(SignalName.FlagChanged, key);
	}

	public int GetInt(string key, int fallback = 0) =>
		_flagValues.TryGetValue(key, out int v) ? v : fallback;

	public void SetInt(string key, int value)
	{
		if (_flagValues.TryGetValue(key, out int old) && old == value) return;
		_flagValues[key] = value;
		EmitSignal(SignalName.FlagChanged, key);
	}

	public string[] FlagList() => new List<string>(_flags).ToArray();
	public Dictionary<string, int> ValueTable() => new(_flagValues);

	public void Restore(IEnumerable<string> flags, Dictionary<string, int> values)
	{
		_flags.Clear();
		_flagValues.Clear();
		foreach (string f in flags) _flags.Add(f);
		foreach (var kv in values) _flagValues[kv.Key] = kv.Value;
	}
}
