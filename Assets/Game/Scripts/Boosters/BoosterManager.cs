using System.Collections;
using UnityEngine;

/// <summary>
/// На старте уровня списывает по одной сессии каждого купленного бустера.
/// Висит на GameManager в сцене Game.
/// </summary>
public class BoosterManager : MonoBehaviour
{
    [SerializeField] private bool activateOnLevelStart = true;

    private IEnumerator Start()
    {
        if (!activateOnLevelStart) yield break;

        // Даём GameManager.Start() сначала проинициализировать время и кошелёк.
        yield return null;
        BoosterShop.ActivatePurchasedForLevel();
    }
}
