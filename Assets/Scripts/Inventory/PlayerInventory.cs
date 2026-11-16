using System.Collections.Generic;
using UnityEngine;

namespace HouseCreators
{
    // Инвентарь игрока: стопки одинаковых предметов (не больше 8 видов — по числу секторов радиального меню)
    // и предмет в руках. Предмет в руках остаётся в своей стопке, пока его не отдадут (TakeHeld).
    public class PlayerInventory : MonoBehaviour
    {
        public class Stack
        {
            public string id;
            public string displayName;
            public Sprite icon;
            public readonly List<Pickup> items = new List<Pickup>();
        }

        public const int SlotCount = 8;
        public Transform handAnchor;   // точка перед камерой, где виден предмет в руках

        readonly List<Stack> stacks = new List<Stack>();
        public IReadOnlyList<Stack> Stacks => stacks;
        public Pickup Held { get; private set; }
        public string HeldId => Held != null ? Held.itemId : null;
        public int CollectedTotal { get; private set; }   // сколько предметов подобрано за игру (для достижения)

        // countAsCollected = false — для предметов, вернувшихся из окна крафта или скрафченных (не «найденных»)
        public bool Add(Pickup item, bool countAsCollected = true)
        {
            var stack = stacks.Find(s => s.id == item.itemId);
            if (stack == null)
            {
                if (stacks.Count >= SlotCount) return false;
                stack = new Stack { id = item.itemId, displayName = item.displayName, icon = item.icon };
                stacks.Add(stack);
            }
            stack.items.Add(item);
            Stow(item);
            if (countAsCollected) CollectedTotal++;
            return true;
        }

        // Забрать один предмет из стопки (например, в сетку верстака). Если он был в руках — руки освобождаются.
        public Pickup TakeOne(int index)
        {
            if (index < 0 || index >= stacks.Count) return null;
            var stack = stacks[index];
            if (Held != null && Held.itemId == stack.id) Hold(-1);
            var item = stack.items[stack.items.Count - 1];
            stack.items.RemoveAt(stack.items.Count - 1);
            if (stack.items.Count == 0) stacks.RemoveAt(index);
            item.transform.SetParent(null, true);
            return item;
        }

        // Взять в руки предмет из стопки с номером index (номер сектора меню). Пустой сектор — убрать всё из рук.
        public void Hold(int index)
        {
            if (Held != null) Stow(Held);
            Held = null;
            if (index < 0 || index >= stacks.Count) return;
            Held = stacks[index].items[stacks[index].items.Count - 1];
            ShowInHand(Held);
        }

        // Отдать предмет из рук (например, в отсек). Если такие ещё есть — следующий сразу берётся в руки.
        public Pickup TakeHeld()
        {
            var item = Held;
            if (item == null) return null;
            int index = stacks.FindIndex(s => s.id == item.itemId);
            stacks[index].items.Remove(item);
            item.transform.SetParent(null, true);
            Held = null;

            if (stacks[index].items.Count == 0) stacks.RemoveAt(index);
            else Hold(index);
            return item;
        }

        public int Count(string id)
        {
            var stack = stacks.Find(s => s.id == id);
            return stack != null ? stack.items.Count : 0;
        }

        void Stow(Pickup item)
        {
            item.SetCollidersEnabled(false);
            item.transform.SetParent(transform, false);
            item.gameObject.SetActive(false);
        }

        void ShowInHand(Pickup item)
        {
            item.transform.SetParent(handAnchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.Euler(item.handEuler);
            item.transform.localScale = Vector3.one * item.handScale;
            item.gameObject.SetActive(true);
        }
    }
}
