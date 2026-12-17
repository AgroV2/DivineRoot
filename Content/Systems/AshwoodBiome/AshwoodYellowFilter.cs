using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using DivineRoot.Content.Configs;

namespace DivineRoot.Content.Systems.AshwoodBiome
{
    public class AshwoodYellowFilter : ModSystem
    {
        private const float MaxOpacity = 0.09f;
        private static readonly Color FilterColor = new(255, 214, 96);

        private static float strength;

        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu || !Main.LocalPlayer.active)
            {
                strength = 0f;
                return;
            }

            bool active = ModContent.GetInstance<VisualFilterConfig>().EnableAshwoodYellowFilter
                && Main.LocalPlayer.InModBiome<AshwoodBiome>();
            float target = active ? MaxOpacity : 0f;

            strength = MathHelper.Lerp(strength, target, 0.035f);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            layers.Insert(0, new LegacyGameInterfaceLayer(
                "DivineRoot: AshwoodYellowFilter",
                DrawFilter,
                InterfaceScaleType.None));
        }

        private bool DrawFilter()
        {
            if (strength <= 0.001f || Main.dedServ || Main.gameMenu)
                return true;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            int width = Main.screenWidth;
            int height = Main.screenHeight;
            const int steps = 12;

            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps;
                float t1 = (i + 1) / (float)steps;
                float opacity = strength * MathHelper.Lerp(0.45f, 1f, (t0 + t1) * 0.5f);
                int y0 = (int)(height * t0);
                int y1 = (int)(height * t1);
                Main.spriteBatch.Draw(pixel, new Rectangle(0, y0, width, y1 - y0), FilterColor * opacity);
            }
            return true;
        }
    }
}
