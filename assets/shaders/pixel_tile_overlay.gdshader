// 锻造金属像素方块表层叠加：45° 切角、2px 像素量化、Bayer 4x4 金属明暗抖动、
// 顶部高光棱、四角微型工业铆钉，以及高阶方块的步进斜向扫光与能量呼吸边框。
shader_type canvas_item;

uniform vec2 tile_size = vec2(128.0, 128.0);
uniform float chamfer_px = 6.0;
uniform float pixel_step = 2.0;
uniform float bottom_lip_px = 6.0;
uniform float shimmer_strength = 0.0;
uniform float glow_strength = 0.0;
uniform float dither_strength = 0.13;
uniform vec4 highlight_color : source_color = vec4(0.96, 0.99, 1.0, 1.0);
uniform vec4 shadow_color : source_color = vec4(0.04, 0.07, 0.13, 1.0);
uniform vec4 glow_color : source_color = vec4(0.28, 0.90, 1.0, 1.0);

vec4 over(vec4 dst, vec4 src) {
    float a = src.a + dst.a * (1.0 - src.a);
    if (a <= 0.0001) {
        return vec4(0.0);
    }
    vec3 rgb = (src.rgb * src.a + dst.rgb * dst.a * (1.0 - src.a)) / a;
    return vec4(rgb, a);
}

float bayer4(vec2 cell) {
    int x = int(mod(cell.x, 4.0));
    int y = int(mod(cell.y, 4.0));
    int idx = y * 4 + x;
    if (idx == 0) return 0.0 / 16.0;
    if (idx == 1) return 8.0 / 16.0;
    if (idx == 2) return 2.0 / 16.0;
    if (idx == 3) return 10.0 / 16.0;
    if (idx == 4) return 12.0 / 16.0;
    if (idx == 5) return 4.0 / 16.0;
    if (idx == 6) return 14.0 / 16.0;
    if (idx == 7) return 6.0 / 16.0;
    if (idx == 8) return 3.0 / 16.0;
    if (idx == 9) return 11.0 / 16.0;
    if (idx == 10) return 1.0 / 16.0;
    if (idx == 11) return 9.0 / 16.0;
    if (idx == 12) return 15.0 / 16.0;
    if (idx == 13) return 7.0 / 16.0;
    if (idx == 14) return 13.0 / 16.0;
    return 5.0 / 16.0;
}

void fragment() {
    vec2 size = max(tile_size, vec2(1.0));
    vec2 raw_px = UV * size;
    vec2 cell = floor(raw_px / pixel_step);
    vec2 px = cell * pixel_step + pixel_step * 0.5;
    vec2 edge_d = min(px, size - px);

    if (edge_d.x + edge_d.y < chamfer_px) {
        discard;
    }

    bool in_face = (px.x >= 2.0 && px.x <= size.x - 2.0 && px.y >= 2.0 && px.y <= size.y - bottom_lip_px);
    vec4 col = vec4(0.0);

    if (in_face) {
        vec2 face_uv = vec2((px.x - 2.0) / max(size.x - 4.0, 1.0),
                            (px.y - 2.0) / max(size.y - bottom_lip_px - 2.0, 1.0));
        float b = bayer4(cell);

        // 1. 顶部与底部边缘的像素点阵金属受光/阴影抖动（中间文字区保持纯净）
        float top_zone = clamp((0.24 - face_uv.y) / 0.24, 0.0, 1.0);
        float bot_zone = clamp((face_uv.y - 0.74) / 0.26, 0.0, 1.0);
        float top_dither = step(b, top_zone * 0.75);
        float bot_dither = step(b, bot_zone * 0.80);

        col = over(col, vec4(highlight_color.rgb, top_dither * dither_strength));
        col = over(col, vec4(shadow_color.rgb, bot_dither * (dither_strength * 1.15)));

        // 2. 顶部 2px 清晰金属受光棱 + 底部 2px 块面下沿收口线
        float top_spec = step(px.y, 6.0) * step(chamfer_px + 2.0, edge_d.x);
        float bot_edge = step(size.y - bottom_lip_px - 2.5, px.y) * step(chamfer_px + 2.0, edge_d.x);
        col = over(col, vec4(highlight_color.rgb, top_spec * 0.36));
        col = over(col, vec4(shadow_color.rgb, bot_edge * 0.30));

        // 3. 四角微型像素工业铆钉（避开文字中心）
        vec2 face_edge = vec2(min(px.x - 2.0, size.x - 2.0 - px.x),
                              min(px.y - 2.0, size.y - bottom_lip_px - px.y));
        vec2 rivet_pos = vec2(8.0, 8.0);
        float is_rivet_dark = step(abs(face_edge.x - rivet_pos.x), 1.5) * step(abs(face_edge.y - rivet_pos.y), 1.5);
        float is_rivet_hi = step(abs(face_edge.x - (rivet_pos.x - 2.0)), 1.0)
            * step(abs(face_edge.y - (rivet_pos.y - 2.0)), 1.0);
        col = over(col, vec4(shadow_color.rgb, is_rivet_dark * 0.36));
        col = over(col, vec4(highlight_color.rgb, is_rivet_hi * 0.26));

        // 4. 高阶方块：量子化步进斜向扫光
        if (shimmer_strength > 0.001) {
            float t_step = floor(TIME * 12.0) / 12.0;
            float phase = mod(t_step * 0.55, 2.4) - 0.5;
            float diag_coord = face_uv.x * 0.72 + face_uv.y * 0.28;
            float dist_band = abs(diag_coord - phase);
            float main_band = 1.0 - step(0.085, dist_band);
            float thin_band = 1.0 - step(0.025, abs(diag_coord - (phase - 0.14)));
            float sweep = max(main_band * 0.85, thin_band * 0.55);
            float sweep_mask = sweep * step(b, 0.72);
            col = over(col, vec4(highlight_color.rgb, sweep_mask * shimmer_strength * 0.28));
        }

        // 5. 传奇阶（1024/2048+）：内框能量呼吸光边
        if (glow_strength > 0.001) {
            float pulse = 0.65 + 0.35 * sin(floor(TIME * 8.0) * 0.55);
            float inner_ring = 1.0 - step(4.0, min(face_edge.x, face_edge.y));
            col = over(col, vec4(glow_color.rgb, inner_ring * glow_strength * pulse * 0.58));
        }
    }

    COLOR = col;
}
