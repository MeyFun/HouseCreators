using UnityEngine;

namespace HouseCreators
{
    // Звуки игрока: шаги (чаще при беге, реже и тише в приседе), прыжок, приземление
    // (громче при падении с высоты) и отдышка, когда выносливость на исходе.
    // Громкость — GameAudio.Sfx, общая — через AudioListener.
    [RequireComponent(typeof(TinyPlayerController))]
    public class PlayerSounds : MonoBehaviour
    {
        public AudioClip[] steps;
        public AudioClip jump;
        public AudioClip land;
        public AudioClip breath;

        [Header("Отдышка: слышна ниже этой доли выносливости, громче к нулю")]
        [Range(0f, 1f)] public float breathStart = 0.4f;
        public float breathVolume = 0.4f;

        [Header("Шаги, интервал в секундах")]
        public float walkInterval = 0.48f;
        public float runInterval = 0.32f;
        public float crouchInterval = 0.65f;

        TinyPlayerController controller;
        PlayerStamina stamina;
        AudioSource source;
        AudioSource breathSource;
        float stepTimer;
        int lastStep = -1;

        void Awake()
        {
            controller = GetComponent<TinyPlayerController>();
            stamina = GetComponent<PlayerStamina>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            controller.Jumped += () => Play(jump, 0.6f);
            controller.Landed += OnLanded;

            // Отдышка играет по кругу всё время, меняется только громкость
            breathSource = gameObject.AddComponent<AudioSource>();
            breathSource.clip = breath;
            breathSource.loop = true;
            breathSource.volume = 0f;
            breathSource.spatialBlend = 0f;
            if (breath != null) breathSource.Play();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                breathSource.Pause();
                return;
            }
            breathSource.UnPause();
            UpdateBreath();
            var state = controller.State;
            bool moving = state == PlayerState.Walk || state == PlayerState.Running ||
                          state == PlayerState.Crouch && controller.IsMoving;
            if (!moving)
            {
                stepTimer = 0f;   // первый шаг после остановки звучит сразу
                return;
            }

            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f) return;
            float interval = state == PlayerState.Running ? runInterval : state == PlayerState.Crouch ? crouchInterval : walkInterval;
            stepTimer = interval;
            Play(NextStep(), state == PlayerState.Crouch ? 0.25f : state == PlayerState.Running ? 0.55f : 0.4f);
        }

        // Без сил дышит в полную громкость, пока запас не восстановится; ниже breathStart — постепенно громче
        void UpdateBreath()
        {
            float level = stamina == null ? 0f : stamina.Exhausted ? 1f : Mathf.InverseLerp(breathStart, 0.1f, stamina.Ratio);
            float target = level * breathVolume * GameAudio.Sfx;
            breathSource.volume = Mathf.MoveTowards(breathSource.volume, target, Time.deltaTime * 0.8f);
        }

        // Скорость падения 5 м/с — тихо, 20 м/с и больше — громко
        void OnLanded(float fallSpeed) => Play(land, Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(5f, 20f, fallSpeed)));

        // Случайный шаг, но не тот же, что прошлый
        AudioClip NextStep()
        {
            if (steps == null || steps.Length == 0) return null;
            int i = Random.Range(0, steps.Length);
            if (steps.Length > 1 && i == lastStep) i = (i + 1) % steps.Length;
            lastStep = i;
            return steps[i];
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clip, volume * GameAudio.Sfx);
        }
    }
}
