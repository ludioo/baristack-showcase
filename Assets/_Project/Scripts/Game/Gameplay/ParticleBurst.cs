using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.Gameplay
{
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ParticleBurst : MonoBehaviour
    {
        public const int Capacity = 12;

        [SerializeField] private ParticleSystem _system;
        [SerializeField] private RectTransform _area;
        [SerializeField] private RawImage[] _quads;
        [SerializeField] private Color[] _palette;

        private readonly ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[Capacity];
        private int _visibleCount;

        internal void SparkleAt(Vector3 worldPosition)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Begin();
            var center = _area.InverseTransformPoint(worldPosition);
            center.z = 0f;
            for (var i = 0; i < Capacity; i++)
            {
                var angle = i * 2.39996f;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                Emit(i, center + Vector3.Scale(direction, new Vector3(90f, 120f)),
                    direction * (130f + i * 7f), 30f + i % 3 * 9f, 0.36f);
            }

            Refresh();
        }

        internal void Confetti(bool fromLeft)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Begin();
            var area = _area.rect;
            var direction = fromLeft ? 1f : -1f;
            var launchX = Mathf.Min(area.width * 0.34f, 350f);
            var launchY = Mathf.Min(area.height * 0.27f, 340f);
            for (var i = 0; i < Capacity; i++)
            {
                var x = direction * (-launchX + i % 4 * 36f);
                var y = launchY - i / 4 * 47f;
                Emit(i, new Vector3(x, y), new Vector3(direction * (140f + i * 17f), -(94f + i * 15f)),
                    26f + i % 4 * 6f, 0.6f);
            }

            Refresh();
        }

        internal void Clear()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void Begin()
        {
            gameObject.SetActive(true);
            _system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            _system.Play(false);
        }

        private void Emit(int index, Vector3 position, Vector3 velocity, float size, float seconds)
        {
            _system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startLifetime = seconds,
                startSize = size,
                startColor = _palette[index % _palette.Length],
            }, 1);
        }

        private void LateUpdate()
        {
            Refresh();
            if (_visibleCount == 0)
            {
                Clear();
            }
        }

        private void Refresh()
        {
            var count = _system.GetParticles(_particles);
            for (var i = 0; i < count; i++)
            {
                var quad = _quads[i];
                var particle = _particles[i];
                var tint = (Color)particle.startColor;
                tint.a *= Mathf.Clamp01(particle.remainingLifetime * 8f);
                quad.rectTransform.anchoredPosition = particle.position;
                quad.rectTransform.sizeDelta = Vector2.one * particle.GetCurrentSize(_system);
                quad.color = tint;
                quad.enabled = true;
            }

            HideQuads(count);
            _visibleCount = count;
        }

        private void OnDisable()
        {
            if (_system != null && Application.isPlaying)
            {
                _system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            HideQuads(0);
            _visibleCount = 0;
        }

        private void HideQuads(int first)
        {
            for (var i = first; i < _visibleCount; i++)
            {
                var quad = _quads[i];
                if (quad != null)
                {
                    quad.enabled = false;
                }
            }
        }
    }
}
