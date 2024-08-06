using System;
using System.Collections.Generic;
using System.Linq;

namespace SQLReg;

public class RegKey
{
	private static int _index;

	public bool Done; //if getsubkeys has been called, it is true.

	//whether SQL setup owns this key, can delete it, not share with others, 
	//HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\MSSQLSERVER, MSSQLSERVER is the exclusive SQL Key, SQL owns this root exclusivly
	public bool IsSqlOwned = false;
	public bool IsSqlRoot = false;
	public string Leaf;

	//to satisfy which node is current selected
	public int NodeIndex = 0;
	public Dictionary<string, string[]> Properties;
	public List<RegProperty> RegProperties;
	public HashSet<string> SubKeys = new();

	public RegKey(string key, string cmt, List<RegProperty> lst)
	{
		Index = _index++;
		Path = key;
		AddSubKeys(key);
		Leaf = GetLeaf(key);
		Comment = cmt;
		RegProperties = lst;
		Properties = RegHelper.GetValuesAndDataToDict(key);
	}

	public RegKey(string key, string cmt)
	{
		Index = _index++;
		Path = key;
		Comment = cmt;
		AddSubKeys(key);
		Leaf = GetLeaf(key);
		RegProperties = RegHelper.GetValuesAndData(key);
		Properties = RegHelper.GetValuesAndDataToDict(key);
	}

	public int Index { get; set; }
	public string Path { get; set; }
	public string Comment { get; set; }

	public void AddSubKeys(string path)
	{
		SubKeys = RegHelper.GetSubKeys(path);
		foreach (var sub in SubKeys.ToList()) SubKeys.Add(sub);
	}

	public string GetLeaf(string path)
	{
		var start = path.LastIndexOf("\\", StringComparison.Ordinal);
		var lastNode = path.Substring(start + 1);
		return lastNode;
	}
}

public class RegKeyLite
{
	private static int _index;

	public string Leaf;

	public HashSet<string> SubKeys = new();


	public RegKeyLite(string key)
	{
		Index = _index++;
		Path = key;

		AddSubKeys(key);
		Leaf = GetLeaf(key);
	}

	public int Index { get; set; }
	public string Path { get; set; }

	public void AddSubKeys(string path)
	{
		SubKeys = RegHelper.GetSubKeys(path);
		foreach (var sub in SubKeys.ToList()) SubKeys.Add(sub);
	}

	public string GetLeaf(string path)
	{
		var start = path.LastIndexOf("\\", StringComparison.Ordinal);
		var lastNode = path.Substring(start + 1);
		return lastNode;
	}
}