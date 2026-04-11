using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GridManager))]
public class GridManagerEditor : UnityEditor.Editor
{
    private bool _isPaintMode;
    private Vector2Int _lastPaintedCell = new Vector2Int(int.MinValue, int.MinValue);

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GridManager gridManager = (GridManager)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Blocked Cells", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Scene paint controls:\nLMB = block cell\nShift + LMB = unblock cell", MessageType.Info);

        GUI.backgroundColor = _isPaintMode ? new Color(0.8f, 0.3f, 0.3f) : Color.white;
        if (GUILayout.Button(_isPaintMode ? "Disable Paint Mode" : "Enable Paint Mode"))
        {
            _isPaintMode = !_isPaintMode;
            _lastPaintedCell = new Vector2Int(int.MinValue, int.MinValue);
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;

        using (new EditorGUI.DisabledScope(gridManager.BlockedCells.Count == 0))
        {
            if (GUILayout.Button("Clear Blocked Cells"))
            {
                Undo.RecordObject(gridManager, "Clear Blocked Cells");
                gridManager.ClearBlockedCells();
                EditorUtility.SetDirty(gridManager);
                SceneView.RepaintAll();
            }
        }
    }

    private void OnSceneGUI()
    {
        if (!_isPaintMode)
        {
            return;
        }

        GridManager gridManager = (GridManager)target;
        Event currentEvent = Event.current;

        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        DrawCursorPreview(gridManager, currentEvent);

        if (currentEvent.type is not (EventType.MouseDown or EventType.MouseDrag))
        {
            return;
        }

        if (currentEvent.button != 0 || currentEvent.alt)
        {
            return;
        }

        if (!TryGetGridPosition(currentEvent.mousePosition, gridManager, out Vector2Int gridPosition))
        {
            return;
        }

        if (!gridManager.IsValidGridPosition(gridPosition))
        {
            return;
        }

        if (currentEvent.type == EventType.MouseDrag && gridPosition == _lastPaintedCell)
        {
            return;
        }

        bool shouldBlock = !currentEvent.shift;

        Undo.RecordObject(gridManager, shouldBlock ? "Block Grid Cell" : "Unblock Grid Cell");
        bool changed = gridManager.SetCellBlocked(gridPosition, shouldBlock);

        if (changed)
        {
            EditorUtility.SetDirty(gridManager);
            SceneView.RepaintAll();
        }

        _lastPaintedCell = gridPosition;
        currentEvent.Use();
    }

    private static bool TryGetGridPosition(Vector2 mousePosition, GridManager gridManager, out Vector2Int gridPosition)
    {
        Ray worldRay = HandleUtility.GUIPointToWorldRay(mousePosition);
        Plane gridPlane = new Plane(Vector3.up, Vector3.zero);

        if (gridPlane.Raycast(worldRay, out float distance))
        {
            Vector3 worldPoint = worldRay.GetPoint(distance);
            gridPosition = gridManager.WorldToGridPosition(worldPoint);
            return true;
        }

        gridPosition = default;
        return false;
    }

    private static void DrawCursorPreview(GridManager gridManager, Event currentEvent)
    {
        if (!TryGetGridPosition(currentEvent.mousePosition, gridManager, out Vector2Int gridPosition))
        {
            return;
        }

        if (!gridManager.IsValidGridPosition(gridPosition))
        {
            return;
        }

        Vector3 cellPosition = gridManager.GridToWorldPosition(gridPosition);
        float cellSize = gridManager.CellSize;

        Vector3[] rectangleVertices =
        {
            cellPosition + new Vector3(0.05f * cellSize, 0.02f, 0.05f * cellSize),
            cellPosition + new Vector3(0.05f * cellSize, 0.02f, 0.95f * cellSize),
            cellPosition + new Vector3(0.95f * cellSize, 0.02f, 0.95f * cellSize),
            cellPosition + new Vector3(0.95f * cellSize, 0.02f, 0.05f * cellSize)
        };

        Color fillColor = currentEvent.shift
            ? new Color(0.15f, 0.8f, 0.15f, 0.35f)
            : new Color(0.85f, 0.2f, 0.2f, 0.35f);

        Handles.DrawSolidRectangleWithOutline(rectangleVertices, fillColor, Color.clear);
    }
}

