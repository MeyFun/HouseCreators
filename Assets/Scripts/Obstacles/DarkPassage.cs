using UnityEngine;

namespace HouseCreators
{
    // Тёмный проход (щель приоткрытого шкафа): без света не пускает — невидимая преграда и подсказка.
    // Свет — фонарик в руке или положенный внутри (FlashlightSpot). Остался внутри без света — споткнулся в темноте:
    // игрок на старте (как с мышеловкой). Проверки — по положению игрока, а не по триггерам.
    public class DarkPassage : Interactable
    {
        public string toolId = "flashlight";
        public Collider blocker;           // невидимая стенка в проходе
        public Bounds interior;            // тёмная внутренность, где без света нельзя
        public Renderer darkness;          // чёрная заслонка в щели: без фонарика внутри ничего не видно
        public FlashlightSpot spot;        // фонарик, положенный внутри, тоже даёт свет
        public float warnDistance = 4f;

        PlayerInteractor player;
        TinyPlayerController controller;
        float nextWarn;

        void Start()
        {
            player = FindFirstObjectByType<PlayerInteractor>();
            if (player != null) controller = player.GetComponent<TinyPlayerController>();
        }

        void Update()
        {
            if (player == null || blocker == null) return;
            bool lit = player.Inventory != null && player.Inventory.HeldId == toolId || spot != null && spot.Lit;
            if (!lit && controller != null && interior.Contains(player.transform.position + Vector3.up * 0.5f))
            {
                controller.Respawn("dark");
                player.ShowMessage("Без света ты споткнулся и ударился", 3f);
                return;
            }
            blocker.enabled = !lit;
            if (darkness != null) darkness.enabled = !lit;
            if (!lit && Time.time > nextWarn && blocker.bounds.SqrDistance(player.transform.position + Vector3.up) < warnDistance * warnDistance)
            {
                player.ShowMessage("Внутри ничего не видно — нужен фонарик", 2f);
                GameEvents.Raise("dark_blocked");   // журнал задач: «Найти фонарик»
                nextWarn = Time.time + 3f;
            }
        }

        public override string GetAction(PlayerInteractor p) => "";
        public override string GetStatus(PlayerInteractor p) => "Темно — без фонарика не зайти";
        public override void Interact(PlayerInteractor p) { }
    }
}
