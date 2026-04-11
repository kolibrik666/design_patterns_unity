using Persistence;
using UnityEditor;
using UnityEngine;

namespace Systems.Persistence.Editor {
    [CustomEditor(typeof(PersistenceManager))]
    public class SaveManagerEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            PersistenceManager saveLoadSystem = (PersistenceManager) target;
            string gameName = saveLoadSystem.GameStateData.Name;
            
            DrawDefaultInspector();
            
            if (GUILayout.Button("New Game")) {
                saveLoadSystem.NewGame();
            }

            if (GUILayout.Button("Save Game")) {
                saveLoadSystem.SaveGame();
            }

            if (GUILayout.Button("Load Game")) {
                saveLoadSystem.LoadGame(gameName);
            }

            if (GUILayout.Button("Delete Game")) {
                saveLoadSystem.DeleteGame(gameName);
            }
        }
    }
}