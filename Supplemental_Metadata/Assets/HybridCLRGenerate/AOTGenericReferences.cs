using System.Collections.Generic;
public class AOTGenericReferences : UnityEngine.MonoBehaviour
{

	// {{ AOT assemblies
	public static readonly IReadOnlyList<string> PatchedAOTAssemblyList = new List<string>
	{
		"mscorlib.dll",
	};
	// }}

	// {{ constraint implement type
	// }} 

	// {{ AOT generic types
	// System.Action<NeverListedStruct>
	// System.Collections.Generic.ArraySortHelper<NeverListedStruct>
	// System.Collections.Generic.Comparer<NeverListedStruct>
	// System.Collections.Generic.ICollection<NeverListedStruct>
	// System.Collections.Generic.IComparer<NeverListedStruct>
	// System.Collections.Generic.IEnumerable<NeverListedStruct>
	// System.Collections.Generic.IEnumerator<NeverListedStruct>
	// System.Collections.Generic.IList<NeverListedStruct>
	// System.Collections.Generic.List.Enumerator<NeverListedStruct>
	// System.Collections.Generic.List<NeverListedStruct>
	// System.Collections.Generic.ObjectComparer<NeverListedStruct>
	// System.Collections.ObjectModel.ReadOnlyCollection<NeverListedStruct>
	// System.Comparison<NeverListedStruct>
	// System.Predicate<NeverListedStruct>
	// }}

	public void RefMethods()
	{
	}
}