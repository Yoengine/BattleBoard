using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ZarDuello.Game
{
    /// <summary>Masa üstü sahnesini (keçe, ahşap kenar, ışık, kamera) kod ile kurar.</summary>
    public static class TableBuilder
    {
        public static readonly Vector2 TableSize = new Vector2(19f, 13.2f);

        public static Transform Build(GameAssets assets)
        {
            var root = new GameObject("Masa").transform;

            var felt = GameObject.CreatePrimitive(PrimitiveType.Plane);
            felt.name = "Keçe";
            felt.transform.SetParent(root, false);
            felt.transform.localScale = new Vector3(TableSize.x / 10f, 1f, TableSize.y / 10f);
            felt.GetComponent<MeshRenderer>().sharedMaterial = assets.feltMaterial;
            felt.layer = 2;
            // Plane collider'ı ince; zarlar düşmesin diye kalın bir zemin ekle.
            var floor = new GameObject("Zemin");
            floor.transform.SetParent(root, false);
            floor.transform.localPosition = new Vector3(0, -0.5f, 0);
            floor.AddComponent<BoxCollider>().size = new Vector3(TableSize.x, 1f, TableSize.y);
            floor.layer = 2;

            const float t = 0.5f, h = 0.35f;
            float w = TableSize.x * 0.5f, d = TableSize.y * 0.5f;
            Edge(root, assets, new Vector3(0, h / 2, d + t / 2), new Vector3(TableSize.x + t * 2, h, t));
            Edge(root, assets, new Vector3(0, h / 2, -d - t / 2), new Vector3(TableSize.x + t * 2, h, t));
            Edge(root, assets, new Vector3(w + t / 2, h / 2, 0), new Vector3(t, h, TableSize.y));
            Edge(root, assets, new Vector3(-w - t / 2, h / 2, 0), new Vector3(t, h, TableSize.y));

            // Masanın altındaki koyu zemin (kamera kenarlarında boşluk görünmesin).
            var under = GameObject.CreatePrimitive(PrimitiveType.Plane);
            under.name = "Oda Zemini";
            under.transform.SetParent(root, false);
            under.transform.localPosition = new Vector3(0, -0.6f, 0);
            under.transform.localScale = new Vector3(8, 1, 8);
            under.GetComponent<MeshRenderer>().sharedMaterial = assets.woodMaterial;
            Object.Destroy(under.GetComponent<Collider>());

            // Masayı ikiye bölen orta şerit (zar tepsisi bunun içinde durur).
            BoardLayout.BuildStrip(root, assets, TableSize);

            BuildLight();
            BuildCamera();
            EnsureEventSystem();
            return root;
        }

        private static void Edge(Transform root, GameAssets assets, Vector3 pos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ahşap Kenar";
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = assets.woodMaterial;
            go.layer = 2;
        }

        private static void BuildLight()
        {
            var go = new GameObject("Güneş");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(58f, -25f, 0f);
        }

        public static readonly Vector3 CameraTarget = new Vector3(0.9f, 0f, -0.55f);
        public static readonly Vector3 CameraPosition = new Vector3(0.9f, 19.5f, -7.6f);

        public static Camera BuildCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.07f);
            // İki oyuncu panosu da görünsün diye yüksekten, dik açıyla bakar. Hedef noktası sağa kaydırıldı:
            // ekranın sağındaki HUD sütununun altına masanın boş kısmı denk gelir.
            cam.transform.position = CameraPosition;
            cam.transform.LookAt(CameraTarget);
            return cam;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
