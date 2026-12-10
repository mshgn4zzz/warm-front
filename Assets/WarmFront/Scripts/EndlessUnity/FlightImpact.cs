using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightImpact : MonoBehaviour
    {
        private const float FragmentLifetime = 1.65f;

        [SerializeField] private ParticleSystem _flash;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private MeshRenderer[] _fragments;

        private Vector3[] _velocities;
        private Vector3[] _turns;
        private float _age = FragmentLifetime;

        public void SetUp(ParticleSystem flash, ParticleSystem dust, MeshRenderer[] fragments)
        {
            _flash = flash;
            _dust = dust;
            _fragments = fragments;
        }

        public void Burst(Vector3 location, Vector3 velocity, Material paint)
        {
            _age = 0f;
            Vector3 center = location - velocity.normalized * 1.9f;
            _flash.transform.position = center;
            _dust.transform.position = center;
            _flash.Play();
            _dust.Play();
            _flash.Emit(34);
            _dust.Emit(19);

            _velocities = new Vector3[_fragments.Length];
            _turns = new Vector3[_fragments.Length];
            Vector3 wake = velocity * 0.19f;
            for (int index = 0; index < _fragments.Length; index++)
            {
                MeshRenderer fragment = _fragments[index];
                Vector3 scatter = Random.onUnitSphere;
                Vector3 away = Vector3.Reflect(scatter, velocity.normalized);
                if (Vector3.Dot(scatter, velocity) > 0f)
                {
                    scatter = away;
                }

                _velocities[index] = wake + scatter * Random.Range(12f, 30f) + Vector3.up * 9f;
                _turns[index] = Random.insideUnitSphere * 380f;
                fragment.sharedMaterial = paint;
                fragment.transform.SetPositionAndRotation(center + scatter * 0.5f, Random.rotation);
                fragment.transform.localScale = Vector3.one * Random.Range(0.52f, 2.8f);
                fragment.gameObject.SetActive(true);
            }
        }

        public void Advance(float seconds)
        {
            if (_age >= FragmentLifetime)
            {
                return;
            }

            _age += seconds;
            if (_age >= FragmentLifetime)
            {
                HideFragments();
                return;
            }

            for (int index = 0; index < _fragments.Length; index++)
            {
                Transform part = _fragments[index].transform;
                _velocities[index] += Vector3.down * (15f * seconds);
                part.position += _velocities[index] * seconds;
                part.Rotate(_turns[index] * seconds, Space.Self);
                part.localScale *= Mathf.Exp(-seconds * 1.4f);
            }
        }

        public void Clear()
        {
            _age = FragmentLifetime;
            HideFragments();
            _flash.Clear();
            _dust.Clear();
        }

        private void HideFragments()
        {
            foreach (MeshRenderer fragment in _fragments)
            {
                fragment.gameObject.SetActive(false);
            }
        }
    }
}
