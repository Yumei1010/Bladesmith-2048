// 克莱因蓝工程蓝图网格背景：高纯度钴蓝底板 + 1px 清晰等距白网格（次网格 + 主网格）。
// 严格对齐节点局部坐标（VERTEX），保证任意窗口缩放下网格清晰锐利不糊边。
shader_type canvas_item;

uniform vec2 panel_size = vec2(1920.0, 1080.0);
uniform vec4 base_color : source_color = vec4(0.098, 0.255, 0.796, 1.0);
uniform vec4 grid_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float sub_grid_px = 40.0;
uniform float major_grid_px = 160.0;
uniform float sub_opacity = 0.11;
uniform float major_opacity = 0.20;

varying vec2 v_local_pos;

void vertex() {
    v_local_pos = VERTEX;
}

float line_mask(vec2 pos, float step_px, float width_px) {
    vec2 m = abs(mod(pos + step_px * 0.5, step_px) - step_px * 0.5);
    float d = min(m.x, m.y);
    return 1.0 - smoothstep(0.0, width_px, d);
}

void fragment() {
    vec2 size = max(panel_size, vec2(1.0));
    vec2 center = floor(size * 0.5);
    vec2 rel = v_local_pos - center;

    // 极微弱中心通透提亮，保持克莱因蓝纯粹明亮而非发暗
    vec2 uv = clamp(v_local_pos / size, vec2(0.0), vec2(1.0));
    float d_edge = length((uv - 0.5) * vec2(size.x / size.y, 1.0));
    vec3 col = base_color.rgb * mix(1.03, 0.94, smoothstep(0.15, 0.95, d_edge));

    float sub_m = line_mask(rel, sub_grid_px, 1.0);
    float maj_m = line_mask(rel, major_grid_px, 1.15);

    col = mix(col, grid_color.rgb, sub_m * sub_opacity);
    col = mix(col, grid_color.rgb, maj_m * major_opacity);

    COLOR = vec4(col, 1.0);
}
