using System;
using System.Collections.Generic;
using SkiaSharp;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Реестр отрисовщиков врагов по типу класса (исключает switch по EnemyType)
    public class EnemyRendererRegistry
    {
        private readonly Dictionary<Type, IEnemyRenderer> _renderers = new Dictionary<Type, IEnemyRenderer>();

        public EnemyRendererRegistry()
        {
            Register<AsteroidEnemy>(new AsteroidRenderer());
            Register<ScoutEnemy>(new ScoutRenderer());
            Register<DiverEnemy>(new DiverRenderer());
            Register<TutorialBossEnemy>(new TutorialBossRenderer());
            Register<ConvoyCargoEnemy>(new ConvoyCargoRenderer());
            Register<HamsterHopperEnemy>(new HamsterHopperRenderer());
            Register<MatryonaBossEnemy>(new MatryonaBossRenderer());
        }

        public void Register<TEnemy>(IEnemyRenderer renderer) where TEnemy : EnemyBase
        {
            if (renderer != null)
            {
                _renderers[typeof(TEnemy)] = renderer;
            }
        }

        public void DrawAll(SKCanvas canvas, TutorialDirector director, RenderPalette palette, float animTime)
        {
            var enemies = director.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.IsAlive) continue;

                if (_renderers.TryGetValue(enemy.GetType(), out var renderer))
                {
                    renderer.Draw(canvas, enemy, director, palette, animTime);
                }
            }
        }
    }
}
