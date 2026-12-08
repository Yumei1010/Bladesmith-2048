// 柔和简约扁平风背景：温润亚麻纸底色、极柔和双源散射氛围光晕与细腻微纸纹。
shader_type canvas_item;

uniform vec2 panel_size = vec2(1920.0, 1080.0);
uniform vec4 bg_top_color : source_color = vec4(0.969, 0.957, 0.933, 1.0);
uniform vec4 bg_bottom_color : source_color = vec4(0.929, 0.906, 0.867, 1.0);
uniform vec4 warm_bloom_color : source_color = vec4(0.988, 0.910, 0.824, 1.0);
uniform vec4 cool_bloom_color : source_color = vec4(0.878, 0.937, 0.945, 1.0);
uniform float grain_strength = 0.012;

varying vec2 v_local_pos;

void vertex() {
    v_local_pos = VERTEX;
}

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.12);
    return fract(p.x * p.y);
}

void fragment() {
    vec2 size = max(panel_size, vec2(1.0));
    vec2 uv = clamp(v_local_pos / size, vec2(0.0), vec2(1.0));
    float aspect = size.x / size.y;

    // 温润垂直柔渐变
    vec3 col = mix(bg_top_color.rgb, bg_bottom_color.rgb, smoothstep(0.0, 1.0, uv.y));

    // 左上微暖杏光晕 + 右下微冷海盐柔光，营造轻盈空气感
    vec2 d_warm = (uv - vec2(0.18, 0.16)) * vec2(aspect, 1.0);
    float warm_glow = exp(-dot(d_warm, d_warm) * 2.2);
    col = mix(col, warm_bloom_color.rgb, warm_glow * 0.36);

    vec2 d_cool = (uv - vec2(0.84, 0.82)) * vec2(aspect, 1.0);
    float cool_glow = exp(-dot(d_cool, d_cool) * 2.0);
    col = mix(col, cool_bloom_color.rgb, cool_glow * 0.32);

    // 柔和中心提亮，让棋盘区域自然通透
    vec2 d_center = (uv - vec2(0.5, 0.52)) * vec2(aspect, 1.0);
    float center_lift = exp(-dot(d_center, d_center) * 3.0);
    col += vec3(0.016, 0.014, 0.010) * center_lift;

    // 细腻哑光纸面微噪点，防止大面积渐变色带
    float grain = (hash21(floor(v_local_pos)) - 0.5) * grain_strength;
    col += grain;

    COLOR = vec4(clamp(col, 0.0, 1.0), 1.0);
}
