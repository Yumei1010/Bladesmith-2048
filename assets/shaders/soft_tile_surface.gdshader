// 柔和简约扁平风方块表层：平滑圆角裁切、细腻哑光顶部柔光与高阶奶油斜向微扫光。
shader_type canvas_item;

uniform vec2 tile_size = vec2(128.0, 128.0);
uniform float radius_px = 16.0;
uniform float shimmer_strength = 0.0;
uniform float glow_strength = 0.0;
uniform vec4 glow_color : source_color = vec4(1.0, 0.98, 0.94, 1.0);

float rounded_box_sdf(vec2 p, vec2 half_size, float r) {
    vec2 q = abs(p) - half_size + vec2(r);
    return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r;
}

vec4 over(vec4 dst, vec4 src) {
    float a = src.a + dst.a * (1.0 - src.a);
    if (a <= 0.0001) {
        return vec4(0.0);
    }
    vec3 rgb = (src.rgb * src.a + dst.rgb * dst.a * (1.0 - src.a)) / a;
    return vec4(rgb, a);
}

void fragment() {
    vec2 size = max(tile_size, vec2(1.0));
    vec2 px = UV * size;
    vec2 half_size = size * 0.5;
    float d = rounded_box_sdf(px - half_size, half_size, radius_px);
    float shape_mask = 1.0 - smoothstep(-0.75, 0.75, d);
    if (shape_mask <= 0.001) {
        discard;
    }

    vec4 out_col = vec4(0.0);

    // 1. 极细腻的哑光顶面漫反射柔光 & 底沿微沉，赋予温润陶瓷触感
    float top_sheen = smoothstep(0.45, 0.0, UV.y);
    float bot_shade = smoothstep(0.68, 1.0, UV.y);
    out_col = over(out_col, vec4(1.0, 0.992, 0.976, top_sheen * 0.095));
    out_col = over(out_col, vec4(0.18, 0.14, 0.11, bot_shade * 0.065));

    // 2. 顶部 1.5px 极柔亮沿内高光，提升边缘精致度
    float inner_rim = smoothstep(-2.4, -1.0, d) * (1.0 - smoothstep(-0.6, 0.4, d));
    float top_rim = inner_rim * smoothstep(0.55, 0.05, UV.y);
    out_col = over(out_col, vec4(1.0, 0.995, 0.985, top_rim * 0.28));

    // 3. 高阶方块（128+）：极克制的奶油斜向微光扫过
    if (shimmer_strength > 0.001) {
        float phase = mod(TIME * 0.38, 2.8) - 0.6;
        float diag = UV.x * 0.7 + UV.y * 0.3;
        float band = exp(-pow((diag - phase) / 0.11, 2.0));
        out_col = over(out_col, vec4(1.0, 0.99, 0.96, band * shimmer_strength * 0.22));
    }

    // 4. 传奇阶（1024/2048+）：温润柔和内缘微呼吸光晕
    if (glow_strength > 0.001) {
        float pulse = 0.65 + 0.35 * sin(TIME * 2.4);
        float soft_ring = smoothstep(-8.0, -1.0, d);
        out_col = over(out_col, vec4(glow_color.rgb, soft_ring * glow_strength * pulse * 0.24));
    }

    COLOR = vec4(out_col.rgb, out_col.a * shape_mask);
}
