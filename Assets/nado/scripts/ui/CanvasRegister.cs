using UnityEngine;

public class CanvasRegister : MonoBehaviour
{
    private void Start()
    {
        RegisterCanvas();
    }

    private void OnEnable()
    {
        RegisterCanvas();
    }

    private void RegisterCanvas()
    {
        if (CoinManager.Instance != null)
        {
            Canvas canvas = GetComponent(typeof(Canvas)) as Canvas;
            if (canvas != null)
            {
                CoinManager.Instance.targetCanvas = canvas;
            }
        }
    }
}