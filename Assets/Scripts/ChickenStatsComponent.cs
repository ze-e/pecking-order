using UnityEngine;

[DisallowMultipleComponent]
public class ChickenStatsComponent : MonoBehaviour
{
    [Header("Breed")]
    [SerializeField] private ChickenBreedSO breed;

    [Header("Base Stats (set per chicken instance)")]
    [SerializeField] private ChickenStats baseStats;

    public ChickenStats RuntimeStats { get; private set; }
    public ChickenBreedSO Breed => breed;

    private void Awake()
    {
        RecomputeRuntimeStats();
    }

    public void RecomputeRuntimeStats()
    {
        var s = baseStats;
        ApplyBreed(ref s, breed);
        RuntimeStats = s;
    }

    private static void ApplyBreed(ref ChickenStats stats, ChickenBreedSO b)
    {
        if (b == null) return;

        stats.breed = b.breedId;

        stats.happiness += b.happiness;
        stats.health += b.health;
        stats.speed += b.speed;
        stats.eggLayingRate += b.eggLayingRate;
        stats.flightAbility += b.flightAbility;
        stats.flitiness += b.flitiness;
        stats.aggression += b.aggression;
        stats.weight += b.weight;
        stats.hunger += b.hunger;
        stats.socialability += b.socialability;
        stats.temperament += b.temperament;
    }
}
