using System.Globalization;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

/// <summary>
///     克莱因蓝工程蓝图矢量绘制控件：以 Godot 原生 _Draw 实时绘制刻度尺、矢量图标、
///     菱形阶梯时间轴、啮合旋转齿轮与 3D 剖面线框立方体。
/// </summary>
public partial class BlueprintVectorWidget : Control
{
    public enum WidgetKind
    {
        PulseIcon,
        DiamondIcon,
        ReticleIcon,
        InfinityIcon,
        EmblemIcon,
        TickMeter,
        SlotMeter,
        DiamondSpan,
        TierTimeline,
        ForgeShowcase,
        BeatBars
    }

    private static readonly Color _kleinBlue = Color.FromHtml("1941cb");
    private static readonly Color _pureWhite = Colors.White;
    private static readonly Color _softWhite = new(1f, 1f, 1f, 0.42f);
    private static readonly Color _faintWhite = new(1f, 1f, 1f, 0.28f);
    private static readonly Color _electricCyan = Color.FromHtml("3cebff");

    private static readonly int[] _tierValues = [2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096];

    private static readonly Vector3[] _cubeVertices =
    [
        new(-1f, -1f, -1f),
        new(1f, -1f, -1f),
        new(1f, 1f, -1f),
        new(-1f, 1f, -1f),
        new(-1f, -1f, 1f),
        new(1f, -1f, 1f),
        new(1f, 1f, 1f),
        new(-1f, 1f, 1f)
    ];

    private static readonly (int A, int B)[] _cubeEdges =
    [
        (0, 1), (1, 2), (2, 3), (3, 0),
        (4, 5), (5, 6), (6, 7), (7, 4),
        (0, 4), (1, 5), (2, 6), (3, 7)
    ];

    private static readonly int[][] _cubeFaces =
    [
        [0, 1, 2, 3],
        [4, 7, 6, 5],
        [0, 4, 5, 1],
        [3, 2, 6, 7],
        [0, 3, 7, 4],
        [1, 5, 6, 2]
    ];

    private float _elapsed;
    private float _fillRatio = 0.35f;
    private int _occupiedMask;
    private int _peakTier;
    private int _activeTierMask;

    [Export] public WidgetKind Mode { get; set; } = WidgetKind.TickMeter;

    [Export] public int BarCount { get; set; } = 30;

    [Export] public Font? LabelFont { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetProcess(IsAnimatedMode(Mode));
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        QueueRedraw();
    }

    public void SetMeterValue(float fillRatio)
    {
        _fillRatio = Mathf.Clamp(fillRatio, 0f, 1f);
        QueueRedraw();
    }

    public void SetOccupiedMask(int mask)
    {
        _occupiedMask = mask;
        QueueRedraw();
    }

    public void SetTierState(int peakTier, int activeTierMask)
    {
        _peakTier = peakTier;
        _activeTierMask = activeTierMask;
        QueueRedraw();
    }

    public override void _Draw()
    {
        switch (Mode)
        {
            case WidgetKind.PulseIcon:
                DrawPulseIcon();
                break;
            case WidgetKind.DiamondIcon:
                DrawDiamondIcon();
                break;
            case WidgetKind.ReticleIcon:
                DrawReticleIcon();
                break;
            case WidgetKind.InfinityIcon:
                DrawInfinityIcon();
                break;
            case WidgetKind.EmblemIcon:
                DrawEmblemIcon();
                break;
            case WidgetKind.TickMeter:
                DrawTickMeter();
                break;
            case WidgetKind.SlotMeter:
                DrawSlotMeter();
                break;
            case WidgetKind.DiamondSpan:
                DrawDiamondSpan();
                break;
            case WidgetKind.TierTimeline:
                DrawTierTimeline();
                break;
            case WidgetKind.ForgeShowcase:
                DrawForgeShowcase();
                break;
            case WidgetKind.BeatBars:
                DrawBeatBars();
                break;
        }
    }

    private static bool IsAnimatedMode(WidgetKind kind) =>
        kind is WidgetKind.EmblemIcon or WidgetKind.ForgeShowcase or WidgetKind.BeatBars;

    private void DrawPulseIcon()
    {
        var w = Size.X;
        var h = Size.Y;
        var cy = h * 0.5f;
        var pts = new[]
        {
            new Vector2(2f, cy),
            new Vector2(w * 0.28f, cy),
            new Vector2(w * 0.42f, h * 0.16f),
            new Vector2(w * 0.58f, h * 0.84f),
            new Vector2(w * 0.72f, cy),
            new Vector2(w - 2f, cy)
        };
        DrawPolyline(pts, _electricCyan, 2f, antialiased: true);
    }

    private void DrawDiamondIcon()
    {
        var c = Size * 0.5f;
        var r = Mathf.Min(Size.X, Size.Y) * 0.44f;
        DrawDiamondOutline(c, r, _electricCyan, 2f);
        DrawDiamondOutline(c, r * 0.42f, _electricCyan, 1.5f);
    }

    private void DrawReticleIcon()
    {
        var w = Size.X;
        var h = Size.Y;
        var m = 2f;
        var arm = Mathf.Min(w, h) * 0.28f;
        DrawLine(new Vector2(m, m), new Vector2(m + arm, m), _electricCyan, 2f, true);
        DrawLine(new Vector2(m, m), new Vector2(m, m + arm), _electricCyan, 2f, true);
        DrawLine(new Vector2(w - m, m), new Vector2(w - m - arm, m), _electricCyan, 2f, true);
        DrawLine(new Vector2(w - m, m), new Vector2(w - m, m + arm), _electricCyan, 2f, true);
        DrawLine(new Vector2(m, h - m), new Vector2(m + arm, h - m), _electricCyan, 2f, true);
        DrawLine(new Vector2(m, h - m), new Vector2(m, h - m - arm), _electricCyan, 2f, true);
        DrawLine(new Vector2(w - m, h - m), new Vector2(w - m - arm, h - m), _electricCyan, 2f, true);
        DrawLine(new Vector2(w - m, h - m), new Vector2(w - m, h - m - arm), _electricCyan, 2f, true);

        var c = Size * 0.5f;
        DrawLine(c + new Vector2(-4f, 0f), c + new Vector2(4f, 0f), _electricCyan, 1.6f, true);
        DrawLine(c + new Vector2(0f, -4f), c + new Vector2(0f, 4f), _electricCyan, 1.6f, true);
    }

    private void DrawInfinityIcon()
    {
        var c = Size * 0.5f;
        var a = Size.X * 0.34f;
        var b = Size.Y * 0.34f;
        const int steps = 40;
        var pts = new Vector2[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var t = i * Mathf.Tau / steps;
            var denom = 1f + Mathf.Sin(t) * Mathf.Sin(t);
            var x = a * Mathf.Cos(t) / denom;
            var y = b * Mathf.Sin(t) * Mathf.Cos(t) / denom * 1.45f;
            pts[i] = c + new Vector2(x, y);
        }

        DrawPolyline(pts, _electricCyan, 2f, antialiased: true);
    }

    private void DrawEmblemIcon()
    {
        var c = Size * 0.5f;
        var rOuter = Mathf.Min(Size.X, Size.Y) * 0.44f;
        var rInner = rOuter * 0.48f;
        var rot = _elapsed * 0.35f;

        DrawArc(c, rOuter, 0f, Mathf.Tau, 24, _pureWhite, 1.8f, true);
        DrawArc(c, rInner, 0f, Mathf.Tau, 18, _electricCyan, 1.4f, true);
        for (var i = 0; i < 6; i++)
        {
            var a = rot + i * Mathf.Tau / 6f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            DrawLine(c + dir * rInner, c + dir * rOuter, _pureWhite, 1.5f, true);
        }
    }

    private void DrawTickMeter()
    {
        var count = Mathf.Max(BarCount, 8);
        var w = Size.X;
        var h = Size.Y;
        var activeCount = Mathf.RoundToInt(count * _fillRatio);
        var step = w / (count - 1);

        for (var i = 0; i < count; i++)
        {
            var x = i * step;
            var tall = i % 4 == 0 ? 1f : (i % 2 == 0 ? 0.68f : 0.42f);
            var barH = h * tall;
            var color = i < activeCount ? _electricCyan : _pureWhite;
            var width = i < activeCount ? 2.2f : 1.6f;
            DrawLine(new Vector2(x, h), new Vector2(x, h - barH), color, width, true);
        }
    }

    private void DrawSlotMeter()
    {
        const int slots = 16;
        var w = Size.X;
        var h = Size.Y;
        var gap = 5f;
        var cellW = (w - gap * (slots - 1)) / slots;

        for (var i = 0; i < slots; i++)
        {
            var x = i * (cellW + gap);
            var occupied = (_occupiedMask & (1 << i)) != 0;
            var barH = occupied ? h : h * 0.38f;
            var rect = new Rect2(x, h - barH, cellW, barH);
            DrawRect(rect, occupied ? _electricCyan : _faintWhite, filled: true);
        }
    }

    private void DrawDiamondSpan()
    {
        var cy = Size.Y * 0.5f;
        var pad = 6f;
        DrawLine(new Vector2(pad + 5f, cy), new Vector2(Size.X - pad - 5f, cy), _electricCyan, 1.8f, true);
        DrawDiamondOutline(new Vector2(pad, cy), 4.5f, _electricCyan, 1.8f);
        DrawDiamondOutline(new Vector2(Size.X - pad, cy), 4.5f, _electricCyan, 1.8f);
    }

    private void DrawTierTimeline()
    {
        var w = Size.X;
        var h = Size.Y;
        var axisY = h * 0.34f;
        var segCount = _tierValues.Length;
        var segW = w / segCount;

        // 水平主轴线
        DrawLine(new Vector2(0f, axisY), new Vector2(w, axisY), _pureWhite, 1.8f, true);

        var font = LabelFont ?? ThemeDB.FallbackFont;
        for (var i = 0; i < segCount; i++)
        {
            var x0 = i * segW;
            var cx = x0 + segW * 0.5f;
            var tier = _tierValues[i];
            var unlocked = _peakTier >= tier;
            var present = (_activeTierMask & (1 << i)) != 0;

            // 分隔竖线（首尾除外）
            if (i > 0)
                DrawLine(new Vector2(x0, axisY + 10f), new Vector2(x0, h - 8f), _softWhite, 1.2f, true);

            // 菱形节点（图 3 底部菱形时间轴特征）
            var center = new Vector2(cx, axisY);
            if (present)
            {
                DrawDiamondFilled(center, 6.5f, _electricCyan);
                DrawDiamondOutline(center, 6.5f, _pureWhite, 1.4f);
            }
            else if (unlocked)
            {
                DrawDiamondFilled(center, 6f, _kleinBlue);
                DrawDiamondOutline(center, 6f, _electricCyan, 2f);
            }
            else
            {
                DrawDiamondFilled(center, 5.5f, _kleinBlue);
                DrawDiamondOutline(center, 5.5f, _pureWhite, 1.6f);
            }

            // 刻度数值标签
            var label = tier < 10 ? $"0{tier}" : tier.ToString(CultureInfo.InvariantCulture);
            var textColor = present ? _electricCyan : (unlocked ? _pureWhite : _softWhite);
            DrawString(font, new Vector2(x0, h - 14f), label, HorizontalAlignment.Center, segW, 14, textColor);
        }
    }

    /// <summary>
    ///     右下工程核心视窗：左侧精确啮合旋转双齿轮（图 2），右侧旋转 3D 剖面线框立方体（图 1）。
    /// </summary>
    private void DrawForgeShowcase()
    {
        var w = Size.X;
        var h = Size.Y;

        // 左侧双啮合齿轮（12T + 8T，严格按齿比反向旋转，与右侧立方体保留充裕呼吸间距）
        var r1 = Mathf.Min(w * 0.135f, h * 0.26f);
        var r2 = r1 * (8f / 12f);
        var centerDist = r1 + r2 + 5.0f;
        var g1 = new Vector2(w * 0.21f, h * 0.58f);
        const float angleAxis = -0.52f;
        var g2 = g1 + new Vector2(Mathf.Cos(angleAxis), Mathf.Sin(angleAxis)) * centerDist;

        var theta1 = _elapsed * 0.55f;
        var theta2 = -theta1 * (12f / 8f) + Mathf.Pi / 8f;

        DrawBlueprintGear(g1, r1, 12, theta1);
        DrawBlueprintGear(g2, r2, 8, theta2);

        // 图 2 风格电光青折线引出标注
        var font = LabelFont ?? ThemeDB.FallbackFont;
        var calloutStart = g1 + new Vector2(-r1 * 0.68f, -r1 * 0.80f);
        var calloutKnee = calloutStart + new Vector2(-12f, -16f);
        var calloutEnd = calloutKnee + new Vector2(-34f, 0f);
        DrawPolyline([calloutStart, calloutKnee, calloutEnd], _electricCyan, 1.4f, true);
        DrawCircle(calloutStart, 2.5f, _electricCyan);
        DrawString(font, calloutEnd + new Vector2(0f, -5f), "12T", HorizontalAlignment.Left, 40f, 11, _pureWhite);

        // 右侧旋转 3D 线框立方体（图 1：实线可见棱 + 虚线背棱 + 斜线剖面顶/侧面）
        var cubeCenter = new Vector2(w * 0.79f, h * 0.52f);
        var cubeScale = Mathf.Min(w * 0.135f, h * 0.26f);
        DrawWireframeCube(cubeCenter, cubeScale, _elapsed * 0.48f);
    }

    private void DrawBlueprintGear(Vector2 center, float pitchRadius, int teeth, float angle)
    {
        var outerR = pitchRadius + 6.5f;
        var rootR = pitchRadius - 5.5f;
        var ringR = rootR - 5f;
        var hubR = rootR * 0.42f;

        // 齿廓多边形（每个齿 4 个控制点，梯形工程齿轮外形）
        var pts = new Vector2[teeth * 4 + 1];
        var step = Mathf.Tau / teeth;
        for (var i = 0; i < teeth; i++)
        {
            var a0 = angle + i * step;
            var a1 = a0 + step * 0.18f;
            var a2 = a0 + step * 0.44f;
            var a3 = a0 + step * 0.62f;

            pts[i * 4] = center + Polar(rootR, a0);
            pts[i * 4 + 1] = center + Polar(outerR, a1);
            pts[i * 4 + 2] = center + Polar(outerR, a2);
            pts[i * 4 + 3] = center + Polar(rootR, a3);
        }

        pts[^1] = pts[0];

        // 节圆虚线（电光青弱透明）
        DrawDashedCircle(center, pitchRadius, new Color(_electricCyan.R, _electricCyan.G, _electricCyan.B, 0.55f), 1.1f);
        // 齿轮外轮廓
        DrawPolyline(pts, _pureWhite, 1.6f, antialiased: true);
        // 内轮缘与轴心
        DrawArc(center, ringR, 0f, Mathf.Tau, 28, _pureWhite, 1.3f, true);
        DrawArc(center, hubR, 0f, Mathf.Tau, 20, _pureWhite, 1.4f, true);
        // 轮辐线条 + 中心小十字
        for (var i = 0; i < 4; i++)
        {
            var a = angle + i * Mathf.Pi * 0.5f;
            DrawLine(center + Polar(hubR, a), center + Polar(ringR, a), _softWhite, 1.4f, true);
        }

        DrawLine(center + new Vector2(-4f, 0f), center + new Vector2(4f, 0f), _electricCyan, 1.3f, true);
        DrawLine(center + new Vector2(0f, -4f), center + new Vector2(0f, 4f), _electricCyan, 1.3f, true);
    }

    private void DrawWireframeCube(Vector2 center, float scale, float yaw)
    {
        Project_cubeVertices(center, scale, yaw, out var transformed, out var projected);

        var edgeVisible = new bool[_cubeEdges.Length];
        var hatchedFaces = 0;
        foreach (var face in _cubeFaces)
        {
            var normal = (transformed[face[1]] - transformed[face[0]])
                .Cross(transformed[face[2]] - transformed[face[0]]);
            if (normal.Z <= 0f)
                continue;

            if (hatchedFaces < 2)
            {
                var poly = new[] { projected[face[0]], projected[face[1]], projected[face[2]], projected[face[3]] };
                DrawHatchedQuad(poly, hatchedFaces == 0 ? _electricCyan : new Color(1f, 1f, 1f, 0.55f), 5.5f);
                hatchedFaces++;
            }

            MarkVisibleEdges(face, edgeVisible);
        }

        for (var e = 0; e < _cubeEdges.Length; e++)
        {
            var (a, b) = _cubeEdges[e];
            if (edgeVisible[e])
                DrawLine(projected[a], projected[b], _pureWhite, 1.8f, true);
            else
                DrawDashedLine(projected[a], projected[b], _softWhite, 1.2f, 4f, aligned: true, antialiased: true);
        }
    }

    private static void Project_cubeVertices(
        Vector2 center, float scale, float yaw, out Vector3[] transformed, out Vector2[] projected)
    {
        const float pitch = 0.52f;
        var cosY = Mathf.Cos(yaw);
        var sinY = Mathf.Sin(yaw);
        var cosP = Mathf.Cos(pitch);
        var sinP = Mathf.Sin(pitch);

        transformed = new Vector3[_cubeVertices.Length];
        projected = new Vector2[_cubeVertices.Length];
        for (var i = 0; i < _cubeVertices.Length; i++)
        {
            var v = _cubeVertices[i];
            var rx = v.X * cosY - v.Z * sinY;
            var rz = v.X * sinY + v.Z * cosY;
            var ry = v.Y * cosP - rz * sinP;
            var fz = v.Y * sinP + rz * cosP;
            transformed[i] = new Vector3(rx, ry, fz);

            var perspective = 3.8f / (3.8f - fz * 0.55f);
            projected[i] = center + new Vector2(rx, ry) * (scale * perspective);
        }
    }

    private static void MarkVisibleEdges(int[] face, bool[] edgeVisible)
    {
        for (var e = 0; e < _cubeEdges.Length; e++)
        {
            var (ea, eb) = _cubeEdges[e];
            if (Array.IndexOf(face, ea) >= 0 && Array.IndexOf(face, eb) >= 0)
                edgeVisible[e] = true;
        }
    }

    private void DrawHatchedQuad(Vector2[] quad, Color color, float spacing)
    {
        var minX = float.MaxValue;
        var minY = float.MaxValue;
        var maxX = float.MinValue;
        var maxY = float.MinValue;
        foreach (var p in quad)
        {
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }

        // 用平行斜线与凸四边形求交裁剪，生成纯矢量 45° 剖面线
        var minSum = minX + minY;
        var maxSum = maxX + maxY;
        var hits = new List<Vector2>(4);

        for (var s = minSum; s <= maxSum; s += spacing)
        {
            hits.Clear();
            for (var i = 0; i < 4; i++)
            {
                var p0 = quad[i];
                var p1 = quad[(i + 1) % 4];
                var d0 = p0.X + p0.Y - s;
                var d1 = p1.X + p1.Y - s;
                if ((d0 <= 0f && d1 >= 0f) || (d0 >= 0f && d1 <= 0f))
                {
                    var denom = d1 - d0;
                    if (Mathf.Abs(denom) > 0.0001f)
                    {
                        var t = -d0 / denom;
                        hits.Add(p0.Lerp(p1, t));
                    }
                }
            }

            if (hits.Count >= 2)
                DrawLine(hits[0], hits[1], color, 1.0f, true);
        }
    }

    private void DrawBeatBars()
    {
        const int bars = 4;
        var w = Size.X;
        var h = Size.Y;
        var step = w / (bars - 1);
        for (var i = 0; i < bars; i++)
        {
            var phase = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_elapsed * 3.2f + i * 0.9f));
            var barH = h * (0.35f + 0.65f * phase);
            var y0 = (h - barH) * 0.5f;
            var color = i == 2 ? _electricCyan : _softWhite;
            DrawLine(new Vector2(i * step, y0), new Vector2(i * step, y0 + barH), color, 2f, true);
        }
    }

    private void DrawDashedCircle(Vector2 center, float radius, Color color, float width)
    {
        const int segments = 32;
        for (var i = 0; i < segments; i += 2)
        {
            var a0 = i * Mathf.Tau / segments;
            var a1 = (i + 1) * Mathf.Tau / segments;
            DrawLine(center + Polar(radius, a0), center + Polar(radius, a1), color, width, true);
        }
    }

    private void DrawDiamondOutline(Vector2 center, float radius, Color color, float width)
    {
        var pts = new[]
        {
            center + new Vector2(0f, -radius),
            center + new Vector2(radius, 0f),
            center + new Vector2(0f, radius),
            center + new Vector2(-radius, 0f),
            center + new Vector2(0f, -radius)
        };
        DrawPolyline(pts, color, width, antialiased: true);
    }

    private void DrawDiamondFilled(Vector2 center, float radius, Color color)
    {
        var pts = new[]
        {
            center + new Vector2(0f, -radius),
            center + new Vector2(radius, 0f),
            center + new Vector2(0f, radius),
            center + new Vector2(-radius, 0f)
        };
        DrawColoredPolygon(pts, color);
    }

    private static Vector2 Polar(float radius, float angle) =>
        new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
}
