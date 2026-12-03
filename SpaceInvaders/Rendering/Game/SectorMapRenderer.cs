using System;
using System.Collections.Generic;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик полноэкранной прокручиваемой Галактической карты секторов (0 аллокаций в кадре)
    public sealed class SectorMapRenderer : IDisposable
    {
        private readonly SKPaint _fillPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _strokePaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        private readonly SKPaint _glowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4.5f)
        };
        private readonly SKPaint _textPaint = new SKPaint
        {
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            FakeBoldText = true
        };
        private readonly SKPath _iconPath = new SKPath();

        private readonly HashSet<int> _cachedReachableIds = new HashSet<int>();
        private ulong _cachedSeed;
        private int _cachedLoop = -1;
        private int _cachedCurrentNodeId = -1;
        private bool _disposed;

        private SKBitmap _shipBitmap;

        public SectorMapRenderer(string shipResourceName = "SpaceInvaders.Resources.Images.player_ship_2.png")
        {
            SetShipSprite(shipResourceName);
        }

        public void SetShipSprite(string shipResourceName)
        {
            _shipBitmap = SpriteCache.Shared.Get(shipResourceName);
        }

        public void Draw(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorExpeditionDirector expedition,
            SectorMapController controller,
            float animTime)
        {
            if (_disposed || canvas == null || expedition == null || !expedition.IsActive) return;
            var graph = expedition.Map;
            if (graph == null || controller == null) return;

            float reveal = Math.Max(0f, Math.Min(1f, controller.RevealProgress));
            if (reveal <= 0.01f) return;

            EnsureReachableCache(graph, expedition.CurrentNodeId);

            // Тонкое затемнение позади карты для читаемости трасс поверх живого космоса
            _fillPaint.Color = new SKColor(5, 8, 17, (byte)(118 * reveal));
            canvas.DrawRect(0f, 0f, vw, vh, _fillPaint);

            DrawZoneBandsAndLabels(canvas, vw, vh, graph, controller, reveal);
            DrawEdges(canvas, vw, vh, graph, expedition, controller, animTime, reveal);
            DrawNodes(canvas, vw, vh, graph, expedition, controller, animTime, reveal);
        }

        private void EnsureReachableCache(SectorMapGraph graph, int currentNodeId)
        {
            if (_cachedSeed == graph.MapSeed &&
                _cachedLoop == graph.LoopIndex &&
                _cachedCurrentNodeId == currentNodeId)
            {
                return;
            }

            _cachedSeed = graph.MapSeed;
            _cachedLoop = graph.LoopIndex;
            _cachedCurrentNodeId = currentNodeId;
            _cachedReachableIds.Clear();

            var reachable = graph.GetReachableFutureSet(currentNodeId);
            foreach (int id in reachable)
            {
                _cachedReachableIds.Add(id);
            }
        }

        private void DrawZoneBandsAndLabels(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorMapGraph graph,
            SectorMapController controller,
            float reveal)
        {
            for (int zoneIndex = 0; zoneIndex < 4; zoneIndex++)
            {
                int firstLayer = zoneIndex * 5 + 1;
                int lastLayer = firstLayer + 4;
                if (firstLayer > graph.LayersCount) break;

                float bottomWorldY = -(firstLayer - 1) * SectorMapController.LayerSpacing + SectorMapController.LayerSpacing * 0.45f;
                float topWorldY = -(lastLayer - 1) * SectorMapController.LayerSpacing - SectorMapController.LayerSpacing * 0.45f;
                float topScreenY = vh * SectorMapController.AnchorScreenRatioY + (topWorldY - controller.CameraY);
                float botScreenY = vh * SectorMapController.AnchorScreenRatioY + (bottomWorldY - controller.CameraY);

                if (botScreenY < -20f || topScreenY > vh + 20f) continue;

                SectorZoneTheme theme = (SectorZoneTheme)zoneIndex;
                SKColor bandColor = GetZoneTintColor(theme);
                _fillPaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(24 * reveal));
                canvas.DrawRect(0f, topScreenY, vw, Math.Max(1f, botScreenY - topScreenY), _fillPaint);

                if (zoneIndex > 0)
                {
                    _strokePaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(75 * reveal));
                    _strokePaint.StrokeWidth = 1f;
                    canvas.DrawLine(18f, botScreenY, vw - 18f, botScreenY, _strokePaint);
                }

                string zoneName = GetZoneTitle(theme);
                _textPaint.TextAlign = SKTextAlign.Left;
                _textPaint.TextSize = 9.2f;
                _textPaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(155 * reveal));
                canvas.DrawText(zoneName.ToUpperInvariant(), 14f, botScreenY - 8f, _textPaint);
            }

            _textPaint.TextAlign = SKTextAlign.Center;
        }

        private void DrawEdges(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorMapGraph graph,
            SectorExpeditionDirector expedition,
            SectorMapController controller,
            float animTime,
            float reveal)
        {
            var currentNode = expedition.CurrentNode;

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var from = graph.Nodes[i];
                float x1 = SectorMapController.GetNodeScreenX(from, vw);
                float y1 = controller.GetNodeScreenY(from, vh);

                for (int e = 0; e < from.OutgoingNodeIds.Count; e++)
                {
                    int toId = from.OutgoingNodeIds[e];
                    var to = graph.GetNode(toId);
                    if (to == null) continue;

                    float x2 = SectorMapController.GetNodeScreenX(to, vw);
                    float y2 = controller.GetNodeScreenY(to, vh);

                    if ((y1 < -60f && y2 < -60f) || (y1 > vh + 60f && y2 > vh + 60f))
                    {
                        continue;
                    }

                    bool isVisitedEdge = IsVisitedTransition(expedition.VisitedNodeIds, from.Id, to.Id);
                    bool isAvailableEdge = currentNode != null && from.Id == currentNode.Id;
                    bool isFutureReachableEdge = _cachedReachableIds.Contains(from.Id) && _cachedReachableIds.Contains(to.Id);

                    if (isVisitedEdge)
                    {
                        _glowPaint.Color = new SKColor(125, 211, 252, (byte)(95 * reveal));
                        canvas.DrawLine(x1, y1, x2, y2, _glowPaint);

                        _strokePaint.Color = new SKColor(125, 211, 252, (byte)(230 * reveal));
                        _strokePaint.StrokeWidth = 2.6f;
                        canvas.DrawLine(x1, y1, x2, y2, _strokePaint);
                    }
                    else if (isAvailableEdge)
                    {
                        _strokePaint.Color = new SKColor(186, 230, 253, (byte)(215 * reveal));
                        _strokePaint.StrokeWidth = 2.1f;
                        DrawAnimatedDashedLine(canvas, x1, y1, x2, y2, animTime);
                    }
                    else if (isFutureReachableEdge)
                    {
                        _strokePaint.Color = new SKColor(148, 163, 184, (byte)(110 * reveal));
                        _strokePaint.StrokeWidth = 1.4f;
                        canvas.DrawLine(x1, y1, x2, y2, _strokePaint);
                    }
                    else
                    {
                        _strokePaint.Color = new SKColor(100, 116, 139, (byte)(42 * reveal));
                        _strokePaint.StrokeWidth = 1.0f;
                        canvas.DrawLine(x1, y1, x2, y2, _strokePaint);
                    }
                }
            }

            if (controller.IsWarpPulsing)
            {
                var fromNode = graph.GetNode(controller.WarpFromNodeId);
                var toNode = graph.GetNode(controller.WarpToNodeId);
                if (fromNode != null && toNode != null)
                {
                    float x1 = SectorMapController.GetNodeScreenX(fromNode, vw);
                    float y1 = controller.GetNodeScreenY(fromNode, vh);
                    float x2 = SectorMapController.GetNodeScreenX(toNode, vw);
                    float y2 = controller.GetNodeScreenY(toNode, vh);
                    float t = Math.Max(0f, Math.Min(1f, controller.WarpPulseProgress));
                    float px = x1 + (x2 - x1) * t;
                    float py = y1 + (y2 - y1) * t;

                    _glowPaint.Color = new SKColor(125, 211, 252, 220);
                    canvas.DrawLine(x1, y1, px, py, _glowPaint);

                    _strokePaint.Color = new SKColor(240, 249, 255, 250);
                    _strokePaint.StrokeWidth = 3.6f;
                    canvas.DrawLine(x1, y1, px, py, _strokePaint);

                    _glowPaint.Color = new SKColor(186, 230, 253, 240);
                    canvas.DrawCircle(px, py, 9f, _glowPaint);
                    _fillPaint.Color = SKColors.White;
                    canvas.DrawCircle(px, py, 4.5f, _fillPaint);
                }
            }
        }

        private void DrawAnimatedDashedLine(SKCanvas canvas, float x1, float y1, float x2, float y2, float animTime)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return;

            float ux = dx / len;
            float uy = dy / len;
            const float dashLen = 7f;
            const float gapLen = 5f;
            float period = dashLen + gapLen;
            float shift = (animTime * 28f) % period;

            for (float pos = shift - period; pos < len; pos += period)
            {
                float s = Math.Max(0f, pos);
                float e = Math.Min(len, pos + dashLen);
                if (e <= s) continue;
                canvas.DrawLine(x1 + ux * s, y1 + uy * s, x1 + ux * e, y1 + uy * e, _strokePaint);
            }
        }

        private void DrawNodes(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorMapGraph graph,
            SectorExpeditionDirector expedition,
            SectorMapController controller,
            float animTime,
            float reveal)
        {
            int currentId = expedition.CurrentNodeId;
            var currentNode = expedition.CurrentNode;
            int? selectedId = controller.SelectedNodeId;

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                float nx = SectorMapController.GetNodeScreenX(node, vw);
                float ny = controller.GetNodeScreenY(node, vh);
                if (ny < -55f || ny > vh + 55f) continue;

                bool isCurrent = node.Id == currentId;
                bool isVisited = expedition.VisitedNodeIds.Contains(node.Id);
                bool isAvailable = currentNode != null && currentNode.OutgoingNodeIds.Contains(node.Id);
                bool isFutureReachable = _cachedReachableIds.Contains(node.Id);
                bool isSelected = selectedId.HasValue && selectedId.Value == node.Id;

                float alphaFactor = isCurrent || isAvailable
                    ? 1.0f
                    : (isVisited ? 0.62f : (isFutureReachable ? 0.86f : 0.25f));
                alphaFactor *= reveal;

                SKColor typeColor = GetSectorColor(node.Type);
                float radius = node.Type == SectorType.Boss ? 21f : (isAvailable ? 16f : 14f);

                if (isAvailable)
                {
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 4.2f + node.Column);
                    float ringR = radius + 4.5f + 3.0f * pulse;
                    _glowPaint.Color = new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)((120 + 90 * pulse) * reveal));
                    canvas.DrawCircle(nx, ny, radius + 3f, _glowPaint);

                    _strokePaint.Color = new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)((150 + 95 * pulse) * reveal));
                    _strokePaint.StrokeWidth = 1.6f;
                    canvas.DrawCircle(nx, ny, ringR, _strokePaint);
                }

                if (isSelected)
                {
                    _strokePaint.Color = new SKColor(240, 249, 255, (byte)(245 * reveal));
                    _strokePaint.StrokeWidth = 2.4f;
                    canvas.DrawCircle(nx, ny, radius + 6f, _strokePaint);
                }

                // Подложка узла
                _fillPaint.Color = new SKColor(12, 18, 30, (byte)(228 * alphaFactor));
                canvas.DrawCircle(nx, ny, radius, _fillPaint);

                // Лёгкая цветная тонировка
                _fillPaint.Color = new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)((isCurrent || isAvailable ? 58 : 34) * alphaFactor));
                canvas.DrawCircle(nx, ny, radius - 1f, _fillPaint);

                _strokePaint.Color = isCurrent
                    ? new SKColor(186, 230, 253, (byte)(250 * reveal))
                    : new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)(220 * alphaFactor));
                _strokePaint.StrokeWidth = isCurrent ? 2.4f : 1.6f;
                canvas.DrawCircle(nx, ny, radius, _strokePaint);

                DrawSectorIcon(canvas, nx, ny, radius * 0.56f, node.Type, new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)(240 * alphaFactor)));

                if (node.Modifier != SectorEnvironmentModifier.None)
                {
                    DrawModifierBadge(canvas, nx + radius * 0.78f, ny - radius * 0.78f, node.Modifier, alphaFactor);
                }

                if (isVisited && !isCurrent)
                {
                    DrawVisitedCheck(canvas, nx + radius * 0.72f, ny + radius * 0.68f, reveal);
                }

                if (isCurrent)
                {
                    DrawMiniShip(canvas, nx, ny - 1f, animTime, reveal);
                }
            }
        }

        private void DrawSectorIcon(SKCanvas canvas, float cx, float cy, float r, SectorType type, SKColor color)
        {
            _iconPath.Reset();
            switch (type)
            {
                case SectorType.Patrol:
                    _iconPath.MoveTo(cx, cy - r);
                    _iconPath.LineTo(cx + r * 0.88f, cy + r * 0.65f);
                    _iconPath.LineTo(cx, cy + r * 0.2f);
                    _iconPath.LineTo(cx - r * 0.88f, cy + r * 0.65f);
                    _iconPath.Close();
                    _fillPaint.Color = color;
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;

                case SectorType.AsteroidBelt:
                    _iconPath.MoveTo(cx - r * 0.25f, cy - r * 0.95f);
                    _iconPath.LineTo(cx + r * 0.8f, cy - r * 0.35f);
                    _iconPath.LineTo(cx + r * 0.65f, cy + r * 0.75f);
                    _iconPath.LineTo(cx - r * 0.35f, cy + r * 0.9f);
                    _iconPath.LineTo(cx - r * 0.95f, cy + r * 0.1f);
                    _iconPath.Close();
                    _fillPaint.Color = color;
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;

                case SectorType.Elite:
                    _iconPath.MoveTo(cx, cy - r);
                    _iconPath.LineTo(cx + r * 0.85f, cy);
                    _iconPath.LineTo(cx, cy + r);
                    _iconPath.LineTo(cx - r * 0.85f, cy);
                    _iconPath.Close();
                    _fillPaint.Color = color;
                    canvas.DrawPath(_iconPath, _fillPaint);
                    _fillPaint.Color = new SKColor(15, 18, 28, color.Alpha);
                    canvas.DrawCircle(cx, cy, r * 0.26f, _fillPaint);
                    break;

                case SectorType.Respite:
                    for (int k = 0; k < 6; k++)
                    {
                        double a = Math.PI / 6.0 + k * Math.PI / 3.0;
                        float px = cx + (float)Math.Cos(a) * r;
                        float py = cy + (float)Math.Sin(a) * r;
                        if (k == 0) _iconPath.MoveTo(px, py);
                        else _iconPath.LineTo(px, py);
                    }
                    _iconPath.Close();
                    _strokePaint.Color = color;
                    _strokePaint.StrokeWidth = 1.6f;
                    canvas.DrawPath(_iconPath, _strokePaint);
                    _fillPaint.Color = color;
                    canvas.DrawRect(cx - r * 0.48f, cy - 1.3f, r * 0.96f, 2.6f, _fillPaint);
                    canvas.DrawRect(cx - 1.3f, cy - r * 0.48f, 2.6f, r * 0.96f, _fillPaint);
                    break;

                case SectorType.Boss:
                    _iconPath.MoveTo(cx - r * 0.85f, cy + r * 0.55f);
                    _iconPath.LineTo(cx - r * 0.95f, cy - r * 0.5f);
                    _iconPath.LineTo(cx - r * 0.38f, cy - r * 0.05f);
                    _iconPath.LineTo(cx, cy - r * 0.85f);
                    _iconPath.LineTo(cx + r * 0.38f, cy - r * 0.05f);
                    _iconPath.LineTo(cx + r * 0.95f, cy - r * 0.5f);
                    _iconPath.LineTo(cx + r * 0.85f, cy + r * 0.55f);
                    _iconPath.Close();
                    _fillPaint.Color = color;
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;
            }
        }

        private void DrawModifierBadge(SKCanvas canvas, float bx, float by, SectorEnvironmentModifier mod, float alphaFactor)
        {
            SKColor c;
            switch (mod)
            {
                case SectorEnvironmentModifier.DriftingDebris: c = new SKColor(245, 158, 11); break;
                case SectorEnvironmentModifier.IonHaze: c = new SKColor(192, 132, 252); break;
                case SectorEnvironmentModifier.SolarStorm: c = new SKColor(251, 146, 60); break;
                default: return;
            }

            _fillPaint.Color = new SKColor(10, 14, 24, (byte)(240 * alphaFactor));
            canvas.DrawCircle(bx, by, 5.2f, _fillPaint);
            _fillPaint.Color = new SKColor(c.Red, c.Green, c.Blue, (byte)(245 * alphaFactor));
            canvas.DrawCircle(bx, by, 3.4f, _fillPaint);
        }

        private void DrawVisitedCheck(SKCanvas canvas, float cx, float cy, float reveal)
        {
            _fillPaint.Color = new SKColor(14, 24, 38, (byte)(230 * reveal));
            canvas.DrawCircle(cx, cy, 5.5f, _fillPaint);
            _strokePaint.Color = new SKColor(63, 185, 80, (byte)(240 * reveal));
            _strokePaint.StrokeWidth = 1.6f;
            canvas.DrawLine(cx - 2.6f, cy, cx - 0.6f, cy + 2.2f, _strokePaint);
            canvas.DrawLine(cx - 0.6f, cy + 2.2f, cx + 3.0f, cy - 2.2f, _strokePaint);
        }

        private void DrawMiniShip(SKCanvas canvas, float cx, float cy, float animTime, float reveal)
        {
            float bob = (float)Math.Sin(animTime * 3.8f) * 2.0f;
            float shipY = cy + bob;

            _glowPaint.Color = new SKColor(56, 189, 248, (byte)(155 * reveal));
            canvas.DrawCircle(cx, shipY, 15f, _glowPaint);

            if (_shipBitmap != null)
            {
                float w = 26f;
                float h = 20f;
                var dst = new SKRect(cx - w * 0.5f, shipY - h * 0.5f, cx + w * 0.5f, shipY + h * 0.5f);
                _fillPaint.Color = new SKColor(255, 255, 255, (byte)(250 * reveal));
                canvas.DrawBitmap(_shipBitmap, dst, _fillPaint);
                return;
            }

            _iconPath.Reset();
            _iconPath.MoveTo(cx, shipY - 10f);
            _iconPath.LineTo(cx + 8f, shipY + 7f);
            _iconPath.LineTo(cx, shipY + 3f);
            _iconPath.LineTo(cx - 8f, shipY + 7f);
            _iconPath.Close();
            _fillPaint.Color = new SKColor(240, 249, 255, (byte)(245 * reveal));
            canvas.DrawPath(_iconPath, _fillPaint);
        }

        private static bool IsVisitedTransition(List<int> visited, int fromId, int toId)
        {
            if (visited == null || visited.Count < 2) return false;
            for (int i = 0; i < visited.Count - 1; i++)
            {
                if (visited[i] == fromId && visited[i + 1] == toId)
                {
                    return true;
                }
            }
            return false;
        }

        public static SKColor GetSectorColor(SectorType type)
        {
            switch (type)
            {
                case SectorType.AsteroidBelt: return new SKColor(245, 158, 11);
                case SectorType.Elite: return new SKColor(248, 81, 73);
                case SectorType.Respite: return new SKColor(63, 185, 80);
                case SectorType.Boss: return new SKColor(245, 183, 0);
                default: return new SKColor(56, 189, 248);
            }
        }

        private static SKColor GetZoneTintColor(SectorZoneTheme theme)
        {
            switch (theme)
            {
                case SectorZoneTheme.DebrisBelt: return new SKColor(245, 158, 11);
                case SectorZoneTheme.IonStorm: return new SKColor(168, 85, 247);
                case SectorZoneTheme.SwarmCitadel: return new SKColor(248, 81, 73);
                default: return new SKColor(56, 189, 248);
            }
        }

        private static string GetZoneTitle(SectorZoneTheme theme)
        {
            var loc = LocalizationResourceManager.Instance;
            switch (theme)
            {
                case SectorZoneTheme.DebrisBelt: return GetLoc(loc, "Sector_Zone_DebrisBelt", "Пояс обломков");
                case SectorZoneTheme.IonStorm: return GetLoc(loc, "Sector_Zone_IonStorm", "Штормовая туманность");
                case SectorZoneTheme.SwarmCitadel: return GetLoc(loc, "Sector_Zone_SwarmCitadel", "Цитадель Роя");
                default: return GetLoc(loc, "Sector_Zone_Frontier", "Окраинный рубеж");
            }
        }

        private static string GetLoc(LocalizationResourceManager loc, string key, string fallback)
        {
            string val = loc[key];
            return string.IsNullOrEmpty(val) || val == key ? fallback : val;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _fillPaint.Dispose();
            _strokePaint.Dispose();
            _glowPaint.Dispose();
            _textPaint.Dispose();
            _iconPath.Dispose();
        }
    }
}
