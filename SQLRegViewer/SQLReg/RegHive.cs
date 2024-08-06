using System.Collections.Generic;

namespace SQLReg;

public class SubKey
{
	public string Property;
	public string SubPath; // like SourceList\xxx

	public SubKey(string sub, string prop)
	{
		SubPath = sub;
		Property = prop;
	}
}

public class LoadRegHive
{
	private static readonly object Object = new();
	public string Key;
	public SubKey Sk;

	public LoadRegHive(string s, SubKey subk)
	{
		Key = s;
		Sk = subk;
	}

	public void Load()
	{
		Controller.UpdateProgress("Loading:" + Key, true);
		var reghive = new RegHive(Key, Sk);
		AddHives(Key, reghive);

		Controller.UpdateProgress("Completed:" + Key + " Total " + reghive.RegKeys.Count + " subkeys", true);
	}

	public static void AddHives(string key, RegHive rh)
	{
		lock (Object)
		{
			Controller.RegHives.Add(key, rh);
		}
	}
}

public class RegHive
{
	public string HivePath; //Registry key path, like HKEY_CLASSES_ROOT\Installer\Dependencies

	//propertyMap is to save the packagename for installer related registry keys.
	//they have  file name like xxx.msi or xxx.msp etc. 
	//this is to help filter rows
	public Dictionary<string, List<string>> PropertyMap = new(); //

	public List<RegKey> RegKeys = new();
	public SubKey Sbkey;
	public HashSet<string> SubKeys;

	public RegHive(string regPath, SubKey sk = null)
	{
		HivePath = regPath;
		if (null != sk) Sbkey = sk;
		SubKeys = RegHelper.GetSubKeys(regPath);
		var cnt = 0;
		foreach (var sub in SubKeys)
		{
			var fullpath = HivePath + "\\" + sub;

			if (cnt % 500 == 0)
			{
				Controller.UpdateProgress("Reading (" + cnt + ") " + fullpath);
				//If closing
				if (Controller.ShouldAbort) return;
			}

			cnt++;

			var rk = new RegKey(fullpath, "");
			RegKeys.Add(rk);

			if (sk != null)
			{
				var fullpath2 = fullpath + "\\" + sk.SubPath;
				var result = RegHelper.GetValueForProperty(fullpath2, sk.Property);
				if (!string.IsNullOrEmpty(result))
				{
					if (PropertyMap.ContainsKey(result))
						PropertyMap[result].Add(fullpath);
					else PropertyMap.Add(result, new List<string> { fullpath });
				}
			} //if sk not null
		}
	} //ctor
}