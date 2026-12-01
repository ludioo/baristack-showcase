using UnityEngine;

namespace Baristack.Game.Content
{
    /// <summary>ScriptableObject listing the 8 v1 drinks.</summary>
    [CreateAssetMenu(menuName = "Baristack/Drink Catalog", fileName = "DrinkCatalog")]
    public sealed class DrinkCatalog : ScriptableObject
    {
        [SerializeField] private DrinkInfo[] _drinks = System.Array.Empty<DrinkInfo>();

        /// <summary>Ordered drinks (index 0 → byte id 1).</summary>
        public DrinkInfo[] Drinks => _drinks;

        /// <summary>Looks up by string id.</summary>
        public DrinkInfo FindById(string id)
        {
            if (_drinks == null)
            {
                return null;
            }

            for (var i = 0; i < _drinks.Length; i++)
            {
                if (_drinks[i] != null && _drinks[i].id == id)
                {
                    return _drinks[i];
                }
            }

            return null;
        }

        /// <summary>Looks up by Core byte id (1-based; 0 = empty → null).</summary>
        public DrinkInfo FindByByteId(byte id)
        {
            if (id == 0 || _drinks == null)
            {
                return null;
            }

            var index = id - 1;
            if (index < 0 || index >= _drinks.Length)
            {
                return null;
            }

            return _drinks[index];
        }
    }
}
