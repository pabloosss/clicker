using UnityEngine;

namespace Potato
{
    public sealed class PotatoImpact : MonoBehaviour
    {
        public Foley sound;
        void OnCollisionEnter(Collision hit) => sound?.Impact(hit.relativeVelocity.magnitude);
    }
}
