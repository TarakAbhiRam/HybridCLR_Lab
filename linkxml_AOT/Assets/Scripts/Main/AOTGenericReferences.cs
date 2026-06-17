using System.Collections.Generic;
using UnityEngine;

public class AOTGenericReferences
{
    public static void UseGenericTypes()
    {
        List<Vector3> list = new List<Vector3>
        {
            Vector3.zero,
            Vector3.one,
            Vector3.right
        };

        for (int i = 0; i < list.Count; i++)
        {
            Vector3 item = list[i];
            Debug.Log(item);
        }
    }
}
