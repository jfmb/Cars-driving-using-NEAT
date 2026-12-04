using UnityEngine;
using UnityEngine.Assertions;

public sealed class GameObjectActivationStarter : FeatureStarter
{
    [SerializeField] private GameObject gameObjectToActivate;

    private void Awake()
    {
        Assert.IsNotNull(gameObjectToActivate, "gameObjectToActivate must be != null");
    }

    public override void StartFeature()
    {
        if (gameObjectToActivate == null)
        {
            Debug.LogError($"[{nameof(GameObjectActivationStarter)}] No GameObject is configured to activate.");
            return;
        }

        gameObjectToActivate.SetActive(true);
    }
}
