using Godot;
using System;

public static class FlagKeys
{
	public static string Chest(string map, int roomX, int roomY, int index) =>
		$"chest:{map}:{roomX:X}{roomY:X}:{index}";
		
	public static string Pickup(string map, int roomX, int roomY, int index) =>
		$"pickup:{map}:{roomX:X}{roomY:X}:{index}";
		
	public static string RoomEvent(string map, int roomX, int roomY, string name) =>
		$"event:{map}:{roomX:X}{roomY:X}:{name}";

	public static string Seashell(int number) => $"seashell:{number:D2}";
	public static string Photo(int number) => $"photo:{number:D2}";

	public static string NpcStage(string npc, int index) => $"npc:{npc}:stage:{index}";
	
}
