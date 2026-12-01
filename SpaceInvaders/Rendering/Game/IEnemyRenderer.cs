using SkiaSharp;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Интерфейс отрисовщика конкретного типа врага
    public interface IEnemyRenderer
    {
        void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime);
    }
}
