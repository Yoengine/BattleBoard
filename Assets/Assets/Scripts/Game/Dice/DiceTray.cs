using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Masadaki zar tepsisi: zarları fizikle atar, durunca yüzleri okur ve okunaklı bir sıraya dizer.
    /// Zara tıklanınca DieClicked olayı tetiklenir.
    /// </summary>
    public sealed class DiceTray : MonoBehaviour
    {
        public event Action<int> DieClicked;

        public bool Busy { get; private set; }
        public int ActiveCount { get; private set; }
        public IReadOnlyList<DieView> Dice => _dice;

        private readonly List<DieView> _dice = new List<DieView>();
        private Vector2 _halfSize;
        private float _dieSize;
        private AudioSource _audio;
        private GameAssets _assets;
        private Camera _cam;
        private int _hover = -1;

        public static DiceTray Create(Transform parent, GameAssets assets, Vector3 center, Vector2 size, float dieSize, int count)
        {
            var go = new GameObject("Zar Tepsisi");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var tray = go.AddComponent<DiceTray>();
            tray._assets = assets;
            tray._halfSize = size * 0.5f;
            tray._dieSize = dieSize;
            tray._audio = go.AddComponent<AudioSource>();
            tray._audio.playOnAwake = false;
            tray.BuildWalls(assets);
            for (int i = 0; i < count; i++)
                tray._dice.Add(DieView.Create(go.transform, i, assets.diceMaterial, dieSize));
            tray.SetActiveCount(count);
            tray.ArrangeImmediate();
            return tray;
        }

        private void BuildWalls(GameAssets assets)
        {
            const float h = 1.2f, t = 0.1f;
            float w = _halfSize.x, d = _halfSize.y;
            MakeWall("Duvar K", new Vector3(0, h / 2, d + t / 2), new Vector3(w * 2 + t * 2, h, t), assets);
            MakeWall("Duvar G", new Vector3(0, h / 2, -d - t / 2), new Vector3(w * 2 + t * 2, h, t), assets);
            MakeWall("Duvar D", new Vector3(w + t / 2, h / 2, 0), new Vector3(t, h, d * 2), assets);
            MakeWall("Duvar B", new Vector3(-w - t / 2, h / 2, 0), new Vector3(t, h, d * 2), assets);
            // Görünmez tavan: zarlar tepsiden fırlamasın.
            var lid = new GameObject("Tavan");
            lid.transform.SetParent(transform, false);
            lid.transform.localPosition = new Vector3(0, 2.5f, 0);
            lid.AddComponent<BoxCollider>().size = new Vector3(w * 2, 0.1f, d * 2);
            lid.layer = 2;
        }

        private void MakeWall(string name, Vector3 localPos, Vector3 size, GameAssets assets)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            // Collider tam yükseklikte ama görünmez; sadece alçak bir ahşap kenar görünür.
            go.GetComponent<MeshRenderer>().enabled = false;
            go.layer = 2; // Ignore Raycast: zar tıklamalarını engellemesin
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = name + " Görsel";
            Destroy(rim.GetComponent<Collider>());
            rim.transform.SetParent(transform, false);
            rim.transform.localPosition = new Vector3(localPos.x, 0.12f, localPos.z);
            rim.transform.localScale = new Vector3(size.x, 0.24f, size.z);
            rim.GetComponent<MeshRenderer>().sharedMaterial = assets.woodMaterial;
        }

        public void SetActiveCount(int n)
        {
            ActiveCount = Mathf.Clamp(n, 0, _dice.Count);
            for (int i = 0; i < _dice.Count; i++) _dice[i].gameObject.SetActive(i < ActiveCount);
        }

        public Vector3 SlotPosition(int i)
        {
            float spacing = _dieSize * 1.45f;
            float x = (i - (ActiveCount - 1) * 0.5f) * spacing;
            return transform.position + new Vector3(x, _dieSize * 0.5f, 0f);
        }

        public void ArrangeImmediate()
        {
            for (int i = 0; i < ActiveCount; i++) _dice[i].SetFaceImmediate(_dice[i].Face, SlotPosition(i));
        }

        public void ShowValues(DiceSet set)
        {
            for (int i = 0; i < Mathf.Min(set.Count, ActiveCount); i++)
            {
                _dice[i].SetFaceImmediate(set[i], SlotPosition(i));
                _dice[i].SetHeld(set.IsHeld(i));
            }
        }

        public void SetHeld(int index, bool held) => _dice[index].SetHeld(held);

        private Texture _atlas;
        /// <summary>Tüm zarların yüz atlası (zarı atan kahramana göre).</summary>
        public void SetAtlas(Texture atlas)
        {
            if (atlas == null || atlas == _atlas) return;
            _atlas = atlas;
            foreach (var d in _dice) d.SetAtlas(atlas);
        }

        public void ClearHeld()
        {
            foreach (var d in _dice) d.SetHeld(false);
        }

        /// <summary>
        /// Verilen zarları fizikle atar. side: +1 üst oyuncu, -1 alt oyuncu (atış yönü).
        /// Bittiğinde okunan yüzleri onDone ile bildirir.
        /// </summary>
        public void Roll(int[] indices, int side, Action<int[], DiceFace[]> onDone)
        {
            if (Busy) return;
            StartCoroutine(RollRoutine(indices, side, onDone));
        }

        private IEnumerator RollRoutine(int[] indices, int side, Action<int[], DiceFace[]> onDone)
        {
            Busy = true;
            PlayRandom(_assets.diceThrow);

            float startZ = -side * (_halfSize.y - _dieSize);
            for (int k = 0; k < indices.Length; k++)
            {
                var die = _dice[indices[k]];
                Vector3 from = transform.position + new Vector3(
                    UnityEngine.Random.Range(-_halfSize.x * 0.6f, _halfSize.x * 0.6f),
                    1.2f + k * 0.15f,
                    startZ);
                Vector3 force = new Vector3(UnityEngine.Random.Range(-0.04f, 0.04f), -0.02f, side * UnityEngine.Random.Range(0.06f, 0.11f));
                Vector3 torque = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(0.01f, 0.03f);
                die.Throw(from, force, torque);
            }

            yield return new WaitForSeconds(0.35f);
            float timeout = 3.5f;
            while (timeout > 0f)
            {
                bool moving = false;
                foreach (int i in indices) if (_dice[i].IsMoving) { moving = true; break; }
                if (!moving) break;
                timeout -= Time.deltaTime;
                yield return null;
            }

            var faces = new DiceFace[indices.Length];
            for (int k = 0; k < indices.Length; k++) faces[k] = _dice[indices[k]].ReadAndFreeze();

            yield return new WaitForSeconds(0.25f);

            // Okunaklı olsun diye tüm zarları sıraya diz.
            var moves = new List<Coroutine>();
            for (int i = 0; i < ActiveCount; i++) moves.Add(StartCoroutine(_dice[i].MoveTo(SlotPosition(i), 0.35f)));
            foreach (var m in moves) yield return m;

            Busy = false;
            onDone?.Invoke(indices, faces);
        }

        private void PlayRandom(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0 || _audio == null) return;
            _audio.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)]);
        }

        private void Update()
        {
            if (_cam == null) _cam = Camera.main;
            var mouse = Mouse.current;
            if (_cam == null || mouse == null) return;

            int hit = -1;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!Busy && !overUi)
            {
                Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var info, 100f))
                {
                    var die = info.collider.GetComponent<DieView>();
                    if (die != null && die.gameObject.activeSelf) hit = die.Index;
                }
            }

            if (hit != _hover)
            {
                if (_hover >= 0) _dice[_hover].SetHighlighted(false);
                if (hit >= 0) _dice[hit].SetHighlighted(true);
                _hover = hit;
            }

            if (hit >= 0 && mouse.leftButton.wasPressedThisFrame) DieClicked?.Invoke(hit);
        }
    }
}
