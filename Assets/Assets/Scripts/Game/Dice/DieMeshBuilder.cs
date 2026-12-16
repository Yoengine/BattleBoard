using UnityEngine;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// 3x2 zar yüzü atlasını (üst sıra 1-2-3, alt sıra 4-5-6) kullanan küp mesh'i üretir.
    /// Karşılıklı yüzlerin toplamı 7'dir.
    /// </summary>
    public static class DieMeshBuilder
    {
        private static Mesh _cached;

        /// <summary>Yüzün yerel normali.</summary>
        public static Vector3 LocalNormal(DiceFace face)
        {
            switch (face)
            {
                case DiceFace.Kilic: return Vector3.up;
                case DiceFace.Kurukafa: return Vector3.down;
                case DiceFace.Kalkan: return Vector3.forward;
                case DiceFace.Simsek: return Vector3.back;
                case DiceFace.Kalp: return Vector3.right;
                default: return Vector3.left; // Yildiz
            }
        }

        /// <summary>Yüz dokusunun "yukarı" yönü (atlasta v artan yön).</summary>
        private static Vector3 LocalUp(DiceFace face)
        {
            Vector3 n = LocalNormal(face);
            return Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
        }

        public static Mesh Get()
        {
            if (_cached != null) return _cached;

            var verts = new Vector3[24];
            var normals = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];
            const float inset = 0.012f;

            for (int f = 0; f < 6; f++)
            {
                var face = (DiceFace)(f + 1);
                Vector3 n = LocalNormal(face);
                Vector3 up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 r = Vector3.Cross(n, up);
                Vector3 c = n * 0.5f;

                int col = f % 3, row = f / 3;
                float u0 = col / 3f + inset, u1 = (col + 1) / 3f - inset;
                float v1 = 1f - row * 0.5f - inset, v0 = 1f - (row + 1) * 0.5f + inset;

                int b = f * 4;
                verts[b + 0] = c + (-r - up) * 0.5f; uvs[b + 0] = new Vector2(u0, v0);
                verts[b + 1] = c + (r - up) * 0.5f; uvs[b + 1] = new Vector2(u1, v0);
                verts[b + 2] = c + (r + up) * 0.5f; uvs[b + 2] = new Vector2(u1, v1);
                verts[b + 3] = c + (-r + up) * 0.5f; uvs[b + 3] = new Vector2(u0, v1);
                for (int k = 0; k < 4; k++) normals[b + k] = n;

                int t = f * 6;
                tris[t + 0] = b + 0; tris[t + 1] = b + 3; tris[t + 2] = b + 2;
                tris[t + 3] = b + 0; tris[t + 4] = b + 2; tris[t + 5] = b + 1;
            }

            _cached = new Mesh { name = "DieMesh", vertices = verts, normals = normals, uv = uvs, triangles = tris };
            _cached.RecalculateBounds();
            _cached.RecalculateTangents();
            return _cached;
        }

        /// <summary>
        /// Verilen yüzü yukarı bakar hale getiren dönüş. yaw = 0'da yüzdeki yazı ve sayı
        /// masanın karşı tarafına doğru düz okunur (6 ile 9 karışmasın).
        /// </summary>
        public static Quaternion RotationFor(DiceFace face, float yaw)
        {
            Quaternion toUp = Quaternion.FromToRotation(LocalNormal(face), Vector3.up);
            Vector3 texUp = toUp * LocalUp(face);
            texUp.y = 0;
            float align = Vector3.SignedAngle(texUp, Vector3.forward, Vector3.up);
            return Quaternion.AngleAxis(yaw + align, Vector3.up) * toUp;
        }

        /// <summary>Dünyada yukarı en çok bakan yüz.</summary>
        public static DiceFace TopFace(Quaternion rotation, out float dot)
        {
            DiceFace best = DiceFace.Kilic;
            dot = -2f;
            for (int i = 1; i <= 6; i++)
            {
                var f = (DiceFace)i;
                float d = Vector3.Dot(rotation * LocalNormal(f), Vector3.up);
                if (d > dot) { dot = d; best = f; }
            }
            return best;
        }
    }
}
