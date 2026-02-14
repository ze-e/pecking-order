using UnityEngine;

[CreateAssetMenu(menuName = "Pecking Order/Chicken Breed", fileName = "ChickenBreed_")]
public class ChickenBreedSO : ScriptableObject
{
    [Header("Identity")]
    public int breedId;
    public string breedName;
    public string description;
    public Color color = Color.indianRed;

    [Header("Additive Stat Modifiers (applied to base stats)")]
    public int happiness;
    public int health;
    public int speed;
    public int eggLayingRate;
    public int flightAbility;
    public int flitiness;
    public int aggression;
    public int weight;
    public int hunger;
    public int socialability;
    public int temperament;
}
