namespace Baristack.Core.Levels
{
    /// <summary>Stable byte ids for drinks (0 = empty). Order matches <c>DrinkCatalog</c>.</summary>
    public static class DrinkIds
    {
        public const byte Empty = 0;
        public const byte Coffee = 1;
        public const byte Matcha = 2;
        public const byte Strawberry = 3;
        public const byte Taro = 4;
        public const byte Mango = 5;
        public const byte Blueberry = 6;
        public const byte Mint = 7;
        public const byte LemonTea = 8;

        /// <summary>Maps a catalog id string to a byte, or 0 if unknown.</summary>
        public static byte FromString(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Empty;
            }

            switch (id)
            {
                case "coffee": return Coffee;
                case "matcha": return Matcha;
                case "strawberry": return Strawberry;
                case "taro": return Taro;
                case "mango": return Mango;
                case "blueberry": return Blueberry;
                case "mint": return Mint;
                case "lemontea": return LemonTea;
                default: return Empty;
            }
        }

        /// <summary>Returns the stable JSON id for a known drink byte.</summary>
        public static string GetId(byte id)
        {
            switch (id)
            {
                case Coffee: return "coffee";
                case Matcha: return "matcha";
                case Strawberry: return "strawberry";
                case Taro: return "taro";
                case Mango: return "mango";
                case Blueberry: return "blueberry";
                case Mint: return "mint";
                case LemonTea: return "lemontea";
                default: throw new System.ArgumentOutOfRangeException(nameof(id), "Unknown drink byte.");
            }
        }

        /// <summary>True when <paramref name="id"/> is a known non-empty drink string.</summary>
        public static bool IsKnownId(string id)
        {
            return FromString(id) != Empty;
        }
    }
}
