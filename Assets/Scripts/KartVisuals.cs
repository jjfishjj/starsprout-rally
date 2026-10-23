using UnityEngine;

namespace StarSproutRally
{
    public sealed class KartVisuals : MonoBehaviour
    {
        public KartController Kart;
        public Transform[] Wheels;
        public GameObject ShieldBubble;
        public GameObject[] BoostJets;

        void Update()
        {
            if (!Kart) return;
            float spin = Kart.Speed * 165f * Time.deltaTime;
            if (Wheels != null)
            {
                foreach (Transform wheel in Wheels) if (wheel) wheel.Rotate(Vector3.up, spin, Space.Self);
            }

            if (ShieldBubble)
            {
                ShieldBubble.SetActive(Kart.ShieldActive);
                if (Kart.ShieldActive) ShieldBubble.transform.Rotate(12f * Time.deltaTime, 34f * Time.deltaTime, 8f * Time.deltaTime);
            }

            if (BoostJets != null)
            {
                foreach (GameObject jet in BoostJets)
                {
                    if (!jet) continue;
                    jet.SetActive(Kart.IsBoosting);
                    if (Kart.IsBoosting)
                    {
                        float pulse = 1f + Mathf.Sin(Time.time * 24f) * .22f;
                        jet.transform.localScale = new Vector3(.22f, .22f, .7f * pulse);
                    }
                }
            }
        }
    }
}
