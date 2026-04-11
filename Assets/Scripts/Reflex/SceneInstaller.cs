using Reflex.Core;
using UnityEngine;

public class SceneInstaller : MonoBehaviour, IInstaller
{
    [SerializeField] private InputManager _inputManagerInstance;
    [SerializeField] private Player _playerInstance;

    public void InstallBindings(ContainerBuilder containerBuilder)
    {
        containerBuilder.AddSingleton(_inputManagerInstance, typeof(InputManager));
        containerBuilder.AddSingleton(_playerInstance, typeof(Player));
    }
}
