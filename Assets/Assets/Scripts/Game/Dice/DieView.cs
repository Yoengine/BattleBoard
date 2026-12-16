using System.Collections;
using UnityEngine;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>Fiziksel tek zar: atılır, durunca üstteki yüzü okunur, sonra sıraya dizilir.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider), typeof(MeshRenderer))]
    public sealed class DieView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public int Index { get; private set; }
        public DiceFace Face { get; private set; } = DiceFace.Kilic;
        public bool Held { get; private set; }
        public bool Highlighted { get; private set; }

        private Rigidbody _rb;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private float _size;

        public static DieView Create(Transform parent, int index, Material material, float size)
        {
            var go = new GameObject($"Zar {index + 1}");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = DieMeshBuilder.Get();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            var col = go.AddComponent<BoxCollider>();
            col.size = Vector3.one;
            var pm = new PhysicsMaterial("Zar") { bounciness = 0.25f, dynamicFriction = 0.45f, staticFriction = 0.5f };
            col.sharedMaterial = pm;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            rb.linearDamping = 0.1f;
            rb.angularDamping = 0.25f;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.isKinematic = true;
            var view = go.AddComponent<DieView>();
            view.Index = index;
            view._size = size;
            return view;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _renderer = GetComponent<MeshRenderer>();
            _mpb = new MaterialPropertyBlock();
        }

        public bool IsMoving => !_rb.isKinematic && !_rb.IsSleeping() &&
                                (_rb.linearVelocity.sqrMagnitude > 0.0004f || _rb.angularVelocity.sqrMagnitude > 0.004f);

        public void Throw(Vector3 from, Vector3 force, Vector3 torque)
        {
            var rot = Random.rotationUniform;
            _rb.isKinematic = false;
            // Rigidbody pozu doğrudan ayarlanmalı; yalnızca transform'u değiştirmek fizikte kaybolur.
            _rb.position = from;
            _rb.rotation = rot;
            transform.SetPositionAndRotation(from, rot);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.AddForce(force, ForceMode.Impulse);
            _rb.AddTorque(torque, ForceMode.Impulse);
        }

        /// <summary>Fizik durduktan sonra üstteki yüzü okur ve zarı düzgün oturtur.</summary>
        public DiceFace ReadAndFreeze()
        {
            _rb.isKinematic = true;
            Face = DieMeshBuilder.TopFace(transform.rotation, out _);
            return Face;
        }

        public void SetFaceImmediate(DiceFace face, Vector3 position)
        {
            Face = face;
            _rb.isKinematic = true;
            transform.SetPositionAndRotation(position, DieMeshBuilder.RotationFor(face, 0f));
        }

        /// <summary>Zarı yumuşakça hedef konuma ve yüz yukarı gelecek dönüşe taşır.</summary>
        public IEnumerator MoveTo(Vector3 target, float duration)
        {
            _rb.isKinematic = true;
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            Quaternion r1 = DieMeshBuilder.RotationFor(Face, 0f);
            Vector3 lift = Vector3.up * _size * 0.6f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                transform.position = Vector3.Lerp(p0, target, k) + lift * Mathf.Sin(k * Mathf.PI);
                transform.rotation = Quaternion.Slerp(r0, r1, k);
                yield return null;
            }
            transform.SetPositionAndRotation(target, r1);
        }

        /// <summary>Zarın yüz atlasını değiştirir (kahramana özel zar).</summary>
        public void SetAtlas(Texture atlas)
        {
            if (atlas == null) return;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(BaseMap, atlas);
            _renderer.SetPropertyBlock(_mpb);
        }

        public void SetHeld(bool held)
        {
            Held = held;
            RefreshTint();
        }

        public void SetHighlighted(bool on)
        {
            Highlighted = on;
            RefreshTint();
        }

        private void RefreshTint()
        {
            // Yalnızca taban rengi: emisyon anahtar kelimesi build'de atılabildiği için kullanılmıyor.
            _renderer.GetPropertyBlock(_mpb);
            Color c = Held
                ? (Highlighted ? new Color(1f, 0.9f, 0.55f) : new Color(1f, 0.78f, 0.35f))
                : (Highlighted ? new Color(0.8f, 0.92f, 1f) : Color.white);
            _mpb.SetColor(BaseColor, c);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
