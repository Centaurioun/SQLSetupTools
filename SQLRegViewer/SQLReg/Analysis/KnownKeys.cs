using System.Collections.Generic;

namespace SQLReg.Analysis;

public class KnownKeys
{
	public static void Add()
	{
		var cnt = 0;
		//add known SQL keys
		//key, can cleanable.
		var allKnownKeys = new Dictionary<string, bool>
		{
			{ @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Microsoft SQL Server", true },
			{ @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server", true },
			{ @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\MSSQLServer", false },
			{ @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\MSSQLServer", false }
		};


		foreach (var kv in allKnownKeys)
			if (RegHelper.IsKeyExist(kv.Key))
				if (!Controller.SqlRegKeys.ContainsKey(kv.Key))
				{
					cnt++;
					Controller.SqlRegKeys.Add(kv.Key,
						new Reason(SourceType.KnownKey, kv.Key, "Known SQL Key", kv.Value));
				}

		//some other app may need this key, so cannot delete it
		//  Controller.sqlRegKeys_Shared.Add(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\MSSQLServer");

		//got those SQL Server related distribute keys
		var rkl = new RegKeyLite(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft");
		foreach (var sub in rkl.SubKeys)
		{
			var s = rkl.Path + "\\" + sub;
			if (sub.StartsWith("Microsoft SQL Server"))
				if (!Controller.SqlRegKeys.ContainsKey(s))
				{
					cnt++;
					Controller.SqlRegKeys.Add(s,
						new Reason(SourceType.KnownKey, s, "Known SQL Key", true)); // 
				}
			//  if (!Controller.sqlRegKeys_Shared.Contains(s)) Controller.sqlRegKeys_Shared.Add(s);
		}

		var rkl2 = new RegKeyLite(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft");
		foreach (var sub in rkl2.SubKeys)
		{
			var s = rkl2.Path + "\\" + sub;
			if (sub.StartsWith("Microsoft SQL Server"))
				// if (Controller.sqlRegKeys_Shared.Contains(s)) Controller.sqlRegKeys_Shared.Add(s);
				if (!Controller.SqlRegKeys.ContainsKey(s))
				{
					cnt++;
					Controller.SqlRegKeys.Add(s,
						new Reason(SourceType.KnownKey, s, "Known SQL Key", true));
				}
		}

		Controller.UpdateProgress("Known Keys:Add key:" + cnt);
	}
}