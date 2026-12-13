using UnityEngine;

/// <summary>Зона, в которой может появиться записка (только в комнатах).</summary>
public class NoteSpawnZone : SpawnZone
{
    protected override Color GizmoColor => new Color(0.4f, 0.85f, 1f, 0.85f);
}
