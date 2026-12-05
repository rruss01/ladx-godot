using Godot;
using System;

public partial class Pickup : Area2D
{
	[Export] public ItemId Item { get; set; }
	[Export] public string OnceFlag { get; set; } = ""; // later: skip spawning if already collected

	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player) return;
		if (!ItemGrants.Give(Item)) return;
		// play the got-item pose and message here
		QueueFree();
	}
}
