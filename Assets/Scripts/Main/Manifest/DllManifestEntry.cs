using System;

[Serializable]
public class DllManifestEntry
{
    public string id;
    public string assembly_name;
    public string url;
    public bool load_once;
    public bool is_shared;
    public string depends_on;
}
