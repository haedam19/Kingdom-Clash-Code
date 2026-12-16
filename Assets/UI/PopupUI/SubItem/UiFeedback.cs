using TMPro;
using UnityEngine;

public class UiFeedback : MonoBehaviour
{
    [SerializeField] private TMP_Text feedbackText;
    private float feedbackUntil;

    public void Feedback(string message, float duration)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackUntil = Time.unscaledTime + duration;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        feedbackUntil = 0f;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Time.unscaledTime >= feedbackUntil)
        {
            Hide();
        }
    }
}
