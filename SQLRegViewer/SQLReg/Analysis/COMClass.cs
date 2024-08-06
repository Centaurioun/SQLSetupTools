using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace SQLReg.Analysis;

public class ComClass
{
	public static void Add()
	{
		var sumSqlProduct = Controller.SumSqlProduct;

		var foundClsid = new HashSet<string>();
		var foundTypeLib = new HashSet<string>();
		var foundProgId = new HashSet<string>();

		string[] hives = { "HKEY_CLASSES_ROOT", "HKEY_CLASSES_ROOT\\Wow6432Node" };

		foreach (var hiveRoot in hives)
		{
			/*******************************************************************/
			/*
			 HKEY_CLASSES_ROOT\CLSID
			 */
			/*******************************************************************/
			var cnt = 0;
			Controller.UpdateProgress(@"Scanning " + hiveRoot, true);

			//RegHive reghive = new RegHive(hiveRoot + @"\CLSID", sbk);
			var reghive = Controller.RegHives[hiveRoot + @"\CLSID"];


			Logger.LogMsg("reghive.propertyMap:" + reghive.PropertyMap.Count);

			foreach (var kv in reghive.PropertyMap)
			{
				//Ignore those like:C:\Program Files\Common Files\Microsoft Shared\VS7Debug\pdm.dll
				if (kv.Key.Contains("microsoft shared")) continue;
				//   foreach (SQLProduct sql in sqlProducts)
				{
					try
					{
						if (sumSqlProduct.FilesExeDll.Contains(Path.GetFileName(kv.Key)))
							foreach (var path in kv.Value)
							{
								if (!Controller.SqlRegKeys.ContainsKey(path))
								{
									cnt++;
									Controller.SqlRegKeys.Add(path, new Reason(SourceType.FromMsiFile, kv.Key));
								}

								//HKEY_CLASSES_ROOT\CLSID\{FE2D84B0-BBD5-4EC6-9A74-EE1C55148D78}\TypeLib
								var typeLibKey = path + "\\TypeLib";
								if (RegHelper.IsKeyExist(typeLibKey))
								{
									var rk = new RegKey(typeLibKey, "");
									if (rk.Properties.TryGetValue("(Default)", out var property))
										foundTypeLib.Add(property[1]);
								}

								//HKEY_CLASSES_ROOT\CLSID\{02E7E69E-E80A-48E3-8B1D-6448C25B1710}\ProgID
								var progIdKey = path + "\\ProgID";
								if (RegHelper.IsKeyExist(progIdKey))
								{
									var rk = new RegKey(progIdKey, "");
									if (rk.Properties.TryGetValue("(Default)", out var property))
										foundProgId.Add(property[1]);
								}

								var idx = path.IndexOf("CLSID\\", StringComparison.Ordinal) + 6;
								var clsid = path.Substring(idx, 38);

								foundClsid.Add(clsid);
							}
					}
					catch (Exception ex)
					{
						Logger.LogError(ex.Message);
					}
				} //foreach SQL products
			}

			Controller.UpdateProgress(reghive.HivePath + " Add keys:" + cnt, true);

			/*******************************************************************/
			/*
			 HKEY_CLASSES_ROOT\TypeLib
			 */
			/*******************************************************************/
			cnt = 0;
			Controller.UpdateProgress(@"Scanning " + hiveRoot, true);
			//reghive = new RegHive(hiveRoot + @"\TypeLib");
			reghive = Controller.RegHives[hiveRoot + @"\TypeLib"];

			string[] winxx = { "win32", "win64" };
			foreach (var rk in reghive.RegKeys)
			foreach (var win in winxx)
			{
				var fullpath = RegHelper.FindSubKey(rk.Path, win, 4);
				if (!string.IsNullOrEmpty(fullpath))
				{
					//we find one
					var subrk = new RegKey(fullpath, "");
					if (subrk.Properties.TryGetValue("(Default)", out var property))
						try
						{
							var file = property[1];
							var name = Path.GetFileName(file);

							if (file.Contains("microsoft shared")) continue;
							if (sumSqlProduct.FilesExeDll.Contains(name))
							{
								if (!Controller.SqlRegKeys.ContainsKey(rk.Path))
								{
									Controller.SqlRegKeys.Add(rk.Path, new Reason(SourceType.FromMsiFile, file));
									cnt++;
								}

								foundTypeLib.Add(rk.Leaf);
							}
						}
						catch (Exception)
						{
							// ignored
						}
				} //if
			} //foreach winxx

			//foreach
			Controller.UpdateProgress(reghive.HivePath + " Add keys:" + cnt, true);

			//now check ProdID
			//HKEY_CLASSES_ROOT\DTS.ConnectionManagerOlap.5\CLSID

			//.this require .NET 45. so comment it
			//  RegistryKey hkcr = RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Registry64);

			var hkcr = RegistryExtensions.OpenBaseKey(RegistryHive.ClassesRoot,
				RegistryExtensions.RegistryHiveType.X64);

			var allnames = hkcr.GetSubKeyNames();
			cnt = 0;
			foreach (var s in allnames)
			{
				var sub = hiveRoot + "\\" + s;
				var subkey = hkcr.OpenSubKey(s);

				if (subkey == null) continue;
				var subnames = subkey.GetSubKeyNames();
				if (subnames.Contains("CLSID") || subnames.Contains("Clsid"))
				{
					var result = RegHelper.GetValueForProperty(sub + "\\CLSID", "");
					if (foundClsid.Contains(result))
						//we find one
						if (!Controller.SqlRegKeys.ContainsKey(sub))
						{
							Controller.SqlRegKeys.Add(sub, new Reason(SourceType.ComClass, result, "CLSID:" + result));
							cnt++;
						}
				}
			}

			Controller.UpdateProgress("HKEY_CLASSES_ROOT\\ProdID Add keys:" + cnt, true);

			//Add HKCR\ProdID
			cnt = 0;

			foreach (var s in foundProgId)
			{
				var path = hiveRoot + "\\" + s;
				if (Controller.SqlRegKeys.ContainsKey(path)) continue;

				if (RegHelper.IsKeyExist(path))
				{
					cnt++;
					Controller.SqlRegKeys.Add(path, new Reason(SourceType.ComClass, s, "ProdID:" + s));
				}
			}

			Controller.UpdateProgress("HKEY_CLASSES_ROOT\\ProdID (from foundProgID) Add keys:" + cnt, true);

			//for HKEY_CLASSES_ROOT\AppID I don't know how to add it here

			//
			/********************************************************/
			//HKEY_CLASSES_ROOT\Interface
			/********************************************************/
			//HKEY_CLASSES_ROOT\Interface\{33d00d41-c94f-5a61-9ab7-280dcefa0b08}\ProxyStubClsid32

			//below could have less hits...
			Controller.UpdateProgress(@"Scanning " + hiveRoot, true);
			//  reghive = new RegHive(hiveRoot + @"\Interface");

			reghive = Controller.RegHives[hiveRoot + @"\Interface"];
			cnt = 0;

			foreach (var sub in reghive.SubKeys)
				try
				{
					var path = hiveRoot + "\\Interface\\" + sub;
					if (!RegHelper.IsKeyExist(path + "\\ProxyStubClsid32")) continue;
					var rk = new RegKey(path + "\\ProxyStubClsid32", "");
					if (rk.Properties.TryGetValue("(Default)", out var property))
					{
						var clsid = property[1];
						if (foundClsid.Contains(clsid))
							if (!Controller.SqlRegKeys.ContainsKey(path))
							{
								cnt++;
								Controller.SqlRegKeys.Add(path,
									new Reason(SourceType.ComClass, clsid, "CLSID:" + clsid));
							}
					}
				}
				catch (Exception ex)
				{
					Logger.LogError(ex.Message);
				}

			Controller.UpdateProgress(reghive.HivePath + " Add keys:" + cnt, true);
		} // for hiveRoot
	}
}