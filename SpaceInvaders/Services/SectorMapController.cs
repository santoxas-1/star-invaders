using System;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Контроллер полноэкранной прокручиваемой Галактической карты (чистая логика, без привязки к UI-платформе)
    public sealed class SectorMapController
    {
        public const float LayerSpacing = 84f;
        public const float TapMoveThreshold = 11f;
        public const float NodeHitRadius = 30f;
        public const float OpenTapGuardSeconds = 0.40f;
        public const float IntroPanDurationSeconds = 1.10f;
        public const float ReturnScrollDurationSeconds = 0.35f;
        public const float RevealDurationSeconds = 0.38f;
        public const float AnchorScreenRatioY = 0.68f;
        public const int FogScannerRangeLayers = 2;

        public bool RevealAllForDebug { get; set; }

        private bool _isDragging;
        private bool _exceededTapThreshold;
        private float _pressStartX;
        private float _pressStartY;
        private float _lastTouchY;
        private float _velocityY;

        private bool _isIntroPanning;
        private float _introPanElapsed;
        private float _introPanStartY;
        private float _introPanEndY;

        private bool _isSmoothScrolling;
        private float _smoothStartElapsed;
        private float _smoothDuration;
        private float _smoothStartY;
        private float _smoothTargetY;

        public float CameraY { get; private set; }
        public float RevealProgress { get; private set; } = 1f;
        public double OpenElapsed { get; private set; }
        public int? SelectedNodeId { get; private set; }
        public bool IsWarpPulsing { get; private set; }
        public int WarpFromNodeId { get; private set; }
        public int WarpToNodeId { get; private set; }
        public float WarpPulseProgress { get; private set; }

        public event Action SelectionChanged;
        public event Action ScrollChanged;

        public static float GetNodeWorldY(SectorNode node)
        {
            if (node == null) return 0f;
            return -(node.Layer - 1 + node.JitterY) * LayerSpacing;
        }

        public static float GetNodeScreenX(SectorNode node, float vw)
        {
            if (node == null) return vw * 0.5f;
            return node.NormalizedX * vw;
        }

        public float GetNodeScreenY(SectorNode node, float vh)
        {
            return vh * AnchorScreenRatioY + (GetNodeWorldY(node) - CameraY);
        }

        public static int GetZoneBossLayer(int currentLayer)
        {
            int clamped = Math.Max(1, currentLayer);
            return ((clamped - 1) / SectorMapGraph.LayersPerZone + 1) * SectorMapGraph.LayersPerZone;
        }

        public static int GetMaxRevealedLayer(int currentLayer)
        {
            return Math.Max(1, currentLayer) + FogScannerRangeLayers;
        }

        public bool IsNodeRevealed(SectorExpeditionDirector expedition, SectorNode node)
        {
            if (node == null) return false;
            if (RevealAllForDebug || expedition == null) return true;
            if (node.Id == expedition.CurrentNodeId || expedition.VisitedNodeIds.Contains(node.Id)) return true;

            int currentLayer = expedition.CurrentLayer;
            if (node.Layer <= GetMaxRevealedLayer(currentLayer)) return true;

            // Босс текущей зоны (и уже пройденных зон) всегда виден сквозь туман войны
            if (node.Type == SectorType.Boss && node.Layer <= GetZoneBossLayer(currentLayer)) return true;

            return false;
        }

        public void OpenForMap(SectorMapGraph graph, int currentNodeId, float vh, bool playIntroPan)
        {
            _isDragging = false;
            _exceededTapThreshold = false;
            _velocityY = 0f;
            _isSmoothScrolling = false;
            IsWarpPulsing = false;
            WarpFromNodeId = 0;
            WarpToNodeId = 0;
            WarpPulseProgress = 0f;
            SelectedNodeId = null;
            OpenElapsed = 0;
            RevealProgress = 0f;

            var currentNode = graph?.GetNode(currentNodeId) ?? graph?.GetStartNode();
            float targetCamY = GetNodeWorldY(currentNode);

            if (playIntroPan && graph != null)
            {
                int firstBossLayer = Math.Min(SectorMapGraph.LayersPerZone, graph.LayersCount);
                var bossNodes = graph.GetNodesInLayer(firstBossLayer);
                float firstBossY = bossNodes.Count > 0 ? GetNodeWorldY(bossNodes[0]) : -(firstBossLayer - 1) * LayerSpacing;
                _isIntroPanning = true;
                _introPanElapsed = 0f;
                _introPanStartY = ClampCamera(graph, firstBossY + vh * 0.16f, vh);
                _introPanEndY = ClampCamera(graph, targetCamY, vh);
                CameraY = _introPanStartY;
            }
            else
            {
                _isIntroPanning = false;
                CameraY = ClampCamera(graph, targetCamY, vh);
            }

            SelectionChanged?.Invoke();
            ScrollChanged?.Invoke();
        }

        public void StartWarpPulse(int fromNodeId, int toNodeId)
        {
            IsWarpPulsing = true;
            WarpFromNodeId = fromNodeId;
            WarpToNodeId = toNodeId;
            WarpPulseProgress = 0f;
            _velocityY = 0f;
            _isDragging = false;
            _isIntroPanning = false;
            _isSmoothScrolling = false;
        }

        public void ClearSelection()
        {
            if (SelectedNodeId.HasValue)
            {
                SelectedNodeId = null;
                SelectionChanged?.Invoke();
            }
        }

        public void SelectNode(int nodeId, SectorMapGraph graph, float vh)
        {
            var node = graph?.GetNode(nodeId);
            if (node == null) return;

            SelectedNodeId = nodeId;
            float nodeScreenY = GetNodeScreenY(node, vh);
            // Если узел оказался в нижней зоне, где выезжает карточка, мягко подтягиваем камеру вверх
            float maxComfortableScreenY = vh * 0.56f;
            if (nodeScreenY > maxComfortableScreenY)
            {
                float delta = nodeScreenY - maxComfortableScreenY;
                StartSmoothScroll(CameraY + delta, graph, vh, 0.24f);
            }

            SelectionChanged?.Invoke();
        }

        public void ScrollToShipSmooth(SectorMapGraph graph, int currentNodeId, float vh)
        {
            var currentNode = graph?.GetNode(currentNodeId);
            if (currentNode == null) return;
            _isIntroPanning = false;
            _velocityY = 0f;
            StartSmoothScroll(GetNodeWorldY(currentNode), graph, vh, ReturnScrollDurationSeconds);
        }

        public bool IsShipOffComfortZone(SectorMapGraph graph, int currentNodeId, float vh)
        {
            var currentNode = graph?.GetNode(currentNodeId);
            if (currentNode == null) return false;
            float dist = Math.Abs(CameraY - GetNodeWorldY(currentNode));
            return dist > LayerSpacing * 1.45f;
        }

        public void Update(double dt, SectorMapGraph graph, float vh, out bool warpPulseFinished)
        {
            warpPulseFinished = false;
            float fdt = (float)Math.Max(0.0, Math.Min(0.05, dt));
            OpenElapsed += fdt;

            if (RevealProgress < 1f)
            {
                RevealProgress = Math.Min(1f, RevealProgress + fdt / RevealDurationSeconds);
            }

            if (IsWarpPulsing)
            {
                WarpPulseProgress = Math.Min(1f, WarpPulseProgress + fdt / (float)SectorExpeditionDirector.WarpPulseDurationSeconds);
                if (WarpPulseProgress >= 1f)
                {
                    IsWarpPulsing = false;
                    warpPulseFinished = true;
                }
                return;
            }

            if (_isIntroPanning)
            {
                _introPanElapsed += fdt;
                float u = Math.Min(1f, _introPanElapsed / IntroPanDurationSeconds);
                float ease = 0.5f * (1f - (float)Math.Cos(Math.PI * u));
                CameraY = _introPanStartY + (_introPanEndY - _introPanStartY) * ease;
                if (u >= 1f)
                {
                    _isIntroPanning = false;
                    CameraY = _introPanEndY;
                }
                ScrollChanged?.Invoke();
                return;
            }

            if (_isSmoothScrolling)
            {
                _smoothStartElapsed += fdt;
                float u = Math.Min(1f, _smoothStartElapsed / Math.Max(0.05f, _smoothDuration));
                float ease = 1f - (float)Math.Pow(1f - u, 3.0);
                CameraY = _smoothStartY + (_smoothTargetY - _smoothStartY) * ease;
                if (u >= 1f)
                {
                    _isSmoothScrolling = false;
                    CameraY = _smoothTargetY;
                }
                ScrollChanged?.Invoke();
                return;
            }

            if (!_isDragging && Math.Abs(_velocityY) > 1f)
            {
                CameraY += _velocityY * fdt;
                _velocityY *= (float)Math.Exp(-fdt * 6.5);
                GetCameraBounds(graph, vh, out float minCam, out float maxCam);
                if (CameraY < minCam)
                {
                    CameraY += (minCam - CameraY) * Math.Min(1f, fdt * 12f);
                    _velocityY *= 0.5f;
                }
                else if (CameraY > maxCam)
                {
                    CameraY += (maxCam - CameraY) * Math.Min(1f, fdt * 12f);
                    _velocityY *= 0.5f;
                }
                if (Math.Abs(_velocityY) <= 4f) _velocityY = 0f;
                ScrollChanged?.Invoke();
            }
            else if (!_isDragging)
            {
                GetCameraBounds(graph, vh, out float minCam, out float maxCam);
                if (CameraY < minCam)
                {
                    CameraY += (minCam - CameraY) * Math.Min(1f, fdt * 14f);
                    if (Math.Abs(CameraY - minCam) < 0.5f) CameraY = minCam;
                    ScrollChanged?.Invoke();
                }
                else if (CameraY > maxCam)
                {
                    CameraY += (maxCam - CameraY) * Math.Min(1f, fdt * 14f);
                    if (Math.Abs(CameraY - maxCam) < 0.5f) CameraY = maxCam;
                    ScrollChanged?.Invoke();
                }
            }
        }

        public void OnTouchPressed(float vx, float vy)
        {
            if (IsWarpPulsing) return;

            _isIntroPanning = false;
            _isSmoothScrolling = false;
            _isDragging = true;
            _exceededTapThreshold = false;
            _pressStartX = vx;
            _pressStartY = vy;
            _lastTouchY = vy;
            _velocityY = 0f;
        }

        public void OnTouchMoved(float vx, float vy, SectorMapGraph graph, float vh)
        {
            if (!_isDragging || IsWarpPulsing) return;

            float totalDx = vx - _pressStartX;
            float totalDy = vy - _pressStartY;
            if (!_exceededTapThreshold && (totalDx * totalDx + totalDy * totalDy) >= TapMoveThreshold * TapMoveThreshold)
            {
                _exceededTapThreshold = true;
            }

            if (_exceededTapThreshold)
            {
                float dy = vy - _lastTouchY;
                GetCameraBounds(graph, vh, out float minCam, out float maxCam);
                float nextCam = CameraY - dy;
                // Мягкое «резиновое» сопротивление за границами карты
                if (nextCam < minCam || nextCam > maxCam)
                {
                    nextCam = CameraY - dy * 0.35f;
                }
                CameraY = nextCam;
                _velocityY = ClampVelocity(-dy * 45f, 1200f);
                ScrollChanged?.Invoke();
            }

            _lastTouchY = vy;
        }

        // Одиночный тап ТОЛЬКО выделяет узел и показывает карточку (повторный тап НЕ запускает прыжок!)
        public bool OnTouchReleased(float vx, float vy, SectorMapGraph graph, float vw, float vh)
        {
            if (!_isDragging) return false;
            _isDragging = false;

            if (_exceededTapThreshold || IsWarpPulsing)
            {
                return false;
            }

            if (OpenElapsed < OpenTapGuardSeconds)
            {
                return false;
            }

            if (graph == null) return false;

            SectorNode bestNode = null;
            float bestDistSq = NodeHitRadius * NodeHitRadius;
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                float nx = GetNodeScreenX(node, vw);
                float ny = GetNodeScreenY(node, vh);
                if (ny < -40f || ny > vh + 40f) continue;

                float dx = vx - nx;
                float dy = vy - ny;
                float distSq = dx * dx + dy * dy;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    bestNode = node;
                }
            }

            if (bestNode != null)
            {
                if (SelectedNodeId != bestNode.Id)
                {
                    SelectNode(bestNode.Id, graph, vh);
                }
                return true;
            }

            ClearSelection();
            return false;
        }

        private void StartSmoothScroll(float targetCameraY, SectorMapGraph graph, float vh, float duration)
        {
            _isSmoothScrolling = true;
            _smoothStartElapsed = 0f;
            _smoothDuration = duration;
            _smoothStartY = CameraY;
            _smoothTargetY = ClampCamera(graph, targetCameraY, vh);
        }

        private static void GetCameraBounds(SectorMapGraph graph, float vh, out float minCam, out float maxCam)
        {
            int layers = graph?.LayersCount ?? SectorMapGraph.DefaultLayersCount;
            float topWorldY = -(layers - 1) * LayerSpacing;
            // Сверху оставляем место под верхнюю полосу статуса (~95 px)
            minCam = topWorldY + vh * AnchorScreenRatioY - 125f;
            maxCam = 48f;
            if (minCam > maxCam) minCam = maxCam;
        }

        private static float ClampCamera(SectorMapGraph graph, float camY, float vh)
        {
            GetCameraBounds(graph, vh, out float minCam, out float maxCam);
            if (camY < minCam) return minCam;
            if (camY > maxCam) return maxCam;
            return camY;
        }

        private static float ClampVelocity(float v, float maxAbs)
        {
            if (v > maxAbs) return maxAbs;
            if (v < -maxAbs) return -maxAbs;
            return v;
        }
    }
}
