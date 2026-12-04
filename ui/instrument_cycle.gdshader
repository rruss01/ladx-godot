shader_type canvas_item;

// Recolours the instrument pictures and the empty box. The sheet draws them in 4 flat shades; the Game Boy
// Color game draws them with a 4-colour palette and rewrites two of those colours every
// few frames (data/palettes/instrument_cycle.asm). We do the same thing here:
//   light grey (192) -> light_color      dark grey (128) -> dark_color
//   black stays the outline              navy is the sheet's background, so it is see-through
uniform vec3 light_color = vec3(0.0, 0.627, 0.282);
uniform vec3 dark_color = vec3(0.0, 0.251, 0.125);

const vec3 NAVY = vec3(0.0, 57.0 / 255.0, 115.0 / 255.0);
const vec3 LIGHT_GREY = vec3(192.0 / 255.0);
const vec3 YELLOW = vec3(1.0, 1.0, 0.0);
const vec3 DARK_GREY = vec3(128.0 / 255.0);
const float TOL = 0.02;

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	if (distance(c.rgb, NAVY) < TOL) {
		discard;
	} else if (distance(c.rgb, LIGHT_GREY) < TOL) {
		COLOR = vec4(light_color, c.a);
	} else if (distance(c.rgb, YELLOW) < TOL) {
		// The empty box's patch where the dungeon number goes: same colour as the rest of the box.
		COLOR = vec4(light_color, c.a);
	} else if (distance(c.rgb, DARK_GREY) < TOL) {
		COLOR = vec4(dark_color, c.a);
	}
}
