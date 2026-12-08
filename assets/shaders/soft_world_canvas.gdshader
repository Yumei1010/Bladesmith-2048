// 以撒式超大世界画布柔和扁平背景：温润亚麻纸底、大尺度暖杏/海盐柔雾色晕、手账微点阵与细腻纸纹。
// 全部基于节点局部像素坐标（VERTEX），镜头在多个房间之间平滑移动时保持世界空间稳定与空间位移参照。
shader_type canvas_item;

uniform vec4 base_color : source_color = vec4(0.961, 0.945, 0.918, 1.0);
uniform vec4 warm_cloud_color : source_color = vec4(0.988, 0.902, 0.816, 1.0);
uniform vec4 cool_cloud_color : source_color = vec4(0.867, 0.933, 0.937, 1.0);
uniform vec4 dot_color : source_color = vec4(0.710, 0.659, 0.592, 1.0);
uniform float dot_spacing_px = 64.0;
uniform float dot_radius_px = 1.6;
uniform float dot_opacity = 0.14;
uniform float cloud_scale_px = 1350.0;
uniform float grain_strength = 0.011;

varying vec2 v_world_px;

void vertex() {
    v_world_px = VERTEX;
}

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.53);
    return fract(p.x * p.y);
}

float value_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void fragment() {
    vec2 px = v_world_px;

    // 1. 大尺度柔和有机色晕：镜头飞越房间时如水彩纸面缓缓过渡
    vec2 np = px / max(cloud_scale_px, 1.0);
    float warm_n = value_noise(np + vec2(1.7, 3.1));
    float cool_n = value_noise(np * 0.85 + vec2(9.4, 5.2));

    vec3 col = base_color.rgb;
    col = mix(col, warm_cloud_color.rgb, smoothstep(0.32, 0.82, warm_n) * 0.42);
    col = mix(col, cool_cloud_color.rgb, smoothstep(0.38, 0.86, cool_n) * 0.36);

    // 2. 轻盈手账点阵（64px 间距的柔暖小圆点，静止通透、移镜有细腻空间感）
    vec2 cell = mod(px + dot_spacing_px * 0.5, dot_spacing_px) - dot_spacing_px * 0.5;
    float d = length(cell);
    float dot_mask = 1.0 - smoothstep(dot_radius_px - 0.6, dot_radius_px + 0.6, d);
    col = mix(col, dot_color.rgb, dot_mask * dot_opacity);

    // 3. 极细腻哑光纸纹颗粒
    float grain = (hash21(floor(px)) - 0.5) * grain_strength;
    col += grain;

    COLOR = vec4(clamp(col, 0.0, 1.0), 1.0);
}
