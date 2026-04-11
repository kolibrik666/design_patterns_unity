using UnityEngine;

namespace Flyweight
{
    [CreateAssetMenu(fileName = "FlyweightSettings", menuName = "Flyweight/FlyweightSettings")]
    public class FlyweightSettings : ScriptableObject
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] protected SerializableGuid _flyweightID;
        public SerializableGuid FlyweightID => _flyweightID;
        
        public virtual IFlyweight CreateFlyweight()
        {
            var go = Instantiate(_prefab);
            go.SetActive(false);
            go.name = _prefab.name;

            var flyweight = go.GetComponent<IFlyweight>();
            if(flyweight is null)
            {
                Debug.LogError($"{_prefab} does <color=red>NOT</color> contain a script with the IFlyweight interface!");
                return null;
            }

            flyweight.Settings = this;
            return flyweight;
        }

        public virtual void OnGet(IFlyweight flyweight) => flyweight.gameObject.SetActive(true);
        public virtual void OnRelease(IFlyweight flyweight) => flyweight.gameObject.SetActive(false);
        public virtual void OnDestroyPoolObject(IFlyweight flyweight) {
            var unityObject = flyweight as Object;
            if (unityObject != null)
                Destroy(unityObject);
        }

    }
}