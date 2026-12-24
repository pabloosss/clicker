using UnityEngine;

namespace Potato
{
    [CreateAssetMenu(menuName = "Potato Empire/Recipes")]
    public sealed class Recipes : ScriptableObject
    {
        public Recipe[] items;
    }
}
