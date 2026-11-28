using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Магазин-заглушка (ЛР4, этап 4*). Игра премиум: здесь только DLC и косметика, «силы» за деньги нет.
    // Цена в рублях берётся из balance.csv (лист «Магазин» таблицы). «Купить» — без настоящей оплаты:
    // покупка просто запоминается (PlayerPrefs). Купленная косметика видна в игре: подсветка капсулы, листок задач.
    public class ShopMenu : MonoBehaviour
    {
        [System.Serializable]
        public class Item
        {
            public string id;
            public string priceKey;
            public float defaultPrice;
            public Text price;
            public Button buy;
            public Text buyLabel;
        }

        public Item[] items;
        public Text note;

        public static bool Owned(string id) => PlayerPrefs.GetInt("shop_" + id, 0) == 1;

        void OnEnable()
        {
            BalanceConfig.Reload();
            if (note != null) note.text = "Заглушка: настоящей оплаты нет, покупка только запоминается";
            Refresh();
        }

        void Refresh()
        {
            foreach (var item in items)
            {
                float rub = BalanceConfig.Get(item.priceKey, item.defaultPrice);
                bool owned = Owned(item.id);
                item.price.text = $"{rub:0} ₽";
                item.buyLabel.text = owned ? "КУПЛЕНО" : "КУПИТЬ";
                item.buy.interactable = !owned;
            }
        }

        public void Buy(int index)
        {
            var item = items[index];
            PlayerPrefs.SetInt("shop_" + item.id, 1);
            PlayerPrefs.Save();
            PlayStats.Log($"Купил в магазине «{ItemTitle(item.id)}» (заглушка, без оплаты)");
            if (note != null)
                note.text = $"Куплено (заглушка, списано 0 ₽ вместо {BalanceConfig.Get(item.priceKey, item.defaultPrice):0} ₽)";
            Refresh();
        }

        static string ItemTitle(string id) => id switch
        {
            "dlc_kitchen" => "DLC «Кухня»",
            "blueprint" => "Листок задач «Чертёж»",
            "neon" => "Подсветка капсулы «Неон»",
            "ost" => "Саундтрек",
            _ => id,
        };

        // Для плейтестов: вернуть магазин в исходное состояние
        public void ResetPurchases()
        {
            foreach (var item in items) PlayerPrefs.DeleteKey("shop_" + item.id);
            PlayerPrefs.Save();
            if (note != null) note.text = "Покупки сброшены";
            Refresh();
        }
    }
}
