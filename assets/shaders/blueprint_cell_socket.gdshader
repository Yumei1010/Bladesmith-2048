// 空格子凹槽叠加：像素十字瞄准点、四角微型定位角标与微弱凹槽边缘。
shader_type canvas_item;

uniform vec2 cell_size = vec2(128.0, 128.0);
uniform float chamfer_px = 4.0;
uniform vec4 mark_color : source_color = vec4(0.360, 0.760, 1.000, 0.28);
uniform vec4 crosshair_color : source_color = vec4(0.380, 0.800, 1.000, 0.24);

vec4 over(vec4 dst, vec4 src) {
    float a = src.a + dst.a * (1.0 - src.a);
    if (a <= 0.0001) {
        return vec4(0.0);
    }
    vec3 rgb = (src.rgb * src.a + dst.rgb * dst.a * (1.0 - src.a)) / a;
    return vec4(rgb, a);
}

void fragment() {
    vec2 size = max(cell_size, vec2(1.0));
    vec2 px = floor(UV * size) + 0.5;
    vec2 edge_d = min(px, size - px);

    if (edge_d.x + edge_d.y < chamfer_px) {
        discard;
    }

    vec4 out_col = vec4(0.0);

    // 中心镂空像素十字瞄准标
    vec2 c = abs(px - size * 0.5);
    float cross_h = step(c.y, 1.0) * step(2.0, c.x) * step(c.x, 7.0);
    float cross_v = step(c.x, 1.0) * step(2.0, c.y) * step(c.y, 7.0);
    float cross_dot = step(c.x, 1.0) * step(c.y, 1.0);
    float cross_mask = max(max(cross_h, cross_v), cross_dot * 0.5);
    out_col = over(out_col, vec4(crosshair_color.rgb, cross_mask * crosshair_color.a));

    // 四角内缩 10px 的 6px L 型定位角标
    float m = 10.0;
    float arm = 6.0;
    float corner_h = step(m, edge_d.x) * step(edge_d.x, m + arm) * step(m, edge_d.y) * step(edge_d.y, m + 2.0);
    float corner_v = step(m, edge_d.y) * step(edge_d.y, m + arm) * step(m, edge_d.x) * step(edge_d.x, m + 2.0);
    out_col = over(out_col, vec4(mark_color.rgb, max(corner_h, corner_v) * mark_color.a));

    // 内部上沿微暗影 + 下沿微反光，增强像素凹槽层次
    float top_inner = step(3.0, px.y) * step(px.y, 5.0) * step(6.0, edge_d.x);
    float bot_inner = step(size.y - 4.0, px.y) * step(px.y, size.y - 2.0) * step(6.0, edge_d.x);
    out_col = over(out_col, vec4(0.015, 0.035, 0.070, top_inner * 0.45));
    out_col = over(out_col, vec4(0.350, 0.650, 0.900, bot_inner * 0.20));

    COLOR = out_col;
}
