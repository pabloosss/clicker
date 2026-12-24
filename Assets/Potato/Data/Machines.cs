using UnityEngine;

namespace Potato
{
    [CreateAssetMenu(menuName = "Potato Empire/Machines")]
    public sealed class Machines : ScriptableObject
    {
        public Machine[] items;
    }
}
