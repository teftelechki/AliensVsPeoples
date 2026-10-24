using UnityEngine;

public class TD : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SetSummoner();
    }

    
    public void SetSummoner()
    {
        GameManager.Instance.chosenClass = "summoner";
    }
}
