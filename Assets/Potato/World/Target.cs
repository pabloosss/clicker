using UnityEngine;

namespace Potato
{
    public enum Kind { Plot, Station, Shop, Sale, Stock, Bucket, Potato, Cellar }
    public sealed class Target : MonoBehaviour
    {
        public Kind kind;
        public int index;
    }
}
