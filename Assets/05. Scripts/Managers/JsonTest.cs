using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class JsonTest
{
    public int i;
    public float f;
    public bool b;
    public Vector3 v;
    public string s;

    public JsonTest() { }

    public JsonTest(bool b)
    {
        i = 11;
        f = 99.9f;
        v = new Vector3(0, 0, 0);
        s = "hello";
    }
   

    public void Print()
    {
        Debug.Log("i= " + i);
        Debug.Log("f= " + f);
        Debug.Log("b= " + b);
        Debug.Log("v= " + v);
        Debug.Log("s= " + s);
    }
}
