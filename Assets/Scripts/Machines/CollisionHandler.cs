using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

public class CollisionHandler : SerializedMonoBehaviour
{
    [Title("Collision Filter")]
    [OdinSerialize]
    [ValueDropdown(nameof(GetAllowedTargetTypes))]
    private Type _targetType;
    
    public event Action<Component> OnTargetEnter;
    public event Action<Component> OnTargetExit;
    
    private void OnTriggerEnter(Collider other)
    {
        if (_targetType == null) return;
        if (other.TryGetComponent(_targetType, out var matchedComponent)) OnTargetEnter?.Invoke(matchedComponent);
    }

    private void OnTriggerExit(Collider other)
    {
        if (_targetType == null) return;
        if (other.TryGetComponent(_targetType, out var matchedComponent)) OnTargetExit?.Invoke(matchedComponent);
    }
    
    private IEnumerable<ValueDropdownItem<Type>> GetAllowedTargetTypes()
    {
        return AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(assembly =>
            {
                try { return assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e)
                { return e.Types.Where(t => t != null); }
            })
            .Where(type =>
                type != null &&
                typeof(Component).IsAssignableFrom(type) &&
                !type.IsAbstract &&
                !type.IsGenericType)
            .Select(type => new ValueDropdownItem<Type>(type.Name, type));
    }
}