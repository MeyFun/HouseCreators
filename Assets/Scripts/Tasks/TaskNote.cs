using UnityEngine;

namespace HouseCreators
{
    // Листок в клетку у капсулы. Подобрал — открывается меню задач (клавиша «Открыть панель задач», по умолчанию Tab).
    public class TaskNote : Interactable
    {
        public override string GetAction(PlayerInteractor player) => "Поднять";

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
