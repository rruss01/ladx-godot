using Godot;

public partial class MiniMoldorm : MoldormBase
{
	private static readonly int[] HeadFrames = { 3, 3, 5, 5, 0, 0, 4, 4, 2, 2, 6, 6, 1, 1, 7, 7 };

	private const int HistorySize = 32;
	private const int MiddleLag = 9;
	private const int TailLag = 16;

	private readonly Vector2[] _history = new Vector2[HistorySize];
	private int _head;
	private int _filled;
	private Node2D _middle, _tail;

	protected override int SteerEveryTicks => 4;

	public MiniMoldorm()
	{
		MaxHealth = 2;
		ContactDamage = 1;
	}

	public override void _Ready()
	{
		base._Ready();
		_middle = GetNodeOrNull<Node2D>("Middle");
		_tail = GetNodeOrNull<Node2D>("Tail");
		if (_middle != null) _middle.TopLevel = true;
		if (_tail != null) _tail.TopLevel = true;
		UpdateSegments();
	}

	protected override void Think()
	{
		CountDownTimers();

		if (IsRecoiling)
			_filled = 0;

		_head = (_head + 1) % HistorySize;
		_history[_head] = GlobalPosition;
		_filled = Mathf.Min(_filled + 1, HistorySize);

		if (!IsRecoiling)
			Crawl();

		UpdateSegments();
	}

	private void UpdateSegments()
	{
		PlaceSegment(_middle, MiddleLag);
		PlaceSegment(_tail, TailLag);
	}

	private void PlaceSegment(Node2D segment, int lag)
	{
		if (segment == null)
			return;
		segment.Visible = _filled > lag;
		segment.GlobalPosition = _history[(_head - lag + HistorySize) % HistorySize];
	}

	protected override void ShowHead(int angle)
	{
		if (Sprite != null)
			Sprite.Frame = HeadFrames[angle];
	}
}
