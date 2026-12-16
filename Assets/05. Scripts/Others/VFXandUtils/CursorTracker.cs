using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CursorTracker : MonoBehaviour
{
    [SerializeField] Vector2 offset;

    private void Start()
    {
        // 커서가 보이지 않도록 설정
        Cursor.visible = false;
    }
    private void Update()
    {
        transform.position = Camera.main.ScreenToWorldPoint(Input.mousePosition) + (Vector3)offset;
        transform.position = new Vector3(transform.position.x, transform.position.y, 0f);
    }
}
