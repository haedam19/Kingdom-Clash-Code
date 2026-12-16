using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillGuideWnd : MonoBehaviour
{
    [SerializeField] GameObject guidePanel;
    [SerializeField] GameObject closePanel;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.X))
             StartCoroutine(Closing());
    }

    IEnumerator Closing()
    {
        guidePanel.SetActive(false);

        Transform t = closePanel.GetComponent<Transform>();
        Vector3 startPos = t.position;
        Vector3 endPos = new Vector3(0f, t.position.y, t.position.z);

        // 0.75초에 걸쳐 closePanel을 startPos->endPos로 이동
        float duration = 0.35f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            closePanel.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        closePanel.transform.position = endPos;

        yield return new WaitForSeconds(5f);

        // 0.75초에 걸쳐 closePanel을 endPos->startPos로 이동
        elapsed = 0f;
        while (elapsed < duration)
        {
            closePanel.transform.position = Vector3.Lerp(endPos, startPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        closePanel.transform.position = startPos;

        Destroy(gameObject);
    }
}
