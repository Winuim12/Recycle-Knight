using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    internal static class ProjectileOutline
    {
        // Match gameplay pixel density. Raw pixels on the high-resolution effects sheets
        // are subpixel at gameplay zoom.
        private const float PixelsPerUnit = 72f;

        public static Mesh[] Build(Sprite[] sprites, int thickness, Color color, float glowOpacity,
            Color32[] pixels = null)
        {
            var texture = sprites[0].texture;
            pixels ??= texture.GetPixels32();
            var frames = new Mesh[sprites.Length];
            thickness = Mathf.Clamp(thickness, 1, 2);
            for (int i = 0; i < sprites.Length; i++)
                frames[i] = BuildFrame(sprites[i], pixels, texture.width, thickness, color, glowOpacity);
            return frames;
        }

        private static Mesh BuildFrame(Sprite sprite, Color32[] pixels, int textureWidth,
            int thickness, Color color, float glowOpacity)
        {
            var rect = sprite.rect;
            var pivot = sprite.pivot;
            float scale = PixelsPerUnit / sprite.pixelsPerUnit;
            int radius = thickness + (glowOpacity > 0f ? 1 : 0);
            int left = Mathf.FloorToInt(-pivot.x * scale) - radius;
            int bottom = Mathf.FloorToInt(-pivot.y * scale) - radius;
            int width = Mathf.CeilToInt((rect.width - pivot.x) * scale) + radius - left;
            int height = Mathf.CeilToInt((rect.height - pivot.y) * scale) + radius - bottom;
            var opaque = new bool[width, height];
            for (int y = 0; y < (int)rect.height; y++)
            for (int x = 0; x < (int)rect.width; x++)
            {
                if (pixels[((int)rect.y + y) * textureWidth + (int)rect.x + x].a < 128) continue;
                int column = Mathf.FloorToInt((x + .5f - pivot.x) * scale) - left;
                int row = Mathf.FloorToInt((y + .5f - pivot.y) * scale) - bottom;
                opaque[column, row] = true;
            }

            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var glow = new Color(color.r, color.g, color.b, color.a * glowOpacity);
            for (int y = 0; y < height; y++)
            {
                int runStart = 0;
                int runBand = 0;
                for (int x = 0; x <= width; x++)
                {
                    int band = x < width ? OutlineBand(opaque, x, y, radius, thickness) : 0;
                    if (band == runBand) continue;
                    if (runBand != 0)
                    {
                        float xMin = (runStart + left) / PixelsPerUnit;
                        float xMax = (x + left) / PixelsPerUnit;
                        float yMin = (y + bottom) / PixelsPerUnit;
                        float yMax = (y + bottom + 1) / PixelsPerUnit;
                        int index = vertices.Count;
                        vertices.Add(new Vector3(xMin, yMin));
                        vertices.Add(new Vector3(xMin, yMax));
                        vertices.Add(new Vector3(xMax, yMax));
                        vertices.Add(new Vector3(xMax, yMin));
                        for (int v = 0; v < 4; v++) colors.Add(runBand == 1 ? color : glow);
                        triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
                        triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 3);
                    }
                    runStart = x;
                    runBand = band;
                }
            }

            var mesh = new Mesh { name = sprite.name + " projectile outline" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static int OutlineBand(bool[,] opaque, int x, int y, int radius, int thickness)
        {
            if (opaque[x, y]) return 0;
            int nearest = radius * radius + 1;
            for (int row = Mathf.Max(0, y - radius); row <= Mathf.Min(opaque.GetLength(1) - 1, y + radius); row++)
            for (int column = Mathf.Max(0, x - radius); column <= Mathf.Min(opaque.GetLength(0) - 1, x + radius); column++)
            {
                if (!opaque[column, row]) continue;
                int dx = column - x;
                int dy = row - y;
                nearest = Mathf.Min(nearest, dx * dx + dy * dy);
            }
            if (nearest <= thickness * thickness) return 1;
            return nearest <= radius * radius ? 2 : 0;
        }
    }
}
