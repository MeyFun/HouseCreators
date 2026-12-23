using UnityEngine;

namespace HouseCreators
{
    // Листок в клетку у капсулы. Подобрал — открывается меню задач (клавиша «Открыть панель задач», по умолчанию Tab).
    // Пока листок не подняли, он мерцает (свет над ним и подсветка бумаги), а внизу экрана
    // время от времени появляется подсказка — новичок должен сначала взять его.
    public class TaskNote : Interactable
    {
        public Light glow;
        public float hintInterval = 12f;

        PlayerInteractor player;
        Material paper;
        float baseIntensity, nextHint = 2f;

        public override string GetAction(PlayerInteractor player) => "Поднять";

        void Start()
        {
            player = FindFirstObjectByType<PlayerInteractor>();
            paper = GetComponent<Renderer>().material;
            paper.EnableKeyword("_EMISSION");
            if (glow != null) baseIntensity = glow.intensity;
        }

        void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            paper.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.4f) * (0.15f + 0.5f * pulse));
            if (glow != null) glow.intensity = baseIntensity * (0.5f + 0.5f * pulse);

            if (CinematicDirector.Playing) return;   // во вступлении и финале подсказки не показываем
            var machine = FindFirstObjectByType<CapsuleMachine>();
            if (machine != null && machine.IsBusy) return;   // капсула уже запущена — игра подходит к финалу
            if (player == null || Time.timeSinceLevelLoad < nextHint) return;
            nextHint = Time.timeSinceLevelLoad + hintInterval;
            player.ShowMessage("Сначала подними листок с задачами у капсулы —\nна нём написано, что делать", 4f);
        }

        public override void Interact(PlayerInteractor player)
        {
            var journal = player.GetComponent<TaskJournal>();
            if (journal == null) return;
            journal.Unlock();
            PlayStats.Log("Подобрал листок с задачами");
            player.ShowMessage($"Листок с задачами.\nОткрыть: [{GameInput.KeyName(GameAction.Tasks)}]", 3f);
            Destroy(gameObject);
        }
    }
}
