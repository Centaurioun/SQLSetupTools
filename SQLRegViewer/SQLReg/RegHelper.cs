using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace SQLReg;

public static class RegHelper
{
	public enum MyRegValueKind
	{
		None = -1,
		RegBinary = 3, //Binary = 3,
		RegMultiSz = 7 //MultiString = 7,
	}

	//
	/*

	        Use the following table to determine the ROOT registry value:
	        -1
	        For Per-User Installs, the registry value is written under HKCU; Per-Machine is HKLM
	        0
	        HKEY_CLASSES_ROOT
	        1
	        HKEY_CURRENT_USER
	        2
	        HKEY_LOCAL_MACHINE
	        3
	        HKEY_USERS
	        */

	public static Dictionary<int, string> RootMap = new()
	{
		{ 0, "HKEY_CLASSES_ROOT" },
		{ 1, "HKEY_CURRENT_USER" },
		{ 2, "HKEY_LOCAL_MACHINE" },
		{ 3, "HKEY_USERS" }
	};

	public static Dictionary<string, RegistryKey> HkMap = new()
	{
		{ "HKEY_CLASSES_ROOT", Registry.ClassesRoot },
		{ "HKEY_CURRENT_USER", Registry.CurrentUser },
		{ "HKEY_LOCAL_MACHINE", Registry.LocalMachine },
		{ "HKEY_USERS", Registry.Users },
		{ "HKEY_CURRENT_CONFIG", Registry.CurrentConfig }
	};

	public static bool IsKeyExist(RegistryKey root, string key)
	{
		var rk = root.OpenSubKey(key);


		if (rk != null)
		{
			rk.Close();
			return true;
		}

		return false;
	}

	public static bool IsKeyExist(string fullPath)
	{
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var mykey = fullPath.Substring(idx + 1);

		return IsKeyExist(HkMap[hk], mykey);
	}

	public static HashSet<string> GetSubKeys(string fullPath)
	{
		var hs = new HashSet<string>();
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var mykey = fullPath.Substring(idx + 1);

		var rk = HkMap[hk].OpenSubKey(mykey);

		if (rk == null) return hs;

		var subkeys = rk.GetSubKeyNames();

		foreach (var key in subkeys) hs.Add(key);

		return hs;
	}

	public static string GetValueForProperty(string fullPath, string propertyName)
	{
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var mykey = fullPath.Substring(idx + 1);

		var rk = HkMap[hk].OpenSubKey(mykey);

		if (rk == null) return "";

		var result = "";
		var names = rk.GetValueNames();
		foreach (var nm in names)
			if (propertyName == nm)
			{
				var data = rk.GetValue(nm);
				var rvk = ((MyRegValueKind)rk.GetValueKind(nm)).ToString();
				var name = nm;
				if (name == "")
				{
				}

				if (data != null)
				{
					string stringData;
					if (rvk == MyRegValueKind.RegBinary.ToString())
						stringData = BitConverter.ToString((byte[])data);
					else if (rvk == MyRegValueKind.RegMultiSz.ToString())
						stringData = string.Join("\n ", (string[])data);
					else
						stringData = data.ToString();


					result = stringData;
				}

				break;
			}

		rk.Close();
		return result;
	}

	public static List<RegProperty> GetValuesAndData(string fullPath)
	{
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var key = fullPath.Substring(idx + 1);

		return GetValuesAndData(HkMap[hk], key);
	}

	public static Dictionary<string, string[]> GetValuesAndDataToDict(string fullPath)
	{
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var key = fullPath.Substring(idx + 1);

		return GetValuesAndDataToDict(HkMap[hk], key);
	}


	public static List<RegProperty> GetValuesAndData(RegistryKey root, string key)
	{
		var result = new List<RegProperty>();


		var rk = root.OpenSubKey(key);
		if (rk == null) return null;

		var names = rk.GetValueNames();
		foreach (var nm in names)
		{
			var data = rk.GetValue(nm);
			var rvk = ((MyRegValueKind)rk.GetValueKind(nm)).ToString();
			var name = nm;
			if (name == "") name = "(Default)";
			if (data != null)
			{
				string stringData;
				if (rvk == MyRegValueKind.RegBinary.ToString())
					stringData = BitConverter.ToString((byte[])data);
				else if (rvk == MyRegValueKind.RegMultiSz.ToString())
					stringData = string.Join("\n ", (string[])data);
				else
					stringData = data.ToString();


				result.Add(new RegProperty(name, rvk, stringData));
			}
			else
			{
				result.Add(new RegProperty(name, rvk, null));
			}
		}

		rk.Close();
		return result;
	}


	public static Dictionary<string, string[]> GetValuesAndDataToDict(RegistryKey root, string key)
	{
		var result = new Dictionary<string, string[]>();


		var rk = root.OpenSubKey(key);
		if (rk == null) return null;

		var names = rk.GetValueNames();
		foreach (var nm in names)
		{
			var data = rk.GetValue(nm);
			var rvk = ((MyRegValueKind)rk.GetValueKind(nm)).ToString();
			var name = nm;
			if (name == "") name = "(Default)";
			if (data != null)
			{
				string stringData;
				if (rvk == MyRegValueKind.RegBinary.ToString())
					stringData = BitConverter.ToString((byte[])data);
				else if (rvk == MyRegValueKind.RegMultiSz.ToString())
					stringData = string.Join("\n ", (string[])data);
				else
					stringData = data.ToString();


				result.Add(name, new[] { rvk, stringData });
			}
			else
			{
				result.Add(name, new[] { rvk, "" });
			}
		}

		rk.Close();
		return result;
	}

	public static string FindSubKey(string fullPath, string target, int level = 1)
	{
		var lvlkeys = new Queue<Levelkey>();


		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var mykey = fullPath.Substring(idx + 1);

		var rk = HkMap[hk].OpenSubKey(mykey);

		if (rk == null) return "";

		var subkeys = rk.GetSubKeyNames();

		foreach (var key in subkeys) lvlkeys.Enqueue(new Levelkey(fullPath + "\\" + key, 1));

		while (lvlkeys.Count > 0)
		{
			var key = lvlkeys.Dequeue();
			if (key.Level > level) break;

			var subrk = new RegKeyLite(key.Fullpath);
			if (subrk.SubKeys.Contains(target))
				//we find it. so return  
				return key.Fullpath + "\\" + target;

			foreach (var s in subrk.SubKeys) lvlkeys.Enqueue(new Levelkey(key.Fullpath + "\\" + s, key.Level + 1));
		}

		return "";
	}

	/// <summary>
	///     given a registry key fullPath, try to find whether subkey=target exists
	///     if exists,  return it.
	///     level:how deep the check will go
	/// </summary>
	/// <returns></returns>
	public class Levelkey
	{
		public string Fullpath;
		public int Level;

		public Levelkey(string n, int l)
		{
			Fullpath = n;
			Level = l;
		}
	}
}