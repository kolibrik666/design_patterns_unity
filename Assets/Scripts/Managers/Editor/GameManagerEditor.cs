using UnityEditor;
using UnityEngine;

using Flyweight;

namespace Managers.Editor
{
    [CustomEditor(typeof(GameManager))]
    public class GameManagerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI() {
            GameManager gameManager = (GameManager) target;
            
            DrawDefaultInspector();
            
            if (GUILayout.Button("Add Money")) {
                gameManager.AddMoney(10000);
            }
            
            if (GUILayout.Button("Add Products")) {
                InventoryManager.Instance.AddProduct(InventoryManager.Instance.GameData.ProductsData[0], 10);
            }

            if (GUILayout.Button("Delete Inactive Product Flyweights (Scene)")) {
                int deletedObjects = FlyweightFactory.DestroyInactiveProductFlyweightsFromScene();
                Debug.Log($"[GameManagerEditor] Deleted {deletedObjects} inactive ProductFlyweight object(s) from scene.");
            }
            
        }
    }
}
