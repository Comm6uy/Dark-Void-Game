using UnityEngine;

/// <summary>Зона, в которой может появиться ключ от выхода.</summary>
public class KeySpawnZone : SpawnZone
{
    protected override Color GizmoColor => new Color(1f, 0.9f, 0.25f, 0.9f);
}
