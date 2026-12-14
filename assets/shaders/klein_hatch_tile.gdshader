// 工程制图 45° 剖面斜线方块表层（Technical Cross-Hatching）：
// 支持单向斜线、双向交叉剖面、ISO 制图标准中心文字留白窗、电光青高亮内框与角标。
shader_type canvas_item;

uniform vec2 tile_size = vec2(128.0, 128.0);
uniform float hatch_spacing = 10.0;
uniform float hatch_width = 1.35;
uniform float hatch_opacity = 0.0;
uniform float cross_hatch = 0.0;
uniform float knockout_strength = 0.0;
uniform vec2 knockout_half_size = vec2(34.0, 22.0);
uniform float inner_frame_opacity = 0.0;
uniform float top_bar_opacity = 0.0;
uniform float sweep_strength = 0.0;

uniform vec4 base_fill_color : source_color = vec4(0.098, 0.255, 0.796, 1.0);
uniform vec4 hatch_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 accent_color : source_color = vec4(0.235, 0.922, 1.0, 1.0);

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
    vec2 edge_d = min(px, size - px);
    vec2 from_center = abs(px - size * 0.5);

    // 留出最外圈 2px 边框区，让 StyleBoxFlat 的 2px/3px 锐利外框完全纯净
    float inside = step(2.5, edge_d.x) * step(2.5, edge_d.y);
    if (inside < 0.5) {
        discard;
    }

    vec4 col = vec4(0.0);

    // 1. 45° 工程剖面斜线（与 ISO 制图标准一致：中心数字区可按需留白断开斜线）
    if (hatch_opacity > 0.001) {
        float sp = max(hatch_spacing, 3.0);
        float d1 = abs(mod(px.x + px.y, sp) - sp * 0.5);
        float h1 = 1.0 - smoothstep(hatch_width * 0.45, hatch_width * 0.95, d1);

        float h_mask = h1;
        if (cross_hatch > 0.5) {
            float d2 = abs(mod(px.x - px.y + 512.0, sp) - sp * 0.5);
            float h2 = 1.0 - smoothstep(hatch_width * 0.45, hatch_width * 0.95, d2);
            h_mask = max(h1, h2 * 0.72);
        }

        // 数字区与左上角编号区断开窗口（工程标注标准做法，零斜线遮挡文字）
        float in_knockout = step(from_center.x, knockout_half_size.x)
            * step(from_center.y, knockout_half_size.y);
        float in_badge = step(px.x, 32.0) * step(px.y, 24.0);
        float hatch_keep = 1.0 - max(in_knockout, in_badge) * knockout_strength;

        float sweep_boost = 0.0;
        if (sweep_strength > 0.001) {
            float phase = mod(TIME * 0.45, 2.6) - 0.5;
            float diag = (UV.x * 0.7 + UV.y * 0.3);
            sweep_boost = exp(-pow((diag - phase) / 0.12, 2.0)) * sweep_strength * 0.38;
        }

        col = over(col, vec4(hatch_color.rgb, h_mask * hatch_keep * clamp(hatch_opacity + sweep_boost, 0.0, 0.95)));

        // 若启用中心留白窗，画极淡纯色托底防止斜线穿过数字
        if (knockout_strength > 0.5 && in_knockout > 0.5) {
            col = over(col, vec4(base_fill_color.rgb, 0.0));
        }
    }

    // 2. 内缩 6px 精密细内框线
    if (inner_frame_opacity > 0.001) {
        float inset = 6.0;
        float on_x = (1.0 - step(1.0, abs(edge_d.x - inset))) * step(inset, edge_d.y);
        float on_y = (1.0 - step(1.0, abs(edge_d.y - inset))) * step(inset, edge_d.x);
        float ring = clamp(on_x + on_y, 0.0, 1.0);
        col = over(col, vec4(accent_color.rgb, ring * inner_frame_opacity));
    }

    // 3. 底部 3px 电光青工程标识横条（避开左上角编号区）
    if (top_bar_opacity > 0.001) {
        float bar = step(size.y - 6.0, px.y) * step(px.y, size.y - 3.0) * step(4.0, edge_d.x);
        col = over(col, vec4(accent_color.rgb, bar * top_bar_opacity));
    }

    COLOR = col;
}
