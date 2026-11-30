using Rogue.Client.Entities;
using Rogue.Client.Subsystems;
using Rogue.Shared.Models;

namespace Rogue.Client.Rendering;

public class Renderer
{
    public const int TileSize = 32;
    public const int GridSize = 9;
    public const int HudHeight = 58;

    private static readonly Brush WaterWallBrush = new SolidBrush(Color.FromArgb(30, 80, 170));
    private static readonly Brush WaterFloorBrush = new SolidBrush(Color.FromArgb(130, 180, 235));
    private static readonly Brush LavaWallBrush = new SolidBrush(Color.FromArgb(210, 60, 0));
    private static readonly Brush LavaFloorBrush = new SolidBrush(Color.FromArgb(90, 35, 25));

    public void Draw(
        Graphics g,
        IEnumerable<Player> players,
        IEnumerable<EnemyState> enemies,
        IEnumerable<TileState> tiles,
        IEnumerable<LootState> loot)
    {
        foreach (var tile in tiles)
            DrawTile(g, tile);

        DrawGrid(g);

        foreach (var item in loot)
            DrawLoot(g, item);

        foreach (var enemy in enemies)
            DrawEnemy(g, enemy);

        foreach (var player in players)
            DrawPlayer(g, player);
    }

    private void DrawTile(Graphics g, TileState tile)
    {
        Brush brush = tile.Type switch
        {
            TileType.WaterWall => WaterWallBrush,
            TileType.WaterFloor => WaterFloorBrush,
            TileType.LavaWall => LavaWallBrush,
            TileType.LavaFloor => LavaFloorBrush,
            _ => Brushes.Magenta
        };

        int px = tile.X * TileSize;
        int py = tile.Y * TileSize;

        g.FillRectangle(brush, px, py, TileSize, TileSize);

        bool isWall = tile.Type is TileType.WaterWall or TileType.LavaWall;
        if (isWall)
        {
            g.DrawRectangle(Pens.Black, px + 2, py + 2, TileSize - 4, TileSize - 4);
            string mark = tile.Type == TileType.WaterWall ? "~" : "^";
            g.DrawString(mark, SystemFonts.DefaultFont, Brushes.White, px + 11, py + 9);
        }
    }

    private void DrawGrid(Graphics g)
    {
        Pen pen = Pens.Gray;

        for (int i = 0; i <= GridSize; i++)
        {
            g.DrawLine(pen, i * TileSize, 0, i * TileSize, GridSize * TileSize);
            g.DrawLine(pen, 0, i * TileSize, GridSize * TileSize, i * TileSize);
        }
    }

    private void DrawPlayer(Graphics g, Player player)
    {
        float px = player.X * TileSize;
        float py = player.Y * TileSize;

        // Player body
        g.FillEllipse(
            player.Health > 0 ? Brushes.DodgerBlue : Brushes.DimGray,
            px,
            py,
            TileSize,
            TileSize);

        // Facing direction & visual line of attack
        float fLen = MathF.Sqrt(player.FacingDx * player.FacingDx + player.FacingDy * player.FacingDy);
        if (fLen > 0.001f && player.Health > 0)
        {
            float ndx = player.FacingDx / fLen;
            float ndy = player.FacingDy / fLen;

            float centerX = px + TileSize / 2f;
            float centerY = py + TileSize / 2f;

            // Attack line & slash ONLY appears when an attack is actively being executed
            if (player.AttackAnimTimer > 0f)
            {
                float reachPixels = (player.WeaponReach > 0f ? player.WeaponReach * 0.75f : 1.2f) * TileSize;
                float endX = centerX + ndx * reachPixels;
                float endY = centerY + ndy * reachPixels;

                // Bright golden attack beam
                using var attackPen = new Pen(Color.FromArgb(240, 255, 215, 0), 3f);
                g.DrawLine(attackPen, centerX, centerY, endX, endY);

                // Whip slash cross-bar showing sweep area
                float perpX = -ndy;
                float perpY = ndx;
                float halfWidthPixels = (player.WeaponHalfWidth > 0f ? player.WeaponHalfWidth * 0.6f : 0.6f) * TileSize;
                using var slashPen = new Pen(Color.FromArgb(255, 255, 240, 120), 2.5f);
                g.DrawLine(
                    slashPen,
                    endX - perpX * halfWidthPixels,
                    endY - perpY * halfWidthPixels,
                    endX + perpX * halfWidthPixels,
                    endY + perpY * halfWidthPixels);
            }

            // Always visible: small indicator dot on the player showing facing orientation
            float indicatorX = centerX + ndx * (TileSize / 2f - 4) - 3;
            float indicatorY = centerY + ndy * (TileSize / 2f - 4) - 3;
            g.FillEllipse(Brushes.White, indicatorX, indicatorY, 6, 6);
        }

        // Health bar above player
        DrawHealthBar(g, px, py - 6, TileSize, 4, player.Health, player.MaxHealth, Brushes.LimeGreen);

        // Shield bar just above the health bar
        if (player.MaxShield > 0f)
            DrawHealthBar(g, px, py - 10, TileSize, 3, player.Shield, player.MaxShield, Brushes.DeepSkyBlue);
    }

    private void DrawEnemy(Graphics g, EnemyState enemy)
    {
        Brush brush = enemy.Type switch
        {
            EnemyType.Basic => Brushes.OrangeRed,
            EnemyType.Fast => Brushes.Yellow,
            EnemyType.Tank => Brushes.MediumPurple,
            _ => Brushes.White
        };

        string label = enemy.Type switch
        {
            EnemyType.Basic => "B",
            EnemyType.Fast => "F",
            EnemyType.Tank => "T",
            _ => "?"
        };

        float px = enemy.X * TileSize;
        float py = enemy.Y * TileSize;

        g.FillRectangle(brush, px, py, TileSize, TileSize);
        g.DrawString(label, SystemFonts.DefaultFont, Brushes.Black, px + 10, py + 8);

        // Enemy health bar above enemy
        DrawHealthBar(g, px, py - 6, TileSize, 4, enemy.Health, enemy.MaxHealth, Brushes.Red);
    }

    private void DrawLoot(Graphics g, LootState item)
    {
        const int size = 12;
        float px = item.X * TileSize + (TileSize - size) / 2f;
        float py = item.Y * TileSize + (TileSize - size) / 2f;

        if (item.Type == LootType.Coin)
        {
            g.FillEllipse(Brushes.Gold, px, py, size, size);
            g.DrawEllipse(Pens.DarkGoldenrod, px, py, size, size);
        }
        else
        {
            g.FillEllipse(Brushes.LimeGreen, px, py, size, size);
            g.DrawString("+", SystemFonts.DefaultFont, Brushes.White, px + 1, py - 1);
        }
    }

    private static void DrawHealthBar(Graphics g, float x, float y, float width, float height, float current, float max, Brush fillBrush)
    {
        if (max <= 0f) return;

        // Background
        g.FillRectangle(Brushes.Black, x, y, width, height);

        // Health fill
        float pct = Math.Clamp(current / max, 0f, 1f);
        if (pct > 0f)
        {
            g.FillRectangle(fillBrush, x, y, width * pct, height);
        }

        // Border
        g.DrawRectangle(Pens.DarkSlateGray, x, y, width, height);
    }

    /// <summary>
    /// Renders floating combat feedback numbers and notifications.
    /// </summary>
    public void DrawFeedback(Graphics g, IEnumerable<FloatingCombatText> texts)
    {
        using var font = new Font(FontFamily.GenericSansSerif, 10f, FontStyle.Bold);
        foreach (var text in texts)
        {
            float alpha = Math.Clamp(text.Lifetime / text.MaxLifetime, 0f, 1f);
            int a = (int)(alpha * 255);
            using var brush = new SolidBrush(Color.FromArgb(a, text.Color));

            float px = text.X * TileSize;
            float py = text.Y * TileSize;
            g.DrawString(text.Text, font, brush, px, py);
        }
    }

    /// <summary>
    /// Renders an in-game status bar and keybinding cheat-sheet below the grid.
    /// </summary>
    public void DrawHud(Graphics g, Player localPlayer, string connectionStatus, int enemyCount)
    {
        int hudTop = GridSize * TileSize;
        int hudWidth = GridSize * TileSize;
        const int hudHeight = HudHeight;

        using var bgBrush = new SolidBrush(Color.FromArgb(220, 25, 25, 30));
        g.FillRectangle(bgBrush, 0, hudTop, hudWidth, hudHeight);
        g.DrawLine(Pens.DimGray, 0, hudTop, hudWidth, hudTop);

        using var font = new Font(FontFamily.GenericSansSerif, 7.5f, FontStyle.Regular);
        using var boldFont = new Font(FontFamily.GenericSansSerif, 7.5f, FontStyle.Bold);

        string statusLine = $"Status: {connectionStatus} | HP: {localPlayer.Health:0}/{localPlayer.MaxHealth:0} | Shield: {localPlayer.Shield:0} | Foes: {enemyCount} | Coins: {localPlayer.Coins} | XP: {localPlayer.Experience}";
        g.DrawString(statusLine, boldFont, Brushes.Gold, 6, hudTop + 4);

        string controlsLine = "[WASD] Move  [SPACE] Dash  [Q] Potion  [Z] Recall  [F1] Dev Tools";
        g.DrawString(controlsLine, font, Brushes.LightGray, 6, hudTop + 22);

        DrawExperienceBar(g, localPlayer, hudTop + 39, font, boldFont);
        DrawProgressOverlay(g, localPlayer);
    }

    /// <summary>Level number, experience bar and XP counter on the third HUD line.</summary>
    private static void DrawExperienceBar(Graphics g, Player player, int top, Font font, Font boldFont)
    {
        const int barX = 62, barW = 130, barH = 9;

        g.DrawString($"Team Lv {player.Level}", boldFont, Brushes.LightGreen, 6, top);
        g.DrawRectangle(Pens.DimGray, barX, top + 3, barW, barH);

        if (player.NextLevelExperience > 0)
        {
            float fraction = Math.Clamp((float)player.Experience / player.NextLevelExperience, 0f, 1f);
            g.FillRectangle(Brushes.LimeGreen, barX + 1, top + 4, (int)((barW - 1) * fraction), barH - 1);
            g.DrawString($"{player.Experience}/{player.NextLevelExperience}", font, Brushes.LightGray, barX + barW + 6, top);
        }
        else
        {
            g.FillRectangle(Brushes.Gold, barX + 1, top + 4, barW - 1, barH - 1);
            g.DrawString("MAX", font, Brushes.Gold, barX + barW + 6, top);
        }
    }

    /// <summary>Banner over the map while the team's experience system is in the LevelUp or ChoosingUpgrade state.</summary>
    private static void DrawProgressOverlay(Graphics g, Player player)
    {
        string[] lines = player.ProgressState switch
        {
            "LevelUp" => new[] { $"TEAM LEVEL UP!  Level {player.Level}" },
            "ChoosingUpgrade" => player.UpgradePending
                ? new[] { "TEAM LEVEL UP!  Choose an upgrade:", "[1] Damage   [2] Speed   [3] Range" }
                : new[] { "Waiting for teammates to choose..." },
            _ => Array.Empty<string>()
        };

        if (lines.Length == 0)
            return;

        int width = GridSize * TileSize - 16;
        int height = lines.Length * 20 + 12;

        using var bg = new SolidBrush(Color.FromArgb(205, 20, 20, 30));
        g.FillRectangle(bg, 8, 8, width, height);
        g.DrawRectangle(Pens.Gold, 8, 8, width, height);

        using var font = new Font(FontFamily.GenericSansSerif, 9f, FontStyle.Bold);
        for (int i = 0; i < lines.Length; i++)
            g.DrawString(lines[i], font, Brushes.Gold, 14, 14 + i * 20);
    }
}