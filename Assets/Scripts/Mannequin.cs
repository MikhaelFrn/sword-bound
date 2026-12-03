using UnityEngine;

public class Mannequin : MonoBehaviour, IDegats
{
    public void RecevoirDegats(float degats, Vector3 origine)
    {
        Debug.Log("Touché : " + degats);
    }
}