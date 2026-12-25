using Godot;
using System.Linq;

public partial class ThreeOfAKind : Enemy
{
	[Export] public AudioStream WrongSound { get; set; }
	[Export] public AudioStream SolvedSound { get; set; }

	private enum CardState { Walking, Pausing, Frozen }

	private static readonly string[] SuitDrops = { "heart", "rupee", "", "" };

	private const int WalkSpeed = 12;
	private const int PauseTicks = 32;
	private const int FrozenTicks = 64;
	private const int SuitChangeMask = 15;

	private CardState _state = CardState.Walking;
	private int _timer;
	private int _walkFrames;
	private string _drop = "";

	public int Suit { get; private set; }
	public bool IsReadyToCompare => _state == CardState.Frozen && _timer == 0;

	public ThreeOfAKind()
	{
		MaxHealth = 1;
		ContactDamage = 1;
	}

	protected override int DamageFrom(Weapon weapon) => 0;

	protected override void OnHarmlessHit(Vector2 source)
	{
		if (_state == CardState.Frozen)
			return;
		_state = CardState.Frozen;
		_timer = FrozenTicks;
		Speed = Vector2I.Zero;
		Intangible = true;
		Sfx.Play(HitSound);
	}

	protected override void Think()
	{
		if (_timer > 0)
			_timer--;

		Move(Speed);

		switch (_state)
		{
			case CardState.Walking:
				if (_timer == 0)
				{
					_timer = PauseTicks;
					Speed = Vector2I.Zero;
					_state = CardState.Pausing;
				}
				_walkFrames++;
				CycleSuit();
				break;

			case CardState.Pausing:
				if (_timer == 0)
				{
					_timer = 32 + Random(31);
					Speed = Directions[Random(3)] * WalkSpeed;
					_state = CardState.Walking;
				}
				CycleSuit();
				break;

			case CardState.Frozen:
				if (IsReadyToCompare && IsLeader())
					CompareCards();
				break;
		}
	}

	private void CycleSuit()
	{
		if ((Engine.GetPhysicsFrames() & SuitChangeMask) == 0)
			Suit = (Suit + 1) & 3;

		if (Sprite != null)
		{
			Sprite.Frame = Suit;
			Sprite.FlipH = ((_walkFrames >> 3) & 1) != 0;
		}
	}

	private bool IsLeader() =>
		RoomMates().OfType<ThreeOfAKind>().All(other => other.GetIndex() > GetIndex());

	private void CompareCards()
	{
		var cards = RoomMates().OfType<ThreeOfAKind>().Append(this).ToList();
		if (cards.Count != 3 || !cards.All(c => c.IsReadyToCompare))
			return;

		bool match = cards.All(c => c.Suit == Suit);
		Sfx.Play(match ? SolvedSound : WrongSound);

		foreach (ThreeOfAKind card in cards)
		{
			if (match)
				card.Vanish(SuitDrops[Suit]);
			else
				card.Unfreeze();
		}
	}

	private void Unfreeze()
	{
		_state = CardState.Walking;
		_timer = 0;
		Intangible = false;
	}

	private void Vanish(string drop)
	{
		_drop = drop;
		Intangible = false;
		TakeDamage(MaxHealth, GlobalPosition);
	}

	protected override void DropLoot()
	{
		if (_drop != "")
			InteractiveTiles.Instance?.RequestSpawn(_drop, GlobalPosition);
	}
}
