shader_type canvas_item;

// Makes one flat colour see-through. Same idea as your cursor.gdshader, but for the
// sheet's trade-item icons, which sit on a navy (0, 57, 115) box that was never meant
// to be drawn in-game. The cell's yellow background shows through instead.
// The colour to remove. Defaults to that navy; the digit tiles set it to their yellow
// (255, 255, 140) from C# with SetShaderParameter("key_color", new Vector3(1, 1, 140f / 255f)).
uniform vec3 key_color = vec3(0.0, 0.2235, 0.451);   // navy (0, 57, 115)
uniform float tolerance : hint_range(0.0, 0.2) = 0.01;

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	if (distance(c.rgb, key_color) < tolerance) {
		discard;
	}
}
