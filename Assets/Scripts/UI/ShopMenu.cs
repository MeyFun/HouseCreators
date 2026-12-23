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
            if (Owned("ost")) Soundtrack.Install();   // папку SoundTracks удалили вручную — вернуть
            Refresh();
        }

        void Refresh()
        {
            foreach (var item in items)
            {
                float rub = BalanceConfig.Get(item.priceKey, item.defaultPrice);
                bool owned = Owned(item.id), soon = ComingSoon(item.id);
                item.price.text = $"{rub:0} ₽";
                if (item.id == DlcManager.KitchenId)
                {
                    // DLC: если куплен, но папки DLC_Kitchen нет — кнопка предлагает повторить установку
                    bool content = DlcManager.HasContent;
                    item.buyLabel.text = owned ? (content ? "КУПЛЕНО" : "УСТАНОВИТЬ") : "КУПИТЬ";
                    item.buy.interactable = !owned || !content;
                }
                else
                {
                    item.buyLabel.text = soon ? "СКОРО" : owned ? "КУПЛЕНО" : "КУПИТЬ";
                    item.buy.interactable = !owned && !soon;
                }
            }
        }

        public void Buy(int index)
        {
            var item = items[index];
            if (ComingSoon(item.id)) return;
            PlayerPrefs.SetInt("shop_" + item.id, 1);
            PlayerPrefs.Save();
            PlayStats.Log($"Купил в магазине «{ItemTitle(item.id)}» (заглушка, без оплаты)");
            string extra = "";
            if (item.id == "ost") extra = Soundtrack.Install() ? "\nМузыка и звуки — в папке SoundTracks рядом с игрой" : "\nНе удалось создать папку SoundTracks";
            if (item.id == DlcManager.KitchenId)
            {
                DlcManager.Invalidate();
                bool installed = DlcManager.InstallFromStreaming();   // копирует StreamingAssets/DLC_Kitchen в корень игры
                DlcConnector.RefreshAll();
                RefreshContinue();
                extra = installed
                    ? "\nDLC установлен: папка DLC_Kitchen рядом с игрой. Лестница вниз открыта."
                    : "\nПапка DLC_Kitchen не найдена: положите её рядом с игрой (или в StreamingAssets/DLC_Kitchen).";
            }
            if (note != null)
                note.text = $"Куплено (заглушка, списано 0 ₽ вместо {BalanceConfig.Get(item.priceKey, item.defaultPrice):0} ₽){extra}";
            Refresh();
        }

        // Заглушка «скоро» для будущих товаров; DLC «Кухня» уже продаётся
        static bool ComingSoon(string id) => false;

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
            Soundtrack.Remove();   // листок и неон возвращаются сами: покупки проверяются при загрузке уровня
            DlcManager.Invalidate();   // папка DLC_Kitchen не удаляется, но лестница снова закрывается
            DlcConnector.RefreshAll();
            // Если мир был сохранён с DLC, «Продолжить» блокируется: игрок в гостиной за калиткой
            bool blocked = SaveSystem.HasSave && SaveSystem.SaveRequiresDlc && !DlcManager.IsActive;
            RefreshContinue();
            PlayStats.Log("Сбросил покупки в магазине");
            if (note != null) note.text = blocked
                ? "Покупки сброшены — лестница в DLC снова закрыта.\nСохранение с DLC нельзя продолжить, пока DLC не куплен снова"
                : "Покупки сброшены — лестница в DLC снова закрыта";
            Refresh();
        }

        static void RefreshContinue()
        {
            var menu = FindFirstObjectByType<MenuController>();
            if (menu != null) menu.RefreshContinueButton();
        }
    }
}
