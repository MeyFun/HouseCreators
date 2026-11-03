namespace HouseCreators
{
    // Рецепт верстака: две детали (по itemId, порядок не важен) → готовый предмет.
    // Результат — заранее созданный в сцене скрытый Pickup; при крафте он включается и попадает в инвентарь.
    [System.Serializable]
    public class Recipe
    {
        public string first;
        public string second;
        public Pickup result;
        [System.NonSerialized] public bool crafted;   // каждый рецепт даёт свой предмет один раз

        public bool Matches(string a, string b) => a == first && b == second || a == second && b == first;
    }
}
