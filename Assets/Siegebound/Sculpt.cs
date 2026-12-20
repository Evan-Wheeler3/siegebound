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
