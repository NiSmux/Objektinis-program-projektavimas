using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Rogue.Client.Entities;
using Rogue.Client.Subsystems;
using Rogue.Shared.Models;

namespace Rogue.Client.Rendering;

public class Renderer
{
    public const int TileSize = 60;
    public const int GridSize = 9;
    public const int HudHeight = 124;

    private const int MapPixels = GridSize * TileSize;

    // ---- Palette ----------------------------------------------------------
    private static readonly Color HudBg = Color.FromArgb(18, 20, 28);
    private static readonly Color HudPanel = Color.FromArgb(30, 33, 45);
    private static readonly Color HudBorder = Color.FromArgb(58, 63, 82);
    private static readonly Color TextMain = Color.FromArgb(235, 237, 245);
    private static readonly Color TextDim = Color.FromArgb(140, 146, 168);
    private static readonly Color Accent = Color.FromArgb(255, 200, 70);
    private static readonly Color HpHigh = Color.FromArgb(80, 220, 120);
    private static readonly Color HpMid = Color.FromArgb(245, 200, 60);
    private static readonly Color HpLow = Color.FromArgb(235, 70, 70);
    private static readonly Color ShieldColor = Color.FromArgb(80, 190, 255);
    private static readonly Color XpColor = Color.FromArgb(170, 110, 255);

    // ---- Fonts (created once, reused every frame) -------------------------
    private static readonly Font HudFont = new("Segoe UI", 8.5f, FontStyle.Regular);
    private static readonly Font HudBold = new("Segoe UI", 8.5f, FontStyle.Bold);
    private static readonly Font HudSmall = new("Segoe UI", 7.5f, FontStyle.Bold);
    private static readonly Font BadgeFont = new("Segoe UI", 11f, FontStyle.Bold);
    private static readonly Font FeedbackFont = new("Segoe UI", 12f, FontStyle.Bold);
    private static readonly Font BannerTitle = new("Segoe UI", 16f, FontStyle.Bold);
    private static readonly Font BannerText = new("Segoe UI", 10f, FontStyle.Regular);
    private static readonly Font CardKey = new("Segoe UI", 14f, FontStyle.Bold);
    private static readonly Font CardLabel = new("Segoe UI", 9f, FontStyle.Bold);

    private static readonly StringFormat Centered = new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    private static readonly StringFormat RightAligned = new()
    {
        Alignment = StringAlignment.Far,
        LineAlignment = StringAlignment.Center
    };

    // Static tile layer is cached and rebuilt only when the map changes.
    private Bitmap? _tileLayer;
    private int _tileLayerSignature;

    private static float Time => Environment.TickCount64 / 1000f;

    // =======================================================================
    //  World
    // =======================================================================

    public void Draw(
        Graphics g,
        IEnumerable<Player> players,
        IEnumerable<EnemyState> enemies,
        IEnumerable<TileState> tiles,
        IEnumerable<LootState> loot,
        Player? localPlayer = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var tileList = tiles as IList<TileState> ?? tiles.ToList();
        DrawTileLayer(g, tileList);
        DrawAnimatedTileEffects(g, tileList);

        foreach (var item in loot)
            DrawLoot(g, item);

        foreach (var enemy in enemies)
            DrawEnemy(g, enemy);

        foreach (var player in players)
            DrawPlayer(g, player, ReferenceEquals(player, localPlayer));

        DrawVignette(g);
    }

    private void DrawTileLayer(Graphics g, IList<TileState> tiles)
    {
        int signature = 17;
        foreach (var t in tiles)
            signature = unchecked(signature * 31 + (t.X * 97 + t.Y * 13 + (int)t.Type * 7919));

        if (_tileLayer == null || signature != _tileLayerSignature)
        {
            _tileLayer?.Dispose();
            _tileLayer = new Bitmap(MapPixels, MapPixels);
            using (var lg = Graphics.FromImage(_tileLayer))
            {
                lg.SmoothingMode = SmoothingMode.AntiAlias;
                lg.Clear(Color.FromArgb(14, 15, 20));
                foreach (var tile in tiles)
                    DrawTile(lg, tile);
            }
            _tileLayerSignature = signature;
        }

        g.DrawImageUnscaled(_tileLayer, 0, 0);
    }

    private static void DrawTile(Graphics g, TileState tile)
    {
        int px = tile.X * TileSize;
        int py = tile.Y * TileSize;
        var rect = new Rectangle(px, py, TileSize, TileSize);
        var rng = new Random(tile.X * 7349 + tile.Y * 1931 + (int)tile.Type);

        switch (tile.Type)
        {
            case TileType.WaterFloor:
                DrawFloor(g, rect, rng, Color.FromArgb(46, 96, 140), Color.FromArgb(34, 74, 112), Color.FromArgb(70, 130, 180));
                break;
            case TileType.LavaFloor:
                DrawFloor(g, rect, rng, Color.FromArgb(70, 38, 34), Color.FromArgb(52, 26, 24), Color.FromArgb(100, 55, 45));
                break;
            case TileType.WaterWall:
                DrawWall(g, rect, rng, Color.FromArgb(52, 66, 96), Color.FromArgb(26, 34, 54), Color.FromArgb(110, 170, 230));
                break;
            case TileType.LavaWall:
                DrawWall(g, rect, rng, Color.FromArgb(72, 52, 48), Color.FromArgb(36, 24, 22), Color.FromArgb(255, 110, 30));
                break;
            default:
                g.FillRectangle(Brushes.Magenta, rect);
                break;
        }
    }

    private static void DrawFloor(Graphics g, Rectangle r, Random rng, Color top, Color bottom, Color speck)
    {
        using (var bg = new LinearGradientBrush(r, top, bottom, LinearGradientMode.ForwardDiagonal))
            g.FillRectangle(bg, r);

        // Subtle stone flecks
        using var speckBrush = new SolidBrush(Color.FromArgb(70, speck));
        for (int i = 0; i < 6; i++)
        {
            float s = 2 + rng.Next(3);
            g.FillEllipse(speckBrush, r.X + rng.Next(4, TileSize - 6), r.Y + rng.Next(4, TileSize - 6), s, s);
        }

        // Soft tile seams
        using var seam = new Pen(Color.FromArgb(40, 0, 0, 0), 1f);
        g.DrawRectangle(seam, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    private static void DrawWall(Graphics g, Rectangle r, Random rng, Color face, Color shadow, Color glow)
    {
        // Base block with bevel
        using (var shadowBrush = new SolidBrush(shadow))
            g.FillRectangle(shadowBrush, r);
        var inner = Rectangle.Inflate(r, -3, -3);
        using (var faceBrush = new LinearGradientBrush(inner, ControlPaint.Light(face, 0.15f), face, LinearGradientMode.Vertical))
            g.FillRectangle(faceBrush, inner);

        // Brick pattern
        using var mortar = new Pen(Color.FromArgb(110, shadow), 2f);
        int rowH = inner.Height / 3;
        for (int row = 1; row < 3; row++)
            g.DrawLine(mortar, inner.Left, inner.Top + row * rowH, inner.Right, inner.Top + row * rowH);
        for (int row = 0; row < 3; row++)
        {
            int offset = row % 2 == 0 ? inner.Width / 2 : inner.Width / 4;
            int y0 = inner.Top + row * rowH;
            g.DrawLine(mortar, inner.Left + offset, y0, inner.Left + offset, y0 + rowH);
            if (row % 2 == 1)
                g.DrawLine(mortar, inner.Left + offset + inner.Width / 2, y0, inner.Left + offset + inner.Width / 2, y0 + rowH);
        }

        // Highlight / shadow edges
        using var light = new Pen(Color.FromArgb(70, 255, 255, 255), 2f);
        g.DrawLine(light, inner.Left, inner.Top, inner.Right, inner.Top);
        g.DrawLine(light, inner.Left, inner.Top, inner.Left, inner.Bottom);
        using var dark = new Pen(Color.FromArgb(120, 0, 0, 0), 2f);
        g.DrawLine(dark, inner.Left, inner.Bottom, inner.Right, inner.Bottom);
        g.DrawLine(dark, inner.Right, inner.Top, inner.Right, inner.Bottom);

        // Glowing cracks / runes in theme colour
        using var crack = new Pen(Color.FromArgb(150, glow), 1.5f);
        float cx = inner.Left + rng.Next(10, inner.Width - 10);
        float cy = inner.Top + 6;
        for (int i = 0; i < 3; i++)
        {
            float nx = cx + rng.Next(-8, 9);
            float ny = cy + rng.Next(8, 15);
            g.DrawLine(crack, cx, cy, nx, ny);
            cx = nx;
            cy = ny;
        }
    }

    private static void DrawAnimatedTileEffects(Graphics g, IList<TileState> tiles)
    {
        float t = Time;
        foreach (var tile in tiles)
        {
            float phase = t * 2f + tile.X * 0.7f + tile.Y * 1.3f;
            int px = tile.X * TileSize;
            int py = tile.Y * TileSize;

            if (tile.Type == TileType.WaterFloor)
            {
                // Gentle ripples
                using var ripple = new Pen(Color.FromArgb((int)(35 + 25 * MathF.Sin(phase)), 200, 235, 255), 1.5f);
                float y = py + TileSize * 0.35f + 4 * MathF.Sin(phase * 0.6f);
                g.DrawBezier(ripple, px + 8, y, px + 22, y - 4, px + 36, y + 4, px + 52, y);
                g.DrawBezier(ripple, px + 14, y + 18, px + 26, y + 14, px + 38, y + 22, px + 48, y + 18);
            }
            else if (tile.Type == TileType.LavaFloor)
            {
                // Pulsing ember glow
                int a = (int)(45 + 30 * MathF.Sin(phase));
                float ox = ((tile.X * 37 + tile.Y * 11) % 21) - 10;
                float oy = ((tile.X * 13 + tile.Y * 29) % 21) - 10;
                var area = new RectangleF(px + ox - 6, py + oy - 6, TileSize + 12, TileSize + 12);
                using var emberPath = EllipsePath(area);
                using var ember = new PathGradientBrush(emberPath)
                {
                    CenterColor = Color.FromArgb(a, 255, 100, 20),
                    SurroundColors = new[] { Color.FromArgb(0, 255, 100, 20) }
                };
                g.FillPath(ember, emberPath);
            }
        }
    }

    private static void DrawVignette(Graphics g)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(-MapPixels * 0.25f, -MapPixels * 0.25f, MapPixels * 1.5f, MapPixels * 1.5f);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Color.FromArgb(0, 0, 0, 0),
            SurroundColors = new[] { Color.FromArgb(150, 0, 0, 0) },
            FocusScales = new PointF(0.55f, 0.55f)
        };
        g.FillRectangle(brush, 0, 0, MapPixels, MapPixels);
    }

    // =======================================================================
    //  Entities
    // =======================================================================

    private static void DrawShadow(Graphics g, float cx, float bottom, float width)
    {
        using var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
        g.FillEllipse(shadow, cx - width / 2f, bottom - 6, width, 10);
    }

    private static void DrawPlayer(Graphics g, Player player, bool isLocal)
    {
        float px = player.X * TileSize;
        float py = player.Y * TileSize;
        float cx = px + TileSize / 2f;
        float cy = py + TileSize / 2f;
        bool alive = player.Health > 0;
        float radius = TileSize * 0.36f;

        DrawShadow(g, cx, py + TileSize - 4, radius * 1.8f);

        // Local player gets a pulsing ground ring so you can always find yourself
        if (isLocal && alive)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(Time * 4f);
            using var ring = new Pen(Color.FromArgb((int)(120 + 100 * pulse), Accent), 2f);
            float rr = radius + 6 + pulse * 2;
            g.DrawEllipse(ring, cx - rr, cy - rr, rr * 2, rr * 2);
        }

        // Attack swing drawn under the body
        float fLen = MathF.Sqrt(player.FacingDx * player.FacingDx + player.FacingDy * player.FacingDy);
        float ndx = fLen > 0.001f ? player.FacingDx / fLen : 1f;
        float ndy = fLen > 0.001f ? player.FacingDy / fLen : 0f;

        if (alive && fLen > 0.001f && player.AttackAnimTimer > 0f)
            DrawWhipSwing(g, player, cx, cy, ndx, ndy);

        // Body
        Color main = !alive ? Color.FromArgb(90, 90, 100)
                   : isLocal ? Color.FromArgb(70, 150, 255)
                   : Color.FromArgb(70, 210, 190);
        var body = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2);
        using (var bodyPath = EllipsePath(body))
        using (var bodyBrush = new PathGradientBrush(bodyPath))
        {
            bodyBrush.CenterPoint = new PointF(cx - radius * 0.35f, cy - radius * 0.4f);
            bodyBrush.CenterColor = ControlPaint.Light(main, 0.6f);
            bodyBrush.SurroundColors = new[] { ControlPaint.Dark(main, 0.1f) };
            g.FillEllipse(bodyBrush, body);
        }
        using (var outline = new Pen(Color.FromArgb(220, 15, 20, 35), 2f))
            g.DrawEllipse(outline, body);

        // Eyes looking toward facing direction
        if (alive)
        {
            float perpX = -ndy, perpY = ndx;
            float ex = cx + ndx * radius * 0.35f;
            float ey = cy + ndy * radius * 0.35f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = ex + perpX * side * radius * 0.35f;
                float y = ey + perpY * side * radius * 0.35f;
                g.FillEllipse(Brushes.White, x - 4, y - 4, 8, 8);
                g.FillEllipse(Brushes.Black, x - 2 + ndx * 1.5f, y - 2 + ndy * 1.5f, 4, 4);
            }
        }
        else
        {
            g.DrawString("✕", HudBold, Brushes.White, new RectangleF(body.X, body.Y, body.Width, body.Height), Centered);
        }

        // Bars
        float barW = TileSize * 0.8f;
        float barX = cx - barW / 2f;
        DrawBar(g, barX, py - 4, barW, 6, player.Health, player.MaxHealth, HealthColor(player.Health, player.MaxHealth));
        if (player.MaxShield > 0f)
            DrawBar(g, barX, py - 10, barW, 4, player.Shield, player.MaxShield, ShieldColor);
    }

    private static void DrawWhipSwing(Graphics g, Player player, float cx, float cy, float ndx, float ndy)
    {
        float reach = (player.WeaponReach > 0f ? player.WeaponReach * 0.75f : 1.2f) * TileSize;
        float halfWidth = (player.WeaponHalfWidth > 0f ? player.WeaponHalfWidth * 0.6f : 0.6f) * TileSize;
        float endX = cx + ndx * reach;
        float endY = cy + ndy * reach;
        float perpX = -ndy, perpY = ndx;

        // Swept area
        using (var arc = new GraphicsPath())
        {
            arc.AddPolygon(new[]
            {
                new PointF(cx + perpX * 6, cy + perpY * 6),
                new PointF(endX + perpX * halfWidth, endY + perpY * halfWidth),
                new PointF(endX + ndx * 8, endY + ndy * 8),
                new PointF(endX - perpX * halfWidth, endY - perpY * halfWidth),
                new PointF(cx - perpX * 6, cy - perpY * 6),
            });
            using var fill = new SolidBrush(Color.FromArgb(70, 255, 220, 90));
            g.FillPath(fill, arc);
        }

        // Curved whip lash
        using var glow = new Pen(Color.FromArgb(90, 255, 200, 60), 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var lash = new Pen(Color.FromArgb(255, 255, 235, 150), 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var ctrl = new PointF(cx + ndx * reach * 0.5f + perpX * halfWidth * 0.6f, cy + ndy * reach * 0.5f + perpY * halfWidth * 0.6f);
        var tip1 = new PointF(endX - perpX * halfWidth, endY - perpY * halfWidth);
        var tip2 = new PointF(endX + perpX * halfWidth, endY + perpY * halfWidth);
        g.DrawBezier(glow, new PointF(cx, cy), ctrl, ctrl, new PointF(endX, endY));
        g.DrawBezier(lash, new PointF(cx, cy), ctrl, ctrl, new PointF(endX, endY));
        g.DrawLine(glow, tip1, tip2);
        g.DrawLine(lash, tip1, tip2);
    }

    private static void DrawEnemy(Graphics g, EnemyState enemy)
    {
        float px = enemy.X * TileSize;
        float py = enemy.Y * TileSize;
        float cx = px + TileSize / 2f;
        float cy = py + TileSize / 2f;
        float bob = MathF.Sin(Time * 5f + enemy.Id) * 1.5f;

        float size = enemy.Type switch
        {
            EnemyType.Tank => TileSize * 0.84f,
            EnemyType.Fast => TileSize * 0.6f,
            _ => TileSize * 0.7f
        };

        DrawShadow(g, cx, py + TileSize - 4, size * 0.9f);

        Color main = enemy.Type switch
        {
            EnemyType.Basic => Color.FromArgb(230, 80, 60),
            EnemyType.Fast => Color.FromArgb(250, 205, 50),
            EnemyType.Tank => Color.FromArgb(150, 100, 220),
            _ => Color.White
        };

        using var path = new GraphicsPath();
        float half = size / 2f;
        float top = cy - half + bob;

        switch (enemy.Type)
        {
            case EnemyType.Fast:
                // Spiky diamond
                path.AddPolygon(new[]
                {
                    new PointF(cx, top),
                    new PointF(cx + half, cy + bob),
                    new PointF(cx, cy + half + bob),
                    new PointF(cx - half, cy + bob),
                });
                break;
            case EnemyType.Tank:
                // Armoured hexagon
                var pts = new PointF[6];
                for (int i = 0; i < 6; i++)
                {
                    float a = MathF.PI / 3f * i + MathF.PI / 6f;
                    pts[i] = new PointF(cx + half * MathF.Cos(a), cy + bob + half * MathF.Sin(a));
                }
                path.AddPolygon(pts);
                break;
            default:
                // Slime blob: rounded top, flat-ish bottom
                path.AddArc(cx - half, top, size, size * 1.1f, 180, 180);
                path.AddLine(cx + half, top + size * 0.55f, cx + half * 0.9f, cy + half + bob);
                path.AddLine(cx - half * 0.9f, cy + half + bob, cx - half, top + size * 0.55f);
                path.CloseFigure();
                break;
        }

        var bounds = path.GetBounds();
        using (var fill = new LinearGradientBrush(bounds, ControlPaint.Light(main, 0.4f), ControlPaint.Dark(main, 0.15f), LinearGradientMode.Vertical))
            g.FillPath(fill, path);
        using (var outline = new Pen(Color.FromArgb(230, 20, 15, 25), 2f) { LineJoin = LineJoin.Round })
            g.DrawPath(outline, path);

        // Angry eyes
        float eyeY = cy - size * 0.08f + bob;
        float eyeGap = size * 0.18f;
        float eyeR = enemy.Type == EnemyType.Tank ? 3.5f : 3f;
        using (var brow = new Pen(Color.FromArgb(30, 10, 10), 2f))
        {
            g.DrawLine(brow, cx - eyeGap - 5, eyeY - 6, cx - eyeGap + 4, eyeY - 3);
            g.DrawLine(brow, cx + eyeGap + 5, eyeY - 6, cx + eyeGap - 4, eyeY - 3);
        }
        g.FillEllipse(Brushes.White, cx - eyeGap - eyeR, eyeY - eyeR, eyeR * 2, eyeR * 2);
        g.FillEllipse(Brushes.White, cx + eyeGap - eyeR, eyeY - eyeR, eyeR * 2, eyeR * 2);
        g.FillEllipse(Brushes.Black, cx - eyeGap - 1.5f, eyeY - 1.5f, 3, 3);
        g.FillEllipse(Brushes.Black, cx + eyeGap - 1.5f, eyeY - 1.5f, 3, 3);

        float barW = TileSize * 0.7f;
        DrawBar(g, cx - barW / 2f, py - 4, barW, 5, enemy.Health, enemy.MaxHealth, HpLow);
    }

    private static void DrawLoot(Graphics g, LootState item)
    {
        float cx = item.X * TileSize + TileSize / 2f;
        float cy = item.Y * TileSize + TileSize / 2f;
        float bob = MathF.Sin(Time * 3f + item.X * 2f + item.Y) * 3f;
        const float size = 16;

        DrawShadow(g, cx, cy + size, size);

        Color glowColor = item.Type == LootType.Coin ? Color.FromArgb(255, 210, 60) : Color.FromArgb(90, 240, 120);
        using (var glowPath = EllipsePath(new RectangleF(cx - size * 1.2f, cy - size * 1.2f + bob, size * 2.4f, size * 2.4f)))
        using (var glow = new PathGradientBrush(glowPath) { CenterColor = Color.FromArgb(110, glowColor), SurroundColors = new[] { Color.FromArgb(0, glowColor) } })
            g.FillPath(glow, glowPath);

        var r = new RectangleF(cx - size / 2f, cy - size / 2f + bob, size, size);
        if (item.Type == LootType.Coin)
        {
            // Spinning coin: squash horizontally over time
            float squash = MathF.Abs(MathF.Cos(Time * 3f + item.X));
            var coin = new RectangleF(cx - size / 2f * Math.Max(squash, 0.2f), r.Y, size * Math.Max(squash, 0.2f), size);
            using var fill = new LinearGradientBrush(r, Color.FromArgb(255, 240, 140), Color.FromArgb(220, 160, 20), LinearGradientMode.Vertical);
            g.FillEllipse(fill, coin);
            using var edge = new Pen(Color.FromArgb(150, 100, 10), 1.5f);
            g.DrawEllipse(edge, coin);
        }
        else
        {
            using var fill = new LinearGradientBrush(r, Color.FromArgb(150, 255, 170), Color.FromArgb(40, 170, 80), LinearGradientMode.Vertical);
            g.FillEllipse(fill, r);
            using var edge = new Pen(Color.FromArgb(20, 90, 40), 1.5f);
            g.DrawEllipse(edge, r);
            using var cross = new Pen(Color.White, 2.5f);
            g.DrawLine(cross, cx - 4, cy + bob, cx + 4, cy + bob);
            g.DrawLine(cross, cx, cy - 4 + bob, cx, cy + 4 + bob);
        }
    }

    /// <summary>
    /// Renders floating combat feedback numbers and notifications.
    /// </summary>
    public void DrawFeedback(Graphics g, IEnumerable<FloatingCombatText> texts)
    {
        foreach (var text in texts)
        {
            float alpha = Math.Clamp(text.Lifetime / text.MaxLifetime, 0f, 1f);
            // Pop in slightly larger, then settle
            float age = text.MaxLifetime - text.Lifetime;
            float scale = 1f + Math.Max(0f, 0.35f - age) * 1.2f;

            float px = text.X * TileSize + TileSize / 2f;
            float py = text.Y * TileSize;

            using var path = new GraphicsPath();
            path.AddString(text.Text, FeedbackFont.FontFamily, (int)FeedbackFont.Style,
                g.DpiY * FeedbackFont.SizeInPoints / 72f * scale, new PointF(px, py), Centered);

            using var outline = new Pen(Color.FromArgb((int)(alpha * 220), 10, 10, 15), 3.5f) { LineJoin = LineJoin.Round };
            using var fill = new SolidBrush(Color.FromArgb((int)(alpha * 255), text.Color));
            g.DrawPath(outline, path);
            g.FillPath(fill, path);
        }
    }

    // =======================================================================
    //  HUD
    // =======================================================================

    /// <summary>
    /// Renders the in-game status panel and keybinding strip below the map.
    /// </summary>
    public void DrawHud(Graphics g, Player localPlayer, string connectionStatus, int enemyCount)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        int top = MapPixels;
        using (var bg = new LinearGradientBrush(new Rectangle(0, top, MapPixels, HudHeight), HudPanel, HudBg, LinearGradientMode.Vertical))
            g.FillRectangle(bg, 0, top, MapPixels, HudHeight);
        using (var accentLine = new Pen(Color.FromArgb(160, Accent), 2f))
            g.DrawLine(accentLine, 0, top + 1, MapPixels, top + 1);

        const int pad = 12;

        // --- Left column: vitals ------------------------------------------
        int y = top + 12;
        const int barW = 260;
        DrawLabel(g, "HP", pad, y, HpHigh);
        DrawBar(g, pad + 28, y + 1, barW, 16, localPlayer.Health, localPlayer.MaxHealth,
            HealthColor(localPlayer.Health, localPlayer.MaxHealth),
            $"{localPlayer.Health:0} / {localPlayer.MaxHealth:0}");

        y += 24;
        DrawLabel(g, "SH", pad, y - 2, ShieldColor);
        if (localPlayer.MaxShield > 0f)
            DrawBar(g, pad + 28, y + 1, barW, 9, localPlayer.Shield, localPlayer.MaxShield, ShieldColor);
        else
            DrawBar(g, pad + 28, y + 1, barW, 9, 0, 1, ShieldColor);

        // --- Right column: stat chips ---------------------------------------
        int chipX = pad + 28 + barW + 14;
        int chipW = (MapPixels - chipX - pad - 6) / 2;
        DrawChip(g, chipX, top + 10, chipW, "COINS", localPlayer.Coins.ToString(), Accent);
        DrawChip(g, chipX + chipW + 6, top + 10, chipW, "FOES", enemyCount.ToString(), HpLow);

        bool online = connectionStatus.Equals("Connected", StringComparison.OrdinalIgnoreCase);
        bool connecting = connectionStatus.StartsWith("Connecting", StringComparison.OrdinalIgnoreCase);
        Color statusColor = online ? HpHigh : connecting ? HpMid : HpLow;
        string weapon = $"{localPlayer.WeaponName}  ·  {localPlayer.WeaponDamage:0} dmg";
        DrawWeaponLine(g, chipX, top + 44, MapPixels - chipX - pad, weapon, connectionStatus, statusColor);

        // --- Level + XP -----------------------------------------------------
        y = top + 62;
        DrawLevelBadge(g, pad, y, localPlayer.Level);
        int xpX = pad + 46;
        int xpW = MapPixels - xpX - pad;
        if (localPlayer.NextLevelExperience > 0)
            DrawBar(g, xpX, y + 7, xpW, 12, localPlayer.Experience, localPlayer.NextLevelExperience, XpColor,
                $"XP  {localPlayer.Experience} / {localPlayer.NextLevelExperience}");
        else
            DrawBar(g, xpX, y + 7, xpW, 12, 1, 1, Accent, "MAX LEVEL");

        // --- Controls strip -------------------------------------------------
        DrawControls(g, pad, top + HudHeight - 26);

        DrawProgressOverlay(g, localPlayer);
    }

    private static void DrawLabel(Graphics g, string text, int x, int y, Color color)
    {
        using var brush = new SolidBrush(color);
        g.DrawString(text, HudBold, brush, x, y);
    }

    private static void DrawChip(Graphics g, int x, int y, int w, string label, string value, Color color)
    {
        var rect = new RectangleF(x, y, w, 28);
        using (var path = RoundedRect(rect, 6))
        {
            using var fill = new SolidBrush(Color.FromArgb(40, 44, 60));
            g.FillPath(fill, path);
            using var border = new Pen(Color.FromArgb(120, color), 1f);
            g.DrawPath(border, path);
        }

        using var dot = new SolidBrush(color);
        g.FillEllipse(dot, x + 7, y + 10, 8, 8);
        using var dim = new SolidBrush(TextDim);
        g.DrawString(label, HudSmall, dim, x + 18, y + 7);
        using var main = new SolidBrush(TextMain);
        var valueRect = new RectangleF(x, y, w - 8, 28);
        g.DrawString(value, BadgeFont, main, valueRect, RightAligned);
    }

    private static void DrawWeaponLine(Graphics g, int x, int y, int w, string weapon, string status, Color statusColor)
    {
        using var main = new SolidBrush(TextDim);
        g.DrawString(weapon, HudSmall, main, x, y);

        var size = g.MeasureString(status, HudSmall);
        float sx = x + w - size.Width;
        using var dot = new SolidBrush(statusColor);
        g.FillEllipse(dot, sx - 10, y + 4, 7, 7);
        using var statusBrush = new SolidBrush(statusColor);
        g.DrawString(status, HudSmall, statusBrush, sx, y);
    }

    private static void DrawLevelBadge(Graphics g, int x, int y, int level)
    {
        var rect = new RectangleF(x, y, 38, 26);
        using var path = RoundedRect(rect, 6);
        using var fill = new LinearGradientBrush(rect, Color.FromArgb(200, 150, 255), Color.FromArgb(110, 60, 200), LinearGradientMode.Vertical);
        g.FillPath(fill, path);
        using var border = new Pen(Color.FromArgb(220, 255, 255, 255), 1f);
        g.DrawPath(border, path);
        g.DrawString($"Lv{level}", HudBold, Brushes.White, rect, Centered);
    }

    private static void DrawControls(Graphics g, int x, int y)
    {
        (string key, string action)[] controls =
        {
            ("WASD", "Move"), ("MOUSE", "Aim"), ("SPACE", "Dash"), ("Q", "Potion"), ("Z", "Recall"), ("F1", "Dev")
        };

        using var keyFill = new SolidBrush(Color.FromArgb(50, 55, 74));
        using var keyBorder = new Pen(Color.FromArgb(90, 96, 120), 1f);
        using var keyShadow = new SolidBrush(Color.FromArgb(20, 22, 30));
        using var keyText = new SolidBrush(TextMain);
        using var actionText = new SolidBrush(TextDim);

        float cx = x;
        foreach (var (key, action) in controls)
        {
            float kw = Math.Max(22, g.MeasureString(key, HudSmall).Width + 8);
            var keyRect = new RectangleF(cx, y, kw, 18);

            using (var shadowPath = RoundedRect(new RectangleF(keyRect.X, keyRect.Y + 2, keyRect.Width, keyRect.Height), 4))
                g.FillPath(keyShadow, shadowPath);
            using (var keyPath = RoundedRect(keyRect, 4))
            {
                g.FillPath(keyFill, keyPath);
                g.DrawPath(keyBorder, keyPath);
            }
            g.DrawString(key, HudSmall, keyText, keyRect, Centered);

            cx += kw + 4;
            g.DrawString(action, HudFont, actionText, cx, y + 1);
            cx += g.MeasureString(action, HudFont).Width + 10;
        }
    }

    /// <summary>Centered panel over the map while the team's experience system is in the LevelUp or ChoosingUpgrade state.</summary>
    private void DrawProgressOverlay(Graphics g, Player player)
    {
        bool levelUp = player.ProgressState == "LevelUp";
        bool choosing = player.ProgressState == "ChoosingUpgrade";
        if (!levelUp && !choosing)
            return;

        bool showCards = choosing && player.UpgradePending;
        string title = choosing && !player.UpgradePending ? "Upgrade chosen" : "TEAM LEVEL UP!";
        string subtitle = levelUp ? $"Your team reached level {player.Level}"
                        : showCards ? "Choose an upgrade"
                        : "Waiting for teammates to choose...";

        // Dim the map
        using (var dim = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            g.FillRectangle(dim, 0, 0, MapPixels, MapPixels);

        var panel = OverlayPanel(showCards);

        using (var path = RoundedRect(panel, 12))
        {
            using var fill = new LinearGradientBrush(panel, Color.FromArgb(240, 40, 36, 60), Color.FromArgb(240, 20, 20, 32), LinearGradientMode.Vertical);
            g.FillPath(fill, path);
            float pulse = 0.5f + 0.5f * MathF.Sin(Time * 3f);
            using var border = new Pen(Color.FromArgb((int)(150 + 105 * pulse), Accent), 2f);
            g.DrawPath(border, path);
        }

        using var titleBrush = new SolidBrush(Accent);
        g.DrawString(title, BannerTitle, titleBrush, new RectangleF(panel.X, panel.Y + 14, panel.Width, 32), Centered);
        using var subBrush = new SolidBrush(TextMain);
        g.DrawString(subtitle, BannerText, subBrush, new RectangleF(panel.X, panel.Y + 48, panel.Width, 22), Centered);

        if (!showCards)
            return;

        for (int i = 0; i < UpgradeCards.Length; i++)
        {
            var (key, label, _, color) = UpgradeCards[i];
            var rect = UpgradeCardRect(i);
            bool hovered = PointerPosition is { } p && rect.Contains(p);
            if (hovered)
                rect.Inflate(4, 4);

            using var path = RoundedRect(rect, 8);
            using var fill = new LinearGradientBrush(rect,
                hovered ? Color.FromArgb(90, 96, 130) : Color.FromArgb(60, 64, 88),
                hovered ? Color.FromArgb(50, 54, 76) : Color.FromArgb(36, 38, 54),
                LinearGradientMode.Vertical);
            g.FillPath(fill, path);
            using var border = new Pen(hovered ? ControlPaint.Light(color, 0.5f) : color, hovered ? 3f : 2f);
            g.DrawPath(border, path);

            float cardW = rect.Width;
            var keyRect = new RectangleF(rect.X + (cardW - 34) / 2f, rect.Y + 12, 34, 34);
            using (var keyPath = RoundedRect(keyRect, 6))
            {
                using var keyFill = new SolidBrush(color);
                g.FillPath(keyFill, keyPath);
            }
            g.DrawString(key, CardKey, Brushes.White, keyRect, Centered);
            using var labelBrush = new SolidBrush(TextMain);
            g.DrawString(label, CardLabel, labelBrush, new RectangleF(rect.X, rect.Y + 54, cardW, 28), Centered);
        }

        using var hintBrush = new SolidBrush(TextDim);
        g.DrawString("Press 1, 2 or 3 — or click a card", HudFont, hintBrush,
            new RectangleF(panel.X, panel.Bottom - 28, panel.Width, 20), Centered);
    }

    // ---- Upgrade cards (shared by drawing and mouse hit-testing) ----------

    private static readonly (string Key, string Label, string Upgrade, Color Color)[] UpgradeCards =
    {
        ("1", "Damage", "damage", HpLow), ("2", "Speed", "speed", ShieldColor), ("3", "Range", "range", HpHigh)
    };

    private const float CardW = 100, CardH = 92, CardGap = 14;

    /// <summary>Last mouse position over the game, in screen pixels (used for hover highlights).</summary>
    public PointF? PointerPosition { get; set; }

    /// <summary>The upgrade whose card is under <paramref name="point"/>, or null when no card is shown there.</summary>
    public string? HitTestUpgradeCard(PointF point, Player player)
    {
        if (player.ProgressState != "ChoosingUpgrade" || !player.UpgradePending)
            return null;

        for (int i = 0; i < UpgradeCards.Length; i++)
            if (UpgradeCardRect(i).Contains(point))
                return UpgradeCards[i].Upgrade;

        return null;
    }

    private static RectangleF OverlayPanel(bool showCards)
    {
        const float w = 380;
        float h = showCards ? 222 : 96;
        return new RectangleF((MapPixels - w) / 2f, (MapPixels - h) / 2f, w, h);
    }

    private static RectangleF UpgradeCardRect(int index)
    {
        var panel = OverlayPanel(showCards: true);
        float startX = panel.X + (panel.Width - (CardW * 3 + CardGap * 2)) / 2f;
        return new RectangleF(startX + index * (CardW + CardGap), panel.Y + 84, CardW, CardH);
    }

    // =======================================================================
    //  Helpers
    // =======================================================================

    private static Color HealthColor(float current, float max)
    {
        float pct = max > 0 ? current / max : 0;
        return pct > 0.6f ? HpHigh : pct > 0.3f ? HpMid : HpLow;
    }

    private static void DrawBar(Graphics g, float x, float y, float width, float height, float current, float max, Color color, string? label = null)
    {
        if (max <= 0f) return;

        var rect = new RectangleF(x, y, width, height);
        float radius = Math.Min(height / 2f, 6f);

        using (var bgPath = RoundedRect(rect, radius))
        {
            using var bg = new SolidBrush(Color.FromArgb(200, 12, 12, 18));
            g.FillPath(bg, bgPath);
        }

        float pct = Math.Clamp(current / max, 0f, 1f);
        if (pct > 0f)
        {
            var fillRect = new RectangleF(x, y, Math.Max(width * pct, height), height);
            using var fillPath = RoundedRect(fillRect, radius);
            using var fill = new LinearGradientBrush(
                new RectangleF(x, y - 1, width, height + 2),
                ControlPaint.Light(color, 0.35f), ControlPaint.Dark(color, 0.1f), LinearGradientMode.Vertical);
            g.FillPath(fill, fillPath);

            // Gloss
            if (height >= 6)
            {
                using var gloss = new SolidBrush(Color.FromArgb(60, 255, 255, 255));
                g.FillRectangle(gloss, fillRect.X + radius / 2, y + 1, fillRect.Width - radius, height * 0.35f);
            }
        }

        using (var borderPath = RoundedRect(rect, radius))
        using (var border = new Pen(Color.FromArgb(180, 0, 0, 0), 1f))
            g.DrawPath(border, borderPath);

        if (label != null)
        {
            using var shadow = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            g.DrawString(label, HudSmall, shadow, new RectangleF(x + 1, y + 1, width, height), Centered);
            g.DrawString(label, HudSmall, Brushes.White, rect, Centered);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static GraphicsPath EllipsePath(RectangleF r)
    {
        var path = new GraphicsPath();
        path.AddEllipse(r);
        return path;
    }
}
