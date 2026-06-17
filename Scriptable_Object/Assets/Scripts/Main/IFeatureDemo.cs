using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IFeatureDemo
{
     string GetFeatureName();
     void Run();
     void Cleanup();
}
