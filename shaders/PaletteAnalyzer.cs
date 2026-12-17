using Godot;
using System.Collections.Generic;
using System.Linq;

public static class PaletteAnalyzer
{
	private const string ShaderPath = "res://shaders/palette_swap.gdshader";

	private static Shader _shader;
	private static readonly Dictionary<Texture2D, (byte[] Data, int Width)> _pixels = new();
	private static readonly Dictionary<SpriteFrames, (ShaderMaterial Normal, ShaderMaterial Hurt)> _materials = new();

	public static (ShaderMaterial Normal, ShaderMaterial Hurt) MaterialsFor(SpriteFrames frames)
	{
		if (frames == null)
			return (null, null);
		if (_materials.TryGetValue(frames, out var cached))
			return cached;

		_shader ??= GD.Load<Shader>(ShaderPath);
		Color[] source = SourceColors(frames);

		ShaderMaterial normal = MakeMaterial(source, source[0], source[1], source[2]);
		ShaderMaterial hurt = MakeMaterial(source, SpritePalette.Hurt.Slot1, SpritePalette.Hurt.Slot2, SpritePalette.Hurt.Slot3);

		var result = (normal, hurt);
		_materials[frames] = result;
		return result;
	}

	public static Color[] SourceColors(SpriteFrames frames)
	{
		var counts = new Dictionary<uint, int>();

		foreach (StringName animation in frames.GetAnimationNames())
			for (int i = 0; i < frames.GetFrameCount(animation); i++)
				CountColors(frames.GetFrameTexture(animation, i), counts);

		List<Color> colors = counts
			.OrderByDescending(kv => kv.Value)
			.Take(3)
			.Select(kv => new Color(kv.Key))
			.OrderBy(Luminance)
			.ToList();

		return colors.Count switch
		{
			0 => new[] { Colors.Black, Colors.Black, Colors.Black },
			1 => new[] { colors[0], colors[0], colors[0] },
			2 => Luminance(colors[1]) > 0.5f
				? new[] { colors[0], colors[0], colors[1] }
				: new[] { colors[0], colors[1], colors[1] },
			_ => colors.ToArray(),
		};
	}

	private static void CountColors(Texture2D texture, Dictionary<uint, int> counts)
	{
		Rect2I region;
		Texture2D sheet = texture;
		if (texture is AtlasTexture atlas)
		{
			sheet = atlas.Atlas;
			region = (Rect2I)atlas.Region;
		}
		else if (texture != null)
		{
			region = new Rect2I(0, 0, texture.GetWidth(), texture.GetHeight());
		}
		else
		{
			return;
		}

		var (data, width) = PixelsOf(sheet);
		if (data == null)
			return;

		int height = data.Length / 4 / width;
		for (int y = region.Position.Y; y < region.End.Y && y < height; y++)
		for (int x = region.Position.X; x < region.End.X && x < width; x++)
		{
			int i = (y * width + x) * 4;
			if (data[i + 3] < 128)
				continue;

			uint rgba = ((uint)data[i] << 24) | ((uint)data[i + 1] << 16) | ((uint)data[i + 2] << 8) | 0xFF;
			counts[rgba] = counts.GetValueOrDefault(rgba) + 1;
		}
	}

	private static (byte[] Data, int Width) PixelsOf(Texture2D sheet)
	{
		if (sheet == null)
			return (null, 0);
		if (_pixels.TryGetValue(sheet, out var cached))
			return cached;

		Image image = sheet.GetImage();
		if (image == null)
			return (null, 0);
		if (image.IsCompressed())
			image.Decompress();
		image.Convert(Image.Format.Rgba8);

		var result = (image.GetData(), image.GetWidth());
		_pixels[sheet] = result;
		return result;
	}

	private static ShaderMaterial MakeMaterial(Color[] source, Color dst0, Color dst1, Color dst2)
	{
		var material = new ShaderMaterial { Shader = _shader };
		material.SetShaderParameter("src0", source[0]);
		material.SetShaderParameter("src1", source[1]);
		material.SetShaderParameter("src2", source[2]);
		material.SetShaderParameter("dst0", dst0);
		material.SetShaderParameter("dst1", dst1);
		material.SetShaderParameter("dst2", dst2);
		return material;
	}

	private static float Luminance(Color c) => 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
}
