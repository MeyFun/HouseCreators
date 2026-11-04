using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseCreators
{
    // Отклик кнопки меню: при наведении чуть увеличивается, при нажатии сжимается и щёлкает.
    // Работает и на паузе (время игры стоит), поэтому анимация на unscaledDeltaTime.
    [RequireComponent(typeof(Button))]
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.05f;
        public float pressScale = 0.96f;
        public float speed = 12f;
        public AudioClip click;

        // Один источник на все кнопки. Переживает смену сцены, чтобы щелчок «Играть» не обрывался,
        // и не глохнет на паузе (ignoreListenerPause).
        static AudioSource clickSource;

        Button button;
        bool hover, pressed;

        void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(PlayClick);
        }

        void PlayClick()
        {
            if (click == null) return;
            if (clickSource == null)
            {
                var go = new GameObject("UI Click");
                DontDestroyOnLoad(go);
                clickSource = go.AddComponent<AudioSource>();
                clickSource.playOnAwake = false;
                clickSource.spatialBlend = 0f;
                clickSource.ignoreListenerPause = true;
            }
            clickSource.PlayOneShot(click, GameAudio.Sfx);
        }

        void OnDisable()
        {
            hover = pressed = false;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float target = !button.interactable ? 1f : pressed ? pressScale : hover ? hoverScale : 1f;
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) => hover = pressed = false;
        public void OnPointerDown(PointerEventData e) => pressed = true;
        public void OnPointerUp(PointerEventData e) => pressed = false;
    }
}
