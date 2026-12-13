using UnityEngine;

/// <summary>Зона, в которой может появиться сундук (только в комнатах).</summary>
public class ChestSpawnPoint : SpawnZone
{
    protected override Color GizmoColor => new Color(1f, 0.85f, 0.2f, 0.75f);
}
