using System;
using System.Collections.Generic;
using LacViet.CameraSystem;
using LacViet.Combat;
using LacViet.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Presentation
{
    /// <summary>
    /// Juice for the player's fights (T-092): camera shake, a spark burst where a blow lands and floating damage
    /// numbers. Listens to the player's <see cref="Fighter"/> events only; never changes damage, timing or time scale.
    /// Everything is pooled: one particle system, a fixed set of number labels.
    /// </summary>
    public sealed class HitFeedback : MonoBehaviour
    {
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Font font;
        [SerializeField] private float hitShake = 1.4f;
        [SerializeField] private float heavyHitShake = 2.4f;
        [SerializeField] private float takenShake = 2.2f;
        [SerializeField] private float shakeSeconds = 0.2f;
        [SerializeField] private int numberPool = 8;
        [SerializeField] private float numberSeconds = 0.8f;

        private Fighter _player;
        private ThirdPersonCamera _camera;
        private Camera _view;
        private ParticleSystem _sparks;
        private ParticleSystem.EmitParams _emit;
        private Text[] _numbers;
        private Vector3[] _numberWorld;
        private float[] _numberAge;
        private int _nextNumber;
        private RectTransform _canvasRect;
        // Damage numbers: Fighter.DamageTaken fires inside ApplyDamage, just before the attacker's HitLanded.
        private readonly Dictionary<Fighter, Action<DamageOutcome>> _watched = new Dictionary<Fighter, Action<DamageOutcome>>();
        private Fighter _lastDamaged;
        private float _lastDamage;
        private int _lastDamageFrame = -1;
        private float _scanTimer;

        public int SparksEmitted { get; private set; }
        public int NumbersShown { get; private set; }

        public void Bind(Fighter player, ThirdPersonCamera orbit, Material spark, Font uiFont)
        {
            Unbind();
            _player = player;
            _camera = orbit;
            _view = orbit != null ? orbit.GetComponent<Camera>() : Camera.main;
            if (spark != null) sparkMaterial = spark;
            if (uiFont != null) font = uiFont;
            if (_sparks == null) BuildSparks();
            if (_numbers == null) BuildNumbers();
            WatchFighters();
            if (_player != null)
            {
                _player.HitLanded += OnHitLanded;
                _player.DamageTaken += OnDamageTaken;
            }
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            foreach (var kv in _watched)
                if (kv.Key != null) kv.Key.DamageTaken -= kv.Value;
            _watched.Clear();
            if (_player == null) return;
            _player.HitLanded -= OnHitLanded;
            _player.DamageTaken -= OnDamageTaken;
        }

        private void WatchFighters()
        {
            IReadOnlyList<Fighter> all = Fighter.All;
            for (int i = 0; i < all.Count; i++)
            {
                Fighter f = all[i];
                if (f == null || f == _player || _watched.ContainsKey(f)) continue;
                Action<DamageOutcome> h = o =>
                {
                    _lastDamaged = f;
                    _lastDamage = o.Damage;
                    _lastDamageFrame = Time.frameCount;
                };
                f.DamageTaken += h;
                _watched.Add(f, h);
            }
        }

        private void Update()
        {
            _scanTimer -= Time.unscaledDeltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = 0.5f; // beasts and bots can spawn later
            WatchFighters();
        }

        private void OnHitLanded(IDamageable target, DamageResult result)
        {
            var c = target as Component;
            Vector3 at = c != null ? c.transform.position + Vector3.up * 1.15f : _player.transform.position + _player.transform.forward;
            if (c != null && (object)c == _lastDamaged && _lastDamageFrame == Time.frameCount && _lastDamage > 0f)
                ShowNumber(at + Vector3.up * 0.6f, _lastDamage,
                    result == DamageResult.Blocked ? new Color(0.75f, 0.85f, 1f) : new Color(1f, 0.88f, 0.45f));
            switch (result)
            {
                case DamageResult.Hit:
                case DamageResult.GuardBroken:
                    bool heavy = _player.CurrentAttackIsHeavy;
                    Shake(heavy ? heavyHitShake : hitShake);
                    Burst(at, heavy ? 26 : 16, new Color(1f, 0.78f, 0.36f), heavy ? 7f : 5f);
                    break;
                case DamageResult.Blocked:
                    Shake(hitShake * 0.5f);
                    Burst(at, 10, new Color(0.75f, 0.88f, 1f), 4f);
                    break;
                case DamageResult.Parried:
                    Shake(heavyHitShake);
                    Burst(at, 22, Color.white, 6f);
                    break;
            }
        }

        private void OnDamageTaken(DamageOutcome outcome)
        {
            if (outcome.Damage <= 0f || _player == null) return;
            Shake(takenShake);
            Burst(_player.transform.position + Vector3.up * 1.2f, 10, new Color(0.85f, 0.15f, 0.1f), 3.5f);
        }

        /// <summary>Shows a damage number above a world point (used for damage the player deals).</summary>
        public void ShowNumber(Vector3 world, float amount, Color color)
        {
            if (_numbers == null || amount < 0.5f) return;
            int i = _nextNumber;
            _nextNumber = (_nextNumber + 1) % _numbers.Length;
            _numberWorld[i] = world;
            _numberAge[i] = 0f;
            _numbers[i].text = Mathf.RoundToInt(amount).ToString();
            _numbers[i].color = color;
            _numbers[i].enabled = true;
            NumbersShown++;
        }

        private void Shake(float degrees)
        {
            if (_camera != null) _camera.AddShake(degrees, shakeSeconds);
        }

        private void Burst(Vector3 at, int count, Color color, float speed)
        {
            if (_sparks == null) return;
            _emit.position = at;
            _emit.startColor = color;
            for (int i = 0; i < count; i++)
            {
                _emit.velocity = UnityEngine.Random.onUnitSphere * speed * UnityEngine.Random.Range(0.4f, 1f) + Vector3.up * 1.5f;
                _emit.startSize = UnityEngine.Random.Range(0.08f, 0.22f);
                _sparks.Emit(_emit, 1);
            }
            SparksEmitted += count;
        }

        private void BuildSparks()
        {
            var go = new GameObject("HitSparks");
            go.transform.SetParent(transform, false);
            _sparks = go.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.4f);
            main.startSpeed = 0f;
            main.gravityModifier = 1.2f;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _sparks.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _sparks.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = _sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.5f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (sparkMaterial != null) r.sharedMaterial = sparkMaterial;
            else r.enabled = false; // no material in this build: skip the visual, keep the counters for tests
            _emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            _sparks.Play();
        }

        private void BuildNumbers()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform safe = HudKit.CreateCanvas(transform, "HitNumbersCanvas", 12);
            _canvasRect = (RectTransform)safe.parent;
            _numbers = new Text[numberPool];
            _numberWorld = new Vector3[numberPool];
            _numberAge = new float[numberPool];
            for (int i = 0; i < numberPool; i++)
            {
                Text t = HudKit.Label(_canvasRect, "Number" + i, "", font, 40, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-80f, -30f), new Vector2(80f, 30f));
                t.fontStyle = FontStyle.Bold;
                t.enabled = false;
                _numbers[i] = t;
                _numberAge[i] = numberSeconds;
            }
        }

        private void LateUpdate()
        {
            if (_numbers == null) return;
            if (_view == null) _view = Camera.main;
            float dt = Time.unscaledDeltaTime;
            float scale = _canvasRect != null && _canvasRect.localScale.x > 0f ? _canvasRect.localScale.x : 1f;
            for (int i = 0; i < _numbers.Length; i++)
            {
                if (!_numbers[i].enabled) continue;
                _numberAge[i] += dt;
                float t = _numberAge[i] / numberSeconds;
                if (t >= 1f || _view == null)
                {
                    _numbers[i].enabled = false;
                    continue;
                }
                Vector3 sp = _view.WorldToScreenPoint(_numberWorld[i] + Vector3.up * (t * 0.9f));
                if (sp.z <= 0f) { _numbers[i].enabled = false; continue; }
                var rt = _numbers[i].rectTransform;
                rt.anchoredPosition = new Vector2(sp.x / scale, sp.y / scale);
                float pop = t < 0.15f ? Mathf.Lerp(1.5f, 1f, t / 0.15f) : 1f;
                rt.localScale = new Vector3(pop, pop, 1f);
                Color c = _numbers[i].color;
                c.a = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
                _numbers[i].color = c;
            }
        }
    }
}
