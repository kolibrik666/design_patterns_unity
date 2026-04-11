using UnityEngine;

namespace Flyweight
{
    public interface IFlyweight
    {
        public FlyweightSettings Settings { get; set; }

        public GameObject gameObject { get; } 
    }
}