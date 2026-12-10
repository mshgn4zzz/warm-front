using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class HangarTurntable : MonoBehaviour
    {
        private void Update()
        {
            float time = Time.unscaledTime;
            transform.rotation = Quaternion.Euler(19f, Mathf.Sin(time * 0.9f) * 43f + 158f, -12f);
            transform.localPosition = new Vector3(0f, -3.05f + Mathf.Sin(time * 1.8f) * 0.11f, 2.7f);
        }
    }
}
