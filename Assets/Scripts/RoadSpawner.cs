using UnityEngine;

public class RoadSpawner : MonoBehaviour
{
    public float spacing = 5;

    private void OnValidate()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            var road = transform.GetChild(i);
            var vector3 = road.position;
            vector3.x = (i - 1) * spacing;
            road.position = vector3;
        }
    }
}