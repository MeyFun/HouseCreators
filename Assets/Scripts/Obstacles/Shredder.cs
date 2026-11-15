using UnityEngine;

namespace HouseCreators
{
    // Мини-шредер на столе в спальне: в него влетают бумажные самолётики.
    // Жужжит и добавляет в корзинку немного бумажной лапши (куча растёт до предела).
    public class Shredder : MonoBehaviour
    {
        public AudioClip shredClip;
        public Transform pile;                 // бумажная лапша в корзине
        public float pileGrowth = 0.25f, pileMax = 1f;

        AudioSource source;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            source.minDistance = 15f;
        }

        public void Shred()
        {
            if (shredClip != null) source.PlayOneShot(shredClip, GameAudio.Sfx);
            if (pile == null) return;
            var s = pile.localScale;
            s.y = Mathf.Min(pileMax, s.y + pileGrowth);
            pile.localScale = s;
        }
    }
}
