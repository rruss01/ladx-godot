using Godot;

public static class RainbowCycle
{
	private const int StepFrames = 8;
	private static readonly int[,] Colors =
	{
		{ 0x00A048, 0x004020 }, { 0x008870, 0x003830 }, { 0x0068A0, 0x003040 }, { 0x4040F8, 0x202068 },
		{ 0x6828F8, 0x301060 }, { 0x8010B8, 0x380850 }, { 0x900080, 0x400038 }, { 0xA80060, 0x480028 },
		{ 0xB80028, 0x480000 }, { 0xB83008, 0x501808 }, { 0xB84808, 0x502008 }, { 0xB86010, 0x502808 },
		{ 0xA87810, 0x483008 }, { 0x808010, 0x383808 }, { 0x589008, 0x284008 }, { 0x00A800, 0x004800 },
	};

	public static void Apply(ShaderMaterial material)
	{
		int step = (int)(Engine.GetPhysicsFrames() / StepFrames % (ulong)Colors.GetLength(0));
		material.SetShaderParameter("light_color", ToRgb(Colors[step, 0]));
		material.SetShaderParameter("dark_color", ToRgb(Colors[step, 1]));
	}

	// 0xRRGGBB -> 0..1 floats. Plain vec3 uniforms so 2D rendering uses the numbers as written.
	private static Vector3 ToRgb(int rgb) => 
		new Vector3(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

}
