using System.Collections.Generic;
using UnityEngine;

public class AsteroidGenerator : MonoBehaviour
{
    [SerializeField] private List<GameObject> asteroids;
    [SerializeField] private int asteroidsCount;
    [SerializeField] private float innerCircle;
    [SerializeField] private float outerCircle;
    [SerializeField] private float maxZ;

    [ContextMenu("Generate Asteroids")]
    private void GenerateAsteroids()
    {
        for (int i = 0; i < asteroidsCount; i++)
        {
            var tempObject = Instantiate(asteroids[Random.Range(0, asteroids.Count)], transform);
            var radius = Random.Range(innerCircle, outerCircle);
            var angle = Random.Range(0, 2 * Mathf.PI);
            tempObject.transform.position = new Vector3(radius * Mathf.Sin(angle), radius * Mathf.Cos(angle),
                Random.Range(0, maxZ));
        }
    }

    [ContextMenu("Clear All Asteroids")]
    void ClearAllAsteroids()
    {
        foreach (var obj in transform.GetComponentsInChildren<Transform>())
        {
            if (obj == transform)
                continue;
            DestroyImmediate(obj.gameObject);
        }
    }
}