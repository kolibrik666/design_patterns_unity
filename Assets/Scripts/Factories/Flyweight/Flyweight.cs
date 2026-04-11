using UnityEngine;

namespace Flyweight
{
    public abstract class Flyweight : MonoBehaviour {
        [SerializeField] private FlyweightSettings _settings;
        public FlyweightSettings Settings => _settings;
    }
}