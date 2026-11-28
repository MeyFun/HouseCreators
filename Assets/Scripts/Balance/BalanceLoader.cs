using UnityEngine;

namespace HouseCreators
{
    // При запуске уровня раздаёт числа из balance.csv (лист «Входные» таблицы ЛР4) компонентам игры:
    // игрок, выносливость, жвачка, самолётик, крыса. Поменял число в таблице, выгрузил CSV —
    // игра изменилась без правки кода. Висит на игроке.
    public class BalanceLoader : MonoBehaviour
    {
        public int Applied { get; private set; }

        void Start()
        {
            BalanceConfig.Reload();
            if (BalanceConfig.Count == 0)
            {
                Debug.LogWarning("[Balance] Нет balance.csv — остаются числа из кода: " + BalanceConfig.FilePath);
                return;
            }

            var player = GetComponent<TinyPlayerController>();
            if (player != null)
            {
                player.walkSpeed = Value("walk", player.walkSpeed);
                player.runSpeed = Value("run", player.runSpeed);
                player.crouchSpeed = Value("crouch", player.crouchSpeed);
                player.jumpHeight = Value("jump", player.jumpHeight);
                player.climbSpeed = Value("climb", player.climbSpeed);
                player.climbDrain = Value("climbDrain", player.climbDrain);
                player.hangDrain = Value("hangDrain", player.hangDrain);
            }

            var stamina = GetComponent<PlayerStamina>();
            if (stamina != null)
            {
                stamina.SetMax(Value("stMax", stamina.max));
                stamina.runDrain = Value("runDrain", stamina.runDrain);
                stamina.regen = Value("regen", stamina.regen);
            }

            foreach (var gum in FindObjectsByType<Edible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                gum.boostSeconds = Value("gumBoost", gum.boostSeconds);
            // шаблон самолётика спрятан — ищем и среди выключенных
            foreach (var plane in FindObjectsByType<PaperPlane>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                plane.speed = Value("plane", plane.speed);
            foreach (var rat in FindObjectsByType<Rat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                rat.speed = Value("ratSpeed", rat.speed);
                rat.chaseSpeed = Value("ratChase", rat.chaseSpeed);
                rat.sightRadius = Value("ratSight", rat.sightRadius);
                rat.loseRadius = Value("ratLose", rat.loseRadius);
            }
            Debug.Log($"[Balance] balance.csv: {BalanceConfig.Count} параметров, применено {Applied}");
        }

        float Value(string key, float current)
        {
            float v = BalanceConfig.Get(key, current);
            Applied++;
            return v;
        }
    }
}
