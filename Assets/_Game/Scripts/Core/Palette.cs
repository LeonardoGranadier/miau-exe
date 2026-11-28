using UnityEngine;

namespace ElGato
{
    // Art bible (single source of every color in the game)
    // Style: flat 2D cartoon, chunky rounded shapes with thick ink outlines, slightly exaggerated.
    // Mood: late night in a tiny bedroom; cool navy dark, cyan monitor glow and a warm lamp.
    public static class Palette
    {
        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Room
        public static readonly Color Wall = H("#2E3A5C");
        public static readonly Color WallStripe = H("#34416A");
        public static readonly Color WallTrim = H("#222B47");
        public static readonly Color Floor = H("#5A4A6B");
        public static readonly Color FloorLine = H("#4B3D5B");
        public static readonly Color Rug = H("#6B4E7A");
        public static readonly Color Props = H("#4F6D8A");
        public static readonly Color PropsLight = H("#7A93AD");
        public static readonly Color Chair = H("#3B4466");
        public static readonly Color Sky = H("#141A33");
        public static readonly Color City = H("#232B4A");
        public static readonly Color Moon = H("#F4F1D0");
        public static readonly Color CodeLine = H("#1A5E6B");

        // Office (Chapter 2): cold, grey-blue corporate
        public static readonly Color OfficeWall = H("#4E5A72");
        public static readonly Color OfficeWallDark = H("#434E64");
        public static readonly Color Carpet = H("#3A4155");
        public static readonly Color CarpetLine = H("#333A4D");
        public static readonly Color Cubicle = H("#7D8799");
        public static readonly Color CubicleDark = H("#646E82");
        public static readonly Color DaySky = H("#9FC3E0");
        public static readonly Color DayCity = H("#6F8AA6");
        public static readonly Color Fluorescent = H("#EAF4F2");
        public static readonly Color Plant = H("#4F8A5B");
        public static readonly Color Wood = H("#8A6A4F");
        public static readonly Color Cardboard = H("#B98A55");
        public static readonly Color BossBubble = H("#FBE3C4");

        // Street and shops (Chapter 3)
        public static readonly Color DuskSky = H("#6C5B8C");
        public static readonly Color DuskSkyLow = H("#C07A7A");
        public static readonly Color Asphalt = H("#3A3A48");
        public static readonly Color Sidewalk = H("#6E6A7A");
        public static readonly Color HouseA = H("#8C6E7E");
        public static readonly Color HouseB = H("#5E7A8C");
        public static readonly Color ShopWall = H("#3F4A63");
        public static readonly Color Parrot = H("#4FB06A");
        public static readonly Color Shell = H("#6B8E4E");

        // Livestream (Chapter 4)
        public static readonly Color Live = H("#E5484D");
        public static readonly Color BipBubble = H("#D8F7F8");
        public static readonly Color Purple = H("#8B5CF6");

        // Character
        public static readonly Color FurPrimary = H("#9A9AB0");
        public static readonly Color FurShade = H("#7C7C94");
        public static readonly Color FurSecondary = H("#E8E2D8");
        public static readonly Color EarInner = H("#D9A3A8");
        public static readonly Color EyeBags = H("#6E6E88");
        public static readonly Color Hoodie = H("#D9534F");
        public static readonly Color HoodieDark = H("#A93E3B");
        public static readonly Color Pants = H("#3B4466");

        // Shared / UI
        public static readonly Color Ink = H("#1A2036");
        public static readonly Color InkSoft = H("#3A4566");
        public static readonly Color Paper = H("#F7F3EA");
        public static readonly Color ScreenBg = H("#E3E9F2");
        public static readonly Color Glow = H("#5CE1E6");
        public static readonly Color Warn = H("#F2B134");
        public static readonly Color Danger = H("#E5484D");
        public static readonly Color Success = H("#4CC38A");
        public static readonly Color SuccessSoft = H("#DDF5E8");
        public static readonly Color White = new Color(1f, 1f, 1f, 1f);
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
        public static readonly Color UiOutline = new Color(0.62f, 0.62f, 0.66f, 1f);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Gray(float v) => new Color(v, v, v, 1f);

        public static readonly Color[] Confetti = { Glow, Warn, Danger, Success, Hoodie, Paper };
    }
}
