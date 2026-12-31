using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace BossAIChoiceOldFights.Empress.Rendering;

/// <summary>A projectile that draws shapes of its own with a shader, after everything else in the world.</summary>
internal interface IEmpressPrimitive
{
    void DrawPrimitives();
}

/// <summary>Draws them. Calamity Overhaul has the same for its own projectiles, but only for those.</summary>
internal class EmpressPrimitiveRender : RenderHandle
{
    public override float Weight => 1.2f;

    public override bool Active => EmpressFight.HasTraces;

    public override void EndEntityDraw(SpriteBatch spriteBatch, Main main) {
        foreach (var projectile in Main.ActiveProjectiles) {
            if (projectile.ModProjectile is IEmpressPrimitive shape) {
                shape.DrawPrimitives();
            }
        }
    }
}
