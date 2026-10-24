using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    public int NeedSceneID;
    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("people") || other.CompareTag("alien"))
        {
            SceneManager.LoadScene(NeedSceneID);
        }
    }
}
