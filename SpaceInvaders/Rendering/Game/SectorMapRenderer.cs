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
        private readonly SKPaint _vignettePaint = new SKPaint { IsAntialias = false };
        private readonly SKPath _iconPath = new SKPath();
        private readonly SKPath _edgePath = new SKPath();

        private readonly HashSet<int> _cachedReachableIds = new HashSet<int>();
        private readonly HashSet<int> _cachedSelectedFutureIds = new HashSet<int>();
        private ulong _cachedSeed;
        private int _cachedLoop = -1;
        private int _cachedCurrentNodeId = -1;
        private int? _cachedSelectedNodeId;
        private float _cachedVignetteWidth = -1f;
        private SKShader _vignetteShader;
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

            EnsureCaches(graph, expedition.CurrentNodeId, controller.SelectedNodeId);

            // Тонкое базовое затемнение поверх живого космоса для контраста трасс и узлов
            _fillPaint.Color = new SKColor(5, 8, 17, (byte)(108 * reveal));
            canvas.DrawRect(0f, 0f, vw, vh, _fillPaint);

            DrawZoneBandsAndLabels(canvas, vw, vh, graph, controller, reveal);
            DrawFogOfWarVeil(canvas, vw, vh, graph, expedition, controller, reveal);
            DrawEdges(canvas, vw, vh, graph, expedition, controller, animTime, reveal);
            DrawNodes(canvas, vw, vh, graph, expedition, controller, animTime, reveal);
        }

        private void EnsureCaches(SectorMapGraph graph, int currentNodeId, int? selectedNodeId)
        {
            if (_cachedSeed != graph.MapSeed ||
                _cachedLoop != graph.LoopIndex ||
                _cachedCurrentNodeId != currentNodeId)
            {
                _cachedSeed = graph.MapSeed;
                _cachedLoop = graph.LoopIndex;
                _cachedCurrentNodeId = currentNodeId;
                _cachedReachableIds.Clear();

                var reachable = graph.GetReachableFutureSet(currentNodeId);
                foreach (int id in reachable)
                {
                    _cachedReachableIds.Add(id);
                }
                _cachedSelectedNodeId = null;
            }

            if (_cachedSelectedNodeId != selectedNodeId)
            {
                _cachedSelectedNodeId = selectedNodeId;
                _cachedSelectedFutureIds.Clear();

                if (selectedNodeId.HasValue)
                {
                    var selectedNode = graph.GetNode(selectedNodeId.Value);
                    if (selectedNode != null)
                    {
                        _cachedSelectedFutureIds.Add(selectedNode.Id);
                        var future = graph.GetReachableFutureSet(selectedNode.Id);
                        foreach (int id in future)
                        {
                            _cachedSelectedFutureIds.Add(id);
                        }
                    }
                }
            }
        }

        private void EnsureVignetteShader(float vw)
        {
            if (Math.Abs(_cachedVignetteWidth - vw) < 0.5f && _vignetteShader != null)
            {
                return;
            }

            _vignetteShader?.Dispose();
            _cachedVignetteWidth = vw;
            _vignetteShader = SKShader.CreateLinearGradient(
                new SKPoint(0f, 0f),
                new SKPoint(vw, 0f),
                new[]
                {
                    new SKColor(3, 5, 13, 130),
                    new SKColor(3, 5, 13, 0),
                    new SKColor(3, 5, 13, 0),
                    new SKColor(3, 5, 13, 130)
                },
                new[] { 0f, 0.16f, 0.84f, 1f },
                SKShaderTileMode.Clamp);
            _vignettePaint.Shader = _vignetteShader;
        }

        private void DrawZoneBandsAndLabels(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorMapGraph graph,
            SectorMapController controller,
            float reveal)
        {
            const float transitionHalfPx = 34f;
            const int blendSteps = 16;

            float anchorOffset = vh * SectorMapController.AnchorScreenRatioY - controller.CameraY;

            // Границы 4 зон: стыки строго посередине между 6/7, 12/13 и 18/19 слоями,
            // нижняя граница 1-й зоны уходит ниже экрана, верхняя 4-й — выше экрана (без единого пробела)
            int layersPerZone = SectorMapGraph.LayersPerZone;
            for (int zoneIndex = 0; zoneIndex < SectorMapGraph.ZonesCount; zoneIndex++)
            {
                int firstLayer = zoneIndex * layersPerZone + 1;
                if (firstLayer > graph.LayersCount) break;

                float botScreenY = zoneIndex == 0
                    ? vh + 120f
                    : anchorOffset - ((firstLayer - 1) - 0.5f) * SectorMapController.LayerSpacing;

                float topScreenY = zoneIndex == SectorMapGraph.ZonesCount - 1
                    ? -120f
                    : anchorOffset - ((zoneIndex * layersPerZone + layersPerZone - 1) + 0.5f) * SectorMapController.LayerSpacing;

                float drawTop = Math.Max(-120f, topScreenY);
                float drawBot = Math.Min(vh + 120f, botScreenY);
                if (drawBot > drawTop)
                {
                    SKColor bandColor = GetZoneTintColor((SectorZoneTheme)zoneIndex);
                    float solidTop = zoneIndex < SectorMapGraph.ZonesCount - 1 ? Math.Max(drawTop, topScreenY + transitionHalfPx) : drawTop;
                    float solidBot = zoneIndex > 0 ? Math.Min(drawBot, botScreenY - transitionHalfPx) : drawBot;
                    if (solidBot > solidTop)
                    {
                        _fillPaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(28 * reveal));
                        canvas.DrawRect(0f, solidTop, vw, solidBot - solidTop, _fillPaint);
                    }
                }
            }

            // Плавный градиентный перелив на 3 стыках между зонами + тонкий светящийся рубеж и подписи
            for (int zoneIndex = 0; zoneIndex < SectorMapGraph.ZonesCount; zoneIndex++)
            {
                int firstLayer = zoneIndex * layersPerZone + 1;
                if (firstLayer > graph.LayersCount) break;

                SectorZoneTheme theme = (SectorZoneTheme)zoneIndex;
                SKColor bandColor = GetZoneTintColor(theme);

                if (zoneIndex > 0)
                {
                    float boundaryY = anchorOffset - ((firstLayer - 1) - 0.5f) * SectorMapController.LayerSpacing;
                    if (boundaryY > -transitionHalfPx - 20f && boundaryY < vh + transitionHalfPx + 20f)
                    {
                        SKColor prevColor = GetZoneTintColor((SectorZoneTheme)(zoneIndex - 1));
                        float startY = boundaryY - transitionHalfPx;
                        float stepH = (transitionHalfPx * 2f) / blendSteps;

                        for (int s = 0; s < blendSteps; s++)
                        {
                            float t = (s + 0.5f) / blendSteps;
                            byte r = (byte)(bandColor.Red + (prevColor.Red - bandColor.Red) * t);
                            byte g = (byte)(bandColor.Green + (prevColor.Green - bandColor.Green) * t);
                            byte b = (byte)(bandColor.Blue + (prevColor.Blue - bandColor.Blue) * t);
                            _fillPaint.Color = new SKColor(r, g, b, (byte)(28 * reveal));
                            canvas.DrawRect(0f, startY + s * stepH, vw, stepH + 0.6f, _fillPaint);
                        }

                        _strokePaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(75 * reveal));
                        _strokePaint.StrokeWidth = 1.1f;
                        canvas.DrawLine(16f, boundaryY, vw - 16f, boundaryY, _strokePaint);

                        DrawZoneLabel(canvas, GetZoneTitle(theme), bandColor, boundaryY - 9f, reveal);
                    }
                }
                else
                {
                    float labelY = anchorOffset + SectorMapController.LayerSpacing * 0.48f;
                    if (labelY > 24f && labelY < vh + 24f)
                    {
                        DrawZoneLabel(canvas, GetZoneTitle(theme), bandColor, labelY, reveal);
                    }
                }
            }

            // Лёгкое затемнение по бокам экрана для глубины радара
            EnsureVignetteShader(vw);
            _vignettePaint.Color = new SKColor(255, 255, 255, (byte)(255 * reveal));
            canvas.DrawRect(0f, 0f, vw, vh, _vignettePaint);
        }

        private void DrawZoneLabel(SKCanvas canvas, string zoneName, SKColor bandColor, float baselineY, float reveal)
        {
            _textPaint.TextAlign = SKTextAlign.Left;
            _textPaint.TextSize = 9.4f;
            _textPaint.Color = new SKColor(bandColor.Red, bandColor.Green, bandColor.Blue, (byte)(172 * reveal));
            canvas.DrawText(zoneName.ToUpperInvariant(), 14f, baselineY, _textPaint);
            _textPaint.TextAlign = SKTextAlign.Center;
        }

        private void DrawFogOfWarVeil(
            SKCanvas canvas,
            float vw,
            float vh,
            SectorMapGraph graph,
            SectorExpeditionDirector expedition,
            SectorMapController controller,
            float reveal)
        {
            if (controller.RevealAllForDebug) return;

            int maxRevealedLayer = SectorMapController.GetMaxRevealedLayer(expedition.CurrentLayer);
            if (maxRevealedLayer >= graph.LayersCount) return;

            float anchorOffset = vh * SectorMapController.AnchorScreenRatioY - controller.CameraY;
            float horizonY = anchorOffset - ((maxRevealedLayer - 1) + 0.52f) * SectorMapController.LayerSpacing;
            if (horizonY <= -20f) return;

            const float featherH = 44f;
            float solidBot = Math.Min(vh + 40f, horizonY - featherH * 0.5f);
            if (solidBot > -40f)
            {
                _fillPaint.Color = new SKColor(4, 7, 16, (byte)(138 * reveal));
                canvas.DrawRect(0f, -40f, vw, solidBot + 40f, _fillPaint);
            }

            const int featherSteps = 11;
            float stepH = featherH / featherSteps;
            float featherTop = horizonY - featherH * 0.5f;
            for (int s = 0; s < featherSteps; s++)
            {
                float alphaFrac = 1f - (s + 0.5f) / featherSteps;
                byte a = (byte)(138 * alphaFrac * reveal);
                if (a == 0) continue;
                float sy = featherTop + s * stepH;
                if (sy > vh + 20f || sy + stepH < -20f) continue;
                _fillPaint.Color = new SKColor(4, 7, 16, a);
                canvas.DrawRect(0f, sy, vw, stepH + 0.6f, _fillPaint);
            }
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
            int? selectedId = controller.SelectedNodeId;
            bool selectedRevealed = selectedId.HasValue && controller.IsNodeRevealed(expedition, graph.GetNode(selectedId.Value));

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var from = graph.Nodes[i];
                float x1 = SectorMapController.GetNodeScreenX(from, vw);
                float y1 = controller.GetNodeScreenY(from, vh);
                bool fromRevealed = controller.IsNodeRevealed(expedition, from);

                for (int e = 0; e < from.OutgoingNodeIds.Count; e++)
                {
                    int toId = from.OutgoingNodeIds[e];
                    var to = graph.GetNode(toId);
                    if (to == null) continue;

                    float x2 = SectorMapController.GetNodeScreenX(to, vw);
                    float y2 = controller.GetNodeScreenY(to, vh);

                    if ((y1 < -65f && y2 < -65f) || (y1 > vh + 65f && y2 > vh + 65f))
                    {
                        continue;
                    }

                    bool toRevealed = controller.IsNodeRevealed(expedition, to);
                    bool isVisitedEdge = IsVisitedTransition(expedition.VisitedNodeIds, from.Id, to.Id);
                    bool isAvailableEdge = currentNode != null && from.Id == currentNode.Id;
                    bool isFutureReachableEdge = _cachedReachableIds.Contains(from.Id) && _cachedReachableIds.Contains(to.Id);
                    bool isSelectedRouteEdge = selectedRevealed && fromRevealed && toRevealed &&
                        ((_cachedSelectedFutureIds.Contains(from.Id) && _cachedSelectedFutureIds.Contains(to.Id)) ||
                         (currentNode != null && from.Id == currentNode.Id && to.Id == selectedId.Value));

                    float midY = (y1 + y2) * 0.5f;

                    if (isVisitedEdge)
                    {
                        _edgePath.Reset();
                        _edgePath.MoveTo(x1, y1);
                        _edgePath.CubicTo(x1, midY, x2, midY, x2, y2);

                        _glowPaint.Color = new SKColor(125, 211, 252, (byte)(95 * reveal));
                        canvas.DrawPath(_edgePath, _glowPaint);

                        _strokePaint.Color = new SKColor(125, 211, 252, (byte)(232 * reveal));
                        _strokePaint.StrokeWidth = 2.6f;
                        canvas.DrawPath(_edgePath, _strokePaint);
                    }
                    else if (isAvailableEdge)
                    {
                        if (isSelectedRouteEdge)
                        {
                            _edgePath.Reset();
                            _edgePath.MoveTo(x1, y1);
                            _edgePath.CubicTo(x1, midY, x2, midY, x2, y2);
                            _glowPaint.Color = new SKColor(125, 211, 252, (byte)(120 * reveal));
                            canvas.DrawPath(_edgePath, _glowPaint);
                        }

                        _strokePaint.Color = isSelectedRouteEdge
                            ? new SKColor(240, 249, 255, (byte)(240 * reveal))
                            : new SKColor(186, 230, 253, (byte)(215 * reveal));
                        _strokePaint.StrokeWidth = isSelectedRouteEdge ? 2.5f : 2.1f;
                        DrawAnimatedDashedBezier(canvas, x1, y1, x2, y2, midY, animTime);
                    }
                    else if (isSelectedRouteEdge)
                    {
                        _edgePath.Reset();
                        _edgePath.MoveTo(x1, y1);
                        _edgePath.CubicTo(x1, midY, x2, midY, x2, y2);

                        _glowPaint.Color = new SKColor(56, 189, 248, (byte)(90 * reveal));
                        canvas.DrawPath(_edgePath, _glowPaint);

                        _strokePaint.Color = new SKColor(125, 211, 252, (byte)(210 * reveal));
                        _strokePaint.StrokeWidth = 2.1f;
                        canvas.DrawPath(_edgePath, _strokePaint);
                    }
                    else if (isFutureReachableEdge && fromRevealed && toRevealed)
                    {
                        _edgePath.Reset();
                        _edgePath.MoveTo(x1, y1);
                        _edgePath.CubicTo(x1, midY, x2, midY, x2, y2);

                        _strokePaint.Color = new SKColor(148, 163, 184, (byte)(118 * reveal));
                        _strokePaint.StrokeWidth = 1.4f;
                        canvas.DrawPath(_edgePath, _strokePaint);
                    }
                    else
                    {
                        _edgePath.Reset();
                        _edgePath.MoveTo(x1, y1);
                        _edgePath.CubicTo(x1, midY, x2, midY, x2, y2);

                        byte alpha = (!fromRevealed || !toRevealed) ? (byte)(52 * reveal) : (byte)(40 * reveal);
                        _strokePaint.Color = new SKColor(100, 116, 139, alpha);
                        _strokePaint.StrokeWidth = 1.0f;
                        canvas.DrawPath(_edgePath, _strokePaint);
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
                    float midY = (y1 + y2) * 0.5f;
                    float tMax = Math.Max(0f, Math.Min(1f, controller.WarpPulseProgress));

                    _edgePath.Reset();
                    _edgePath.MoveTo(x1, y1);
                    const int pulseSamples = 14;
                    float px = x1;
                    float py = y1;
                    for (int s = 1; s <= pulseSamples; s++)
                    {
                        float t = tMax * s / pulseSamples;
                        EvalCubicBezier(x1, y1, x1, midY, x2, midY, x2, y2, t, out px, out py);
                        _edgePath.LineTo(px, py);
                    }

                    _glowPaint.Color = new SKColor(125, 211, 252, 220);
                    canvas.DrawPath(_edgePath, _glowPaint);

                    _strokePaint.Color = new SKColor(240, 249, 255, 250);
                    _strokePaint.StrokeWidth = 3.5f;
                    canvas.DrawPath(_edgePath, _strokePaint);

                    _glowPaint.Color = new SKColor(186, 230, 253, 240);
                    canvas.DrawCircle(px, py, 9f, _glowPaint);
                    _fillPaint.Color = SKColors.White;
                    canvas.DrawCircle(px, py, 4.5f, _fillPaint);
                }
            }
        }

        private void DrawAnimatedDashedBezier(
            SKCanvas canvas,
            float x1,
            float y1,
            float x2,
            float y2,
            float midY,
            float animTime)
        {
            const int segments = 18;
            float phase = (animTime * 2.2f) % 1f;
            float prevX = x1;
            float prevY = y1;

            for (int s = 1; s <= segments; s++)
            {
                float t = (float)s / segments;
                EvalCubicBezier(x1, y1, x1, midY, x2, midY, x2, y2, t, out float nx, out float ny);
                float midT = (s - 0.5f) / segments;
                float cycle = (midT * 4.5f - phase) % 1f;
                if (cycle < 0f) cycle += 1f;
                if (cycle < 0.58f)
                {
                    canvas.DrawLine(prevX, prevY, nx, ny, _strokePaint);
                }
                prevX = nx;
                prevY = ny;
            }
        }

        private static void EvalCubicBezier(
            float x0, float y0,
            float x1, float y1,
            float x2, float y2,
            float x3, float y3,
            float t,
            out float rx,
            out float ry)
        {
            float u = 1f - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            rx = uuu * x0 + 3f * uu * t * x1 + 3f * u * tt * x2 + ttt * x3;
            ry = uuu * y0 + 3f * uu * t * y1 + 3f * u * tt * y2 + ttt * y3;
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
            bool selectedRevealed = selectedId.HasValue && controller.IsNodeRevealed(expedition, graph.GetNode(selectedId.Value));

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                float nx = SectorMapController.GetNodeScreenX(node, vw);
                float ny = controller.GetNodeScreenY(node, vh);
                if (ny < -55f || ny > vh + 55f) continue;

                bool isRevealed = controller.IsNodeRevealed(expedition, node);
                bool isCurrent = node.Id == currentId;
                bool isVisited = expedition.VisitedNodeIds.Contains(node.Id);
                bool isAvailable = currentNode != null && currentNode.OutgoingNodeIds.Contains(node.Id);
                bool isFutureReachable = _cachedReachableIds.Contains(node.Id);
                bool isSelected = selectedId.HasValue && selectedId.Value == node.Id;
                bool isOnSelectedFuturePath = selectedRevealed && isRevealed &&
                    !isSelected && _cachedSelectedFutureIds.Contains(node.Id);

                if (!isRevealed)
                {
                    DrawFoggedNode(canvas, nx, ny, isSelected, animTime, reveal);
                    continue;
                }

                float alphaFactor = isCurrent || isAvailable || isOnSelectedFuturePath
                    ? 1.0f
                    : (isVisited ? 0.62f : (isFutureReachable ? 0.88f : 0.27f));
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
                else if (isOnSelectedFuturePath)
                {
                    _strokePaint.Color = new SKColor(125, 211, 252, (byte)(185 * reveal));
                    _strokePaint.StrokeWidth = 1.5f;
                    canvas.DrawCircle(nx, ny, radius + 4.2f, _strokePaint);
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

                DrawSectorIcon(canvas, _iconPath, _fillPaint, _strokePaint, nx, ny, radius * 0.58f, node.Type, new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, (byte)(242 * alphaFactor)));

                if (node.Modifier != SectorEnvironmentModifier.None)
                {
                    DrawModifierBadge(canvas, nx + radius * 0.78f, ny - radius * 0.78f, node.Modifier, alphaFactor);
                }

                if (isVisited && !isCurrent)
                {
                    DrawVisitedCheck(canvas, nx + radius * 0.72f, ny + radius * 0.68f, reveal);
                }

                if (node.Type == SectorType.Boss)
                {
                    DrawBossMapTag(canvas, nx, ny - radius - 8f, node.Layer, reveal, alphaFactor);
                }

                if (isCurrent)
                {
                    DrawMiniShip(canvas, nx, ny - 1f, animTime, reveal);
                }
            }
        }

        private void DrawFoggedNode(SKCanvas canvas, float nx, float ny, bool isSelected, float animTime, float reveal)
        {
            const float radius = 12.5f;
            float flicker = 0.85f + 0.15f * (float)Math.Sin(animTime * 2.5f + nx * 0.05f);

            if (isSelected)
            {
                _strokePaint.Color = new SKColor(226, 232, 240, (byte)(215 * reveal));
                _strokePaint.StrokeWidth = 2.0f;
                canvas.DrawCircle(nx, ny, radius + 5f, _strokePaint);
            }

            _fillPaint.Color = new SKColor(10, 14, 24, (byte)(210 * reveal));
            canvas.DrawCircle(nx, ny, radius, _fillPaint);

            _strokePaint.Color = new SKColor(100, 116, 139, (byte)(105 * flicker * reveal));
            _strokePaint.StrokeWidth = 1.3f;
            canvas.DrawCircle(nx, ny, radius, _strokePaint);

            _textPaint.TextAlign = SKTextAlign.Center;
            _textPaint.TextSize = 11.5f;
            _textPaint.Color = new SKColor(148, 163, 184, (byte)(145 * flicker * reveal));
            canvas.DrawText("?", nx, ny + 4.0f, _textPaint);
        }

        private void DrawBossMapTag(SKCanvas canvas, float cx, float tagBottomY, int layer, float reveal, float alphaFactor)
        {
            var loc = LocalizationResourceManager.Instance;
            string bossName = GetBossShortName(loc, layer);
            _textPaint.TextAlign = SKTextAlign.Center;
            _textPaint.TextSize = 8.8f;
            float textW = Math.Max(54f, bossName.Length * 5.3f + 14f);
            var rect = new SKRect(cx - textW * 0.5f, tagBottomY - 14f, cx + textW * 0.5f, tagBottomY);

            byte bgA = (byte)(205 * reveal * Math.Max(0.55f, alphaFactor));
            _fillPaint.Color = new SKColor(24, 18, 8, bgA);
            canvas.DrawRoundRect(rect, 6f, 6f, _fillPaint);

            _strokePaint.Color = new SKColor(245, 183, 0, (byte)(165 * reveal * Math.Max(0.55f, alphaFactor)));
            _strokePaint.StrokeWidth = 1.0f;
            canvas.DrawRoundRect(rect, 6f, 6f, _strokePaint);

            _textPaint.Color = new SKColor(253, 230, 138, (byte)(240 * reveal * Math.Max(0.6f, alphaFactor)));
            canvas.DrawText(bossName, cx, tagBottomY - 4f, _textPaint);
        }

        public static void DrawSectorIcon(
            SKCanvas canvas,
            SKPath path,
            SKPaint fillPaint,
            SKPaint strokePaint,
            float cx,
            float cy,
            float r,
            SectorType type,
            SKColor color)
        {
            path.Reset();
            switch (type)
            {
                case SectorType.Patrol:
                    path.MoveTo(cx, cy - r * 1.05f);
                    path.LineTo(cx + r * 0.30f, cy - r * 0.25f);
                    path.LineTo(cx + r * 0.96f, cy + r * 0.55f);
                    path.LineTo(cx + r * 0.28f, cy + r * 0.28f);
                    path.LineTo(cx + r * 0.18f, cy + r * 0.72f);
                    path.LineTo(cx, cy + r * 0.42f);
                    path.LineTo(cx - r * 0.18f, cy + r * 0.72f);
                    path.LineTo(cx - r * 0.28f, cy + r * 0.28f);
                    path.LineTo(cx - r * 0.96f, cy + r * 0.55f);
                    path.LineTo(cx - r * 0.30f, cy - r * 0.25f);
                    path.Close();
                    fillPaint.Color = color;
                    canvas.DrawPath(path, fillPaint);
                    break;

                case SectorType.AsteroidBelt:
                    path.MoveTo(cx - r * 0.35f, cy - r * 0.90f);
                    path.LineTo(cx + r * 0.55f, cy - r * 0.48f);
                    path.LineTo(cx + r * 0.48f, cy + r * 0.52f);
                    path.LineTo(cx - r * 0.38f, cy + r * 0.72f);
                    path.LineTo(cx - r * 0.92f, cy + r * 0.05f);
                    path.Close();
                    fillPaint.Color = color;
                    canvas.DrawPath(path, fillPaint);
                    canvas.DrawCircle(cx + r * 0.78f, cy - r * 0.58f, r * 0.22f, fillPaint);
                    canvas.DrawCircle(cx + r * 0.72f, cy + r * 0.62f, r * 0.17f, fillPaint);
                    break;

                case SectorType.Elite:
                    path.MoveTo(cx, cy - r * 1.05f);
                    path.LineTo(cx + r * 0.92f, cy);
                    path.LineTo(cx, cy + r * 1.05f);
                    path.LineTo(cx - r * 0.92f, cy);
                    path.Close();
                    fillPaint.Color = color;
                    canvas.DrawPath(path, fillPaint);
                    fillPaint.Color = new SKColor(15, 18, 28, color.Alpha);
                    canvas.DrawCircle(cx, cy, r * 0.36f, fillPaint);
                    fillPaint.Color = color;
                    canvas.DrawCircle(cx, cy, r * 0.16f, fillPaint);
                    break;

                case SectorType.Shop:
                    for (int k = 0; k < 6; k++)
                    {
                        double a = Math.PI / 6.0 + k * Math.PI / 3.0;
                        float px = cx + (float)Math.Cos(a) * r;
                        float py = cy + (float)Math.Sin(a) * r;
                        if (k == 0) path.MoveTo(px, py);
                        else path.LineTo(px, py);
                    }
                    path.Close();
                    strokePaint.Color = color;
                    strokePaint.StrokeWidth = 1.6f;
                    canvas.DrawPath(path, strokePaint);

                    path.Reset();
                    path.MoveTo(cx, cy - r * 0.52f);
                    path.LineTo(cx + r * 0.44f, cy);
                    path.LineTo(cx, cy + r * 0.52f);
                    path.LineTo(cx - r * 0.44f, cy);
                    path.Close();
                    fillPaint.Color = color;
                    canvas.DrawPath(path, fillPaint);
                    break;

                case SectorType.Convoy:
                    fillPaint.Color = color;
                    canvas.DrawRoundRect(cx - r * 0.72f, cy - r * 0.46f, r * 1.44f, r * 0.92f, 2f, 2f, fillPaint);
                    fillPaint.Color = new SKColor(12, 18, 30, color.Alpha);
                    canvas.DrawRect(cx - r * 0.16f, cy - r * 0.32f, r * 0.32f, r * 0.64f, fillPaint);
                    strokePaint.Color = color;
                    strokePaint.StrokeWidth = 1.4f;
                    canvas.DrawLine(cx - r * 0.86f, cy - r * 0.76f, cx - r * 0.42f, cy - r * 0.76f, strokePaint);
                    canvas.DrawLine(cx + r * 0.42f, cy + r * 0.76f, cx + r * 0.86f, cy + r * 0.76f, strokePaint);
                    break;

                case SectorType.UnknownSignal:
                    strokePaint.Color = color;
                    strokePaint.StrokeWidth = 1.5f;
                    path.MoveTo(cx - r * 0.42f, cy - r * 0.25f);
                    path.CubicTo(cx - r * 0.42f, cy - r * 0.85f, cx + r * 0.48f, cy - r * 0.85f, cx + r * 0.45f, cy - r * 0.22f);
                    path.CubicTo(cx + r * 0.42f, cy + r * 0.10f, cx, cy + r * 0.08f, cx, cy + r * 0.35f);
                    canvas.DrawPath(path, strokePaint);
                    fillPaint.Color = color;
                    canvas.DrawCircle(cx, cy + r * 0.68f, r * 0.17f, fillPaint);
                    break;

                case SectorType.Boss:
                    path.MoveTo(cx - r * 0.88f, cy + r * 0.56f);
                    path.LineTo(cx - r * 0.98f, cy - r * 0.46f);
                    path.LineTo(cx - r * 0.40f, cy - r * 0.02f);
                    path.LineTo(cx, cy - r * 0.90f);
                    path.LineTo(cx + r * 0.40f, cy - r * 0.02f);
                    path.LineTo(cx + r * 0.98f, cy - r * 0.46f);
                    path.LineTo(cx + r * 0.88f, cy + r * 0.56f);
                    path.Close();
                    fillPaint.Color = color;
                    canvas.DrawPath(path, fillPaint);
                    fillPaint.Color = new SKColor(20, 16, 8, color.Alpha);
                    canvas.DrawCircle(cx, cy + r * 0.14f, r * 0.18f, fillPaint);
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

            byte a = (byte)(245 * alphaFactor);
            _fillPaint.Color = new SKColor(10, 14, 24, (byte)(240 * alphaFactor));
            canvas.DrawCircle(bx, by, 7.2f, _fillPaint);
            _strokePaint.Color = new SKColor(c.Red, c.Green, c.Blue, (byte)(190 * alphaFactor));
            _strokePaint.StrokeWidth = 1.0f;
            canvas.DrawCircle(bx, by, 7.2f, _strokePaint);

            _iconPath.Reset();
            switch (mod)
            {
                case SectorEnvironmentModifier.DriftingDebris:
                    _iconPath.MoveTo(bx - 1.2f, by - 3.6f);
                    _iconPath.LineTo(bx + 3.2f, by - 1.2f);
                    _iconPath.LineTo(bx + 2.4f, by + 3.0f);
                    _iconPath.LineTo(bx - 2.0f, by + 3.4f);
                    _iconPath.LineTo(bx - 3.6f, by + 0.2f);
                    _iconPath.Close();
                    _fillPaint.Color = new SKColor(c.Red, c.Green, c.Blue, a);
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;

                case SectorEnvironmentModifier.IonHaze:
                    _iconPath.MoveTo(bx + 0.8f, by - 4.0f);
                    _iconPath.LineTo(bx - 2.5f, by + 0.3f);
                    _iconPath.LineTo(bx + 0.2f, by + 0.3f);
                    _iconPath.LineTo(bx - 1.0f, by + 4.0f);
                    _iconPath.LineTo(bx + 2.6f, by - 0.6f);
                    _iconPath.LineTo(bx - 0.1f, by - 0.6f);
                    _iconPath.Close();
                    _fillPaint.Color = new SKColor(c.Red, c.Green, c.Blue, a);
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;

                case SectorEnvironmentModifier.SolarStorm:
                    _iconPath.MoveTo(bx, by - 4.2f);
                    _iconPath.LineTo(bx + 1.2f, by - 1.2f);
                    _iconPath.LineTo(bx + 4.2f, by);
                    _iconPath.LineTo(bx + 1.2f, by + 1.2f);
                    _iconPath.LineTo(bx, by + 4.2f);
                    _iconPath.LineTo(bx - 1.2f, by + 1.2f);
                    _iconPath.LineTo(bx - 4.2f, by);
                    _iconPath.LineTo(bx - 1.2f, by - 1.2f);
                    _iconPath.Close();
                    _fillPaint.Color = new SKColor(c.Red, c.Green, c.Blue, a);
                    canvas.DrawPath(_iconPath, _fillPaint);
                    break;
            }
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
                case SectorType.Shop: return new SKColor(45, 212, 191);
                case SectorType.Convoy: return new SKColor(34, 197, 94);
                case SectorType.UnknownSignal: return new SKColor(192, 132, 252);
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

        private static string GetBossShortName(LocalizationResourceManager loc, int layer)
        {
            int layersPerZone = SectorMapGraph.LayersPerZone;
            if (layer <= layersPerZone) return GetLoc(loc, "Boss_Short_5", "БОСС: СТРАЖ");
            if (layer <= layersPerZone * 2) return GetLoc(loc, "Boss_Short_10", "БОСС: РАЗРУШИТЕЛЬ");
            if (layer <= layersPerZone * 3) return GetLoc(loc, "Boss_Short_15", "БОСС: ШТОРМОВОЙ");
            return GetLoc(loc, "Boss_Short_20", "БОСС: ВЛАДЫКА РОЯ");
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
            _vignetteShader?.Dispose();
            _vignetteShader = null;
            _fillPaint.Dispose();
            _strokePaint.Dispose();
            _glowPaint.Dispose();
            _textPaint.Dispose();
            _vignettePaint.Dispose();
            _iconPath.Dispose();
            _edgePath.Dispose();
        }
    }
}
