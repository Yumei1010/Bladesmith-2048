// 工业蓝图工作台背景：中心对称多级像素网格、交点准星、工程图框、四角校准标、刻度尺与微颗粒纸面。
shader_type canvas_item;

uniform vec2 panel_size = vec2(1920.0, 1080.0);
uniform vec4 bg_center_color : source_color = vec4(0.055, 0.118, 0.200, 1.0);
uniform vec4 bg_edge_color : source_color = vec4(0.024, 0.055, 0.106, 1.0);
uniform vec4 board_glow_color : source_color = vec4(0.160, 0.450, 0.720, 1.0);
uniform vec4 forge_warm_color : source_color = vec4(0.960, 0.560, 0.140, 1.0);
uniform vec4 line_minor_color : source_color = vec4(0.130, 0.285, 0.460, 1.0);
uniform vec4 line_major_color : source_color = vec4(0.245, 0.525, 0.785, 1.0);
uniform vec4 accent_cyan_color : source_color = vec4(0.380, 0.800, 1.000, 1.0);
uniform vec4 accent_amber_color : source_color = vec4(0.960, 0.620, 0.110, 1.0);

uniform float sub_grid_px = 16.0;
uniform float mid_grid_px = 64.0;
uniform float major_grid_px = 128.0;
uniform float frame_margin_px = 24.0;

varying vec2 v_local_pos;

void vertex() {
    v_local_pos = VERTEX;
}

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float grid_line(vec2 pos, float step_px, float half_width) {
    vec2 m = abs(mod(pos + step_px * 0.5, step_px) - step_px * 0.5);
    float d = min(m.x, m.y);
    return 1.0 - step(half_width, d);
}

float crosshair_mask(vec2 pos, float step_px, float arm_len, float half_width) {
    vec2 m = abs(mod(pos + step_px * 0.5, step_px) - step_px * 0.5);
    float h = (1.0 - step(half_width, m.y)) * (1.0 - step(arm_len, m.x));
    float v = (1.0 - step(half_width, m.x)) * (1.0 - step(arm_len, m.y));
    return max(h, v);
}

void fragment() {
    vec2 size = max(panel_size, vec2(1.0));
    vec2 px = floor(v_local_pos) + 0.5;
    vec2 center = floor(size * 0.5);
    vec2 rel = px - center;
    vec2 uv = px / size;

    // 1. 深海普鲁士蓝底板 + 径向暗角 + 中心制图灯桌光晕 + 底部极淡锻炉余晖
    vec2 norm_dist = (uv - 0.5) * vec2(size.x / size.y, 1.0);
    float radial = length(norm_dist);
    vec3 col = mix(bg_center_color.rgb, bg_edge_color.rgb, smoothstep(0.10, 0.95, radial));

    float center_glow = exp(-dot(norm_dist, norm_dist) * 4.5);
    col += board_glow_color.rgb * center_glow * 0.16;

    float bottom_warm = smoothstep(0.55, 1.08, uv.y) * exp(-abs(uv.x - 0.5) * 3.2);
    col += forge_warm_color.rgb * bottom_warm * 0.045;

    // 2. 2px 像素化微颗粒肌理，避免平涂单调
    float grain = (hash21(floor(px * 0.5)) - 0.5) * 0.022;
    col += grain;

    // 3. 三级像素制图网格（以画面中心对称对齐棋盘）
    float sub_g = grid_line(rel, sub_grid_px, 0.6);
    float mid_g = grid_line(rel, mid_grid_px, 0.6);
    float maj_g = grid_line(rel, major_grid_px, 1.0);
    float cross_m = crosshair_mask(rel, major_grid_px, 5.5, 0.75);

    col = mix(col, line_minor_color.rgb, sub_g * 0.24);
    col = mix(col, line_minor_color.rgb, mid_g * 0.42);
    col = mix(col, line_major_color.rgb, maj_g * 0.44);
    col = mix(col, accent_cyan_color.rgb, cross_m * 0.42);

    // 4. 棋盘外围制图定位参考框（收纳 A-D / 01-04 坐标，半宽 346px）
    vec2 abs_rel = abs(rel);
    float board_ref_half = 346.0;
    float on_ref_box_h = step(abs_rel.x, board_ref_half) * (1.0 - step(1.0, abs(abs_rel.y - board_ref_half)));
    float on_ref_box_v = step(abs_rel.y, board_ref_half) * (1.0 - step(1.0, abs(abs_rel.x - board_ref_half)));
    float dash_h = step(0.5, fract(px.x / 16.0));
    float dash_v = step(0.5, fract(px.y / 16.0));
    float ref_dash = max(on_ref_box_h * dash_h, on_ref_box_v * dash_v);
    col = mix(col, accent_cyan_color.rgb, ref_dash * 0.22);

    // 棋盘定位框四角 L 型瞄准爪（半宽 356px，臂长 30px）
    float claw_half = 356.0;
    float claw_arm = 30.0;
    float claw_h = step(claw_half - claw_arm, abs_rel.x) * step(abs_rel.x, claw_half + 1.0)
        * (1.0 - step(1.5, abs(abs_rel.y - claw_half)));
    float claw_v = step(claw_half - claw_arm, abs_rel.y) * step(abs_rel.y, claw_half + 1.0)
        * (1.0 - step(1.5, abs(abs_rel.x - claw_half)));
    col = mix(col, accent_cyan_color.rgb, max(claw_h, claw_v) * 0.62);

    // 棋盘左右中轴微型基准引线（与瞄准爪平齐，增强图纸精密感）
    float axis_lead = step(claw_half + 8.0, abs_rel.x) * step(abs_rel.x, claw_half + 32.0)
        * (1.0 - step(1.0, abs_rel.y));
    float axis_pip = step(claw_half + 38.0, abs_rel.x) * step(abs_rel.x, claw_half + 42.0)
        * step(abs_rel.y, 2.0);
    col = mix(col, accent_cyan_color.rgb, axis_lead * 0.42);
    col = mix(col, accent_amber_color.rgb, axis_pip * 0.85);

    // 5. 全屏双层工程制图外框
    vec2 edge_d = min(px, size - px);
    float outer_frame = (1.0 - step(2.0, abs(edge_d.x - frame_margin_px))) * step(frame_margin_px, edge_d.y)
        + (1.0 - step(2.0, abs(edge_d.y - frame_margin_px))) * step(frame_margin_px, edge_d.x);
    outer_frame = clamp(outer_frame, 0.0, 1.0);

    float inner_m = frame_margin_px + 6.0;
    float inner_frame = (1.0 - step(0.8, abs(edge_d.x - inner_m))) * step(inner_m, edge_d.y)
        + (1.0 - step(0.8, abs(edge_d.y - inner_m))) * step(inner_m, edge_d.x);
    inner_frame = clamp(inner_frame, 0.0, 1.0);

    col = mix(col, line_major_color.rgb, outer_frame * 0.72);
    col = mix(col, line_minor_color.rgb, inner_frame * 0.65);

    // 6. 四角加粗 L 型工程校准角标 + 琥珀金校准点
    float corner_len = 36.0;
    float corner_bar_h = step(frame_margin_px - 1.0, edge_d.x) * step(edge_d.x, frame_margin_px + corner_len)
        * step(frame_margin_px - 1.0, edge_d.y) * step(edge_d.y, frame_margin_px + 3.0);
    float corner_bar_v = step(frame_margin_px - 1.0, edge_d.y) * step(edge_d.y, frame_margin_px + corner_len)
        * step(frame_margin_px - 1.0, edge_d.x) * step(edge_d.x, frame_margin_px + 3.0);
    col = mix(col, accent_cyan_color.rgb, max(corner_bar_h, corner_bar_v) * 0.90);

    float corner_dot = step(frame_margin_px + 10.0, edge_d.x) * step(edge_d.x, frame_margin_px + 14.0)
        * step(frame_margin_px + 10.0, edge_d.y) * step(edge_d.y, frame_margin_px + 14.0);
    col = mix(col, accent_amber_color.rgb, corner_dot * 0.95);

    // 7. 顶边 / 底边工程刻度尺（仅在中央区域 480px 范围内绘制）
    float in_ruler_x = step(abs_rel.x, 384.0);
    float tick_minor_x = 1.0 - step(0.75, abs(mod(rel.x + 8.0, 16.0) - 8.0));
    float tick_major_x = 1.0 - step(0.95, abs(mod(rel.x + 32.0, 64.0) - 32.0));
    float in_minor_band = step(frame_margin_px + 2.0, edge_d.y) * step(edge_d.y, frame_margin_px + 7.0);
    float in_major_band = step(frame_margin_px + 2.0, edge_d.y) * step(edge_d.y, frame_margin_px + 12.0);
    float ruler_ticks = in_ruler_x * max(tick_minor_x * in_minor_band * 0.45, tick_major_x * in_major_band * 0.80);
    col = mix(col, accent_cyan_color.rgb, ruler_ticks);

    // 左右中线小刻度（±256px 范围内）
    float in_ruler_y = step(abs_rel.y, 256.0);
    float tick_minor_y = 1.0 - step(0.75, abs(mod(rel.y + 8.0, 16.0) - 8.0));
    float tick_major_y = 1.0 - step(0.95, abs(mod(rel.y + 32.0, 64.0) - 32.0));
    float in_minor_band_x = step(frame_margin_px + 2.0, edge_d.x) * step(edge_d.x, frame_margin_px + 7.0);
    float in_major_band_x = step(frame_margin_px + 2.0, edge_d.x) * step(edge_d.x, frame_margin_px + 12.0);
    float side_ticks = in_ruler_y * max(tick_minor_y * in_minor_band_x * 0.40, tick_major_y * in_major_band_x * 0.72);
    col = mix(col, accent_cyan_color.rgb, side_ticks);

    COLOR = vec4(col, 1.0);
}
