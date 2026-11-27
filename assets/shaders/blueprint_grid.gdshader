// 空白蓝图背景：材质色之上叠加白色网格（细网格 + 主网格两级）。
// 用像素坐标画线，间距与线宽以像素计，不随节点缩放变形。
shader_type canvas_item;

/// 底色（Panel 无纹理时取顶点色，即 StyleBoxFlat 的 bg_color；可在此强制覆盖）
uniform vec4 base_color : source_color = vec4(0.0, 0.0, 0.0, 0.0);
/// base_color.a > 0 时启用强制底色覆盖，否则沿用材质色
/// （Godot 没有可选 uniform，用 a 通道当开关：全 0 = 不覆盖）

/// 细网格线色
uniform vec4 grid_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
/// 细网格间距（像素）
uniform float cell_size = 64.0;
/// 细网格线宽（像素）
uniform float line_width = 1.0;
/// 细网格不透明度
uniform float grid_opacity = 0.14;

/// 主网格间距（像素；0 或 <= cell_size 时关闭）
uniform float major_cell_size = 320.0;
/// 主网格线宽（像素）
uniform float major_line_width = 2.0;
/// 主网格不透明度
uniform float major_opacity = 0.28;

/// 到最近网格线的覆盖强度（0..1），以线宽做抗锯齿过渡
float grid_mask(vec2 px, float cell, float width) {
    if (cell <= 0.0) {
        return 0.0;
    }
    vec2 f = fract(px / cell);
    // 到 x / y 向最近格线的像素距离
    vec2 d = min(f, 1.0 - f) * cell;
    float dist = min(d.x, d.y);
    return 1.0 - smoothstep(0.0, width, dist);
}

void fragment() {
    vec4 base = texture(TEXTURE, UV) * COLOR;
    if (base_color.a > 0.0) {
        base = vec4(base_color.rgb, base_color.a * base.a);
    }

    vec2 px = FRAGCOORD.xy;
    float mask = grid_mask(px, cell_size, max(line_width, 0.01)) * grid_opacity;
    mask += grid_mask(px, major_cell_size, max(major_line_width, 0.01)) * major_opacity;
    mask = clamp(mask, 0.0, 1.0);

    // 网格颜色以其 alpha 参与混合（网格色可带透明度微调）
    COLOR = mix(base, vec4(grid_color.rgb, 1.0), mask * grid_color.a);
}
