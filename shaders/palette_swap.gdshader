shader_type canvas_item;

// Colors painted in the sprite art.
uniform vec4 src0 = vec4(0.0, 0.0, 0.0, 1.0);          // outline
uniform vec4 src1 = vec4(1.0, 0.035, 0.161, 1.0);      // tunic  (#FF0929)
uniform vec4 src2 = vec4(1.0, 0.741, 0.549, 1.0);      // skin   (#FFBD8C)

// What each one should become.
uniform vec4 dst0 = vec4(0.0, 0.0, 0.0, 1.0);
uniform vec4 dst1 = vec4(1.0, 0.035, 0.161, 1.0);
uniform vec4 dst2 = vec4(1.0, 0.741, 0.549, 1.0);

// Slack for the two sheets whose reds differ by a few units.
uniform float tolerance = 0.05;

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	vec3 c = tex.rgb;

	// Match against the ORIGINAL texel only, so dst colors can't be re-swapped.
	if (distance(c, src0.rgb) < tolerance)      c = dst0.rgb;
	else if (distance(c, src1.rgb) < tolerance) c = dst1.rgb;
	else if (distance(c, src2.rgb) < tolerance) c = dst2.rgb;

	COLOR = vec4(c, tex.a);
}
