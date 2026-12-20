using System.Collections.Generic;
using UnityEngine;
namespace Siegebound
{
    // Each facet has its own normal. Colors are authored in sRGB.
    sealed class Sculpt
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            for (int j = 0; j < 3; j++) colors.Add(color);
        }
        public void Ring(float x, float y, float z, float rx, float h, float rz, float taper, int hex, int sides = 6)
        {
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            Vector3 foot = new Vector3(x, y, z), top = foot + Vector3.up * h;
            Vector3 Edge(int i)
            {
                float a = (i + .5f) * Mathf.PI * 2 / sides;
                return new Vector3(Mathf.Sin(a) * rx, 0, Mathf.Cos(a) * rz);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Edge(i), b = Edge(i + 1);
                Triangle(foot + a, foot + b, top + a * taper, color);
                if (taper == 0) continue;
                Triangle(top + a * taper, foot + b, top + b * taper, color);
                Triangle(top, top + a * taper, top + b * taper, color);
            }
        }
        public Mesh Finish()
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetColors(colors);
            int[] indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.triangles = indices; mesh.RecalculateNormals(); mesh.UploadMeshData(true);
            return mesh;
        }
        public static Mesh Guard(int dye, bool bow)
        {
            var m = new Sculpt();
            for (int s = -1; s <= 1; s += 2) m.Ring(.12f * s, 0, .06f * s, .13f, .42f, .17f, .8f, 0x422e29, 4);
            m.Ring(0, .32f, 0, .36f, .51f, .28f, .78f, dye);
            m.Ring(0, .78f, 0, .24f, .24f, .22f, 1, 0x8c5433);
            m.Ring(0, .95f, 0, .28f, .21f, .26f, .55f, bow ? dye : 0xc1cbd0);
            m.Ring(0, 1.15f, 0, .14f, .18f, .12f, 0, dye, 4);
            m.Ring(.32f, .35f, .16f, .04f, bow ? .9f : 1.26f, .04f, 1, 0x543222, 4);
            if (!bow)
            {
                m.Ring(.32f, 1.6f, .16f, .09f, .24f, .08f, 0, 0xe8ede8, 4);
                m.Ring(-.22f, .22f, .24f, .29f, .64f, .11f, 1, 0xe3b762, 4);
                m.Ring(-.22f, .28f, .27f, .24f, .52f, .12f, 1, dye, 4);
            }
            return m.Finish();
        }
        // Square rings use circumradii, so multiply half-extents by sqrt(2).
        void Block(float x, float y, float z, float width, float h, float depth, int tint)
        {
            Ring(x, y, z, width * .707107f, h, depth * .707107f, 1, tint, 4);
        }

        public static Mesh Crossing(Battle game)
        {
            var m = new Sculpt();
            int[] palette = { 0, 0xc7a467, 0x967647, 0x287f92, 0x593e2c };
            for (int c = 0; c < Battle.Cells; c++)
            {
                Ground tile = game.Land[c];
                int n = c + c / Battle.Width;
                int stride = Battle.Width + 1;
                var h = game.Heights;
                if (h[n] + h[n + 1] + h[n + stride] + h[n + stride + 1] > 0)
                {
                    float left = 2 * (c % Battle.Width), near = 2 * (c / Battle.Width);
                    Vector3 a = new Vector3(left, h[n], near);
                    Vector3 b = new Vector3(left + 2, h[n + 1], near);
                    Vector3 e = new Vector3(left, h[n + stride], near + 2);
                    Vector3 f = new Vector3(left + 2, h[n + stride + 1], near + 2);
                    Color tint = tile == Ground.Road ? new Color(.78f, .64f, .4f) :
                        Color.Lerp(new Color(.49f, .64f, .28f), new Color(.76f, .8f, .4f), h[n] / 7);
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear) tint = tint.linear;
                    if (a.y + e.y + b.y > 0) m.Triangle(a, e, b, tint);
                    if (b.y + e.y + f.y > 0) m.Triangle(b, e, f, tint);
                    continue;
                }
                if (tile == Ground.Grass) continue;
                var point = Battle.Center(c);
                float x = point.X, z = point.Y;
                m.Block(x, 0, z, 2, .024f, 2, palette[(int)tile]);
                if (tile == Ground.Bridge)
                {
                    for (int i = 0; i < 5; i++)
                        m.Block(x, .024f, z - .8f + .4f * i, 1.98f, .045f, .36f,
                            (c + i) % 2 == 0 ? 0xb48555 : 0xd0a16a);
                    for (int side = -1; side <= 1; side += 2)
                        if (game.Land[c + side] != Ground.Bridge)
                            m.Ring(x + .86f * side, 0, z, .13f, .69f, .13f, 1, 0x543b26);
                }
                else if (tile == Ground.Water)
                {
                    m.Block(x, .024f, z + .24f, .76f, .008f, .055f, 0xb1e7d8);
                }
            }
            return m.Finish();
        }

        public static Mesh Rampart(bool tower, bool damaged)
        {
            var m = new Sculpt();
            int rows = (tower ? 14 : 8) - (damaged ? 3 : 0);
            float depth = tower ? 2.7f : 1.86f;
            int[] stone = { 0xc3b9a4, 0xa0988f, 0xb0a795, 0xbdb4a2 };
            m.Block(0, 0, 0, 2, rows * .52f, depth - .12f, 0x655f5c);
            for (int j = 0; j < rows; j++)
            {
                int bricks = j % 2 + 2;
                for (int i = 0; i < bricks; i++)
                {
                    float w = 2f / bricks;
                    m.Block(-1 + (i + .5f) * w, j * .52f, 0, w - .025f, .49f, depth,
                        damaged && j >= rows - 2 ? 0x736861 : stone[(i + j) % 4]);
                }
            }
            float top = rows * .52f;
            m.Block(0, top, 0, 2, .25f, depth + .23f, 0xe5d6b4);
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = s * depth / 2;
                m.Block(-.54f, top + .25f, edge, .58f, .73f, .47f, 0xcebea3);
                if (!damaged) m.Block(.54f, top + .25f, edge, .58f, .73f, .47f, 0xcebea3);
                if (!tower) continue;
                m.Block(0, top - 2.2f, edge, .16f, 1.14f, .045f, 0x302f34);
                if (damaged) continue;
                m.Block(0, top - 5.3f, edge, 1.04f, 2.7f, .08f, 0x224c76);
                m.Block(0, top - 5.3f, edge, .18f, 2.7f, .1f, 0xe9b351);
                m.Block(0, top - 3.75f, edge, .78f, .18f, .11f, 0xe9b351);
            }
            if (tower && !damaged)
            {
                m.Ring(0, top, 0, .068f, 4, .068f, 1, 0x603927);
                m.Block(1, top + 2.6f, 0, 2, 1.27f, .06f, 0x145386);
                m.Block(1, top + 3.7f, 0, 2, .12f, .08f, 0xffce68);
                m.Ring(0, top + 4, 0, .16f, .44f, .16f, 0, 0xf6c65b);
            }
            return m.Finish();
        }

        public static Mesh Marker(int color)
        {
            var m = new Sculpt();
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Block(sign * .89f, .08f, 0, .16f, .16f, 1.95f, color);
                m.Block(0, .08f, sign * .89f, 1.95f, .16f, .16f, color);
            }
            return m.Finish();
        }

        public static Mesh Keep()
        {
            var m = new Sculpt();
            m.Block(0, 0, 0, 5, 3.9f, 4, 0xc4b595);
            m.Block(0, 3.9f, 0, 5.3f, .4f, 4.3f, 0xf5d48c);
            m.Ring(0, 4.3f, 0, 4.1f, 3, 3.4f, .26f, 0x284566, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Block(0, 0, side * 2, 1.6f, 2.7f, .16f, 0x694023);
                m.Block(0, 2.65f, side * 2, 1.7f, .18f, .3f, 0xffc750);
                for (int corner = -1; corner <= 1; corner += 2)
                {
                    float x = side * 2.15f, z = corner * 1.7f;
                    m.Ring(x, 0, z, 1, 5, 1, .92f, 0xb2a28f, 8);
                    m.Ring(x, 5, z, 1.18f, .5f, 1.18f, 1, 0xf8cf77, 8);
                    m.Ring(x, 5.5f, z, 1.27f, 2.4f, 1.27f, 0, 0x194467, 8);
                    m.Ring(x, 7.8f, z, .16f, .55f, .16f, 0, 0xffc31e);
                }
            }
            m.Ring(0, 7, 0, .1f, 4, .1f, 1, 0x8f5624);
            m.Block(1.25f, 9, 0, 2.5f, 1.9f, .1f, 0xffba24);
            m.Block(1.2f, 9, 0, .4f, 1.9f, .14f, 0xffffae);
            return m.Finish();
        }

        public static Mesh Meadow()
        {
            var m = new Sculpt();
            var random = new System.Random(72);
            for (int x = -32; x <= 224; x += 4)
                for (int z = -32; z <= 224; z += 4)
                {
                    float n = Mathf.PerlinNoise(x * .05f + 40, z * .05f + 40);
                    int grass = n < .35f ? 0x819e4c : n < .56f ? 0x91aa50 : 0x9bb659;
                    m.Ring(x, -.2f, z, 2.83f, .2f, 2.83f, 1, grass, 4);
                    if (x <= 0 || x >= 192 || z <= 0 || z >= 192)
                    {
                        float size = 1 + (float)random.NextDouble() * 3;
                        m.Ring(x, 0, z, size, 2 * size, size, 0, 0x245549);
                        m.Ring(x, size, z, .74f * size, 1.6f * size, .74f * size, 0, 0x407b56);
                    }
                    else m.Ring(x, 0, z, .18f, .16f, .14f, 0, 0xc3c966, 3);
                }
            return m.Finish();
        }
    }
}
