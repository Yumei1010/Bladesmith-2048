// 棋盘机架内层叠加：45° 工业切角裁切、微斜纹、四角螺栓与琥珀校准角标。
shader_type canvas_item;

uniform vec2 panel_size = vec2(592.0, 592.0);
uniform float chamfer_px = 8.0;
uniform vec4 stripe_color : source_color = vec4(0.240, 0.520, 0.780, 0.08);
uniform vec4 frame_color : source_color = vec4(0.360, 0.740, 0.980, 0.42);
uniform vec4 rivet_dark_color : source_color = vec4(0.030, 0.065, 0.120, 0.92);
uniform vec4 rivet_light_color : source_color = vec4(0.550, 0.860, 1.000, 0.45);
uniform vec4 accent_amber_color : source_color = vec4(0.960, 0.620, 0.110, 0.92);

vec4 over(vec4 dst, vec4 src) {
    float a = src.a + dst.a * (1.0 - src.a);
    if (a <= 0.0001) {
        return vec4(0.0);
    }
    vec3 rgb = (src.rgb * src.a + dst.rgb * dst.a * (1.0 - src.a)) / a;
    return vec4(rgb, a);
}

void fragment() {
    vec2 size = max(panel_size, vec2(1.0));
    vec2 px = floor(UV * size) + 0.5;
    vec2 edge_d = min(px, size - px);

    // 45° 工业切角裁切，贴合 StyleBoxFlat (corner_detail = 1)
    if (edge_d.x + edge_d.y < chamfer_px) {
        discard;
    }

    vec4 out_col = vec4(0.0);

    // 极淡 2px 像素步进工业斜纹
    float diag = mod(floor((px.x + px.y) * 0.5), 6.0);
    float stripe = step(diag, 0.5);
    out_col = over(out_col, vec4(stripe_color.rgb, stripe * stripe_color.a));

    // 内缩 6px 的精密内框线
    float inset = 6.0;
    float on_inner_x = (1.0 - step(1.0, abs(edge_d.x - inset))) * step(inset, edge_d.y);
    float on_inner_y = (1.0 - step(1.0, abs(edge_d.y - inset))) * step(inset, edge_d.x);
    float inner_box = clamp(on_inner_x + on_inner_y, 0.0, 1.0);
    inner_box *= step(chamfer_px + 4.0, edge_d.x + edge_d.y);
    out_col = over(out_col, vec4(frame_color.rgb, inner_box * frame_color.a));

    // 顶部受光棱（2px 亮线）
    float top_highlight = (1.0 - step(1.0, abs(px.y - 3.5))) * step(chamfer_px + 2.0, edge_d.x);
    out_col = over(out_col, vec4(rivet_light_color.rgb, top_highlight * rivet_light_color.a));

    // 四角 6x6 像素工业铆钉（中心距边缘 11px）
    vec2 rivet_d = abs(edge_d - vec2(11.0, 11.0));
    float rivet_outer = step(rivet_d.x, 3.0) * step(rivet_d.y, 3.0);
    float rivet_core = step(rivet_d.x, 1.5) * step(rivet_d.y, 1.5);
    out_col = over(out_col, vec4(rivet_dark_color.rgb, rivet_outer * rivet_dark_color.a));
    out_col = over(out_col, vec4(accent_amber_color.rgb, rivet_core * accent_amber_color.a));

    // 四边中点校准小槽口
    vec2 mid_d = abs(px - size * 0.5);
    float notch_h = step(mid_d.x, 18.0) * (1.0 - step(1.5, abs(edge_d.y - 4.5)));
    float notch_v = step(mid_d.y, 18.0) * (1.0 - step(1.5, abs(edge_d.x - 4.5)));
    out_col = over(out_col, vec4(accent_amber_color.rgb, max(notch_h, notch_v) * 0.78));

    COLOR = out_col;
}
