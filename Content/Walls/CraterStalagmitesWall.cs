using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Walls
{
    public class CraterStalagmitesWall : ModWall
    {
        public override string Texture => "DivineRoot/Content/Tiles/CraterStalagmites";

        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = false;

            AddMapEntry(new Color(120, 35, 15), CreateMapEntryName());
        }

        public override void KillWall(int i, int j, ref bool fail)
        {
            fail = true;
        }

        public override bool CanExplode(int i, int j)
        {
            return false;
        }

        public override bool Drop(int i, int j, ref int type)
        {
            return false;
        }

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            return false;
        }
    }
}
