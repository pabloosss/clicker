using UnityEngine;

namespace Potato
{
    [CreateAssetMenu(menuName = "Potato Empire/Products")]
    public sealed class Products : ScriptableObject
    {
        public Product[] items;
    }
}
