using System;
using System.Collections.Generic;
using System.IO;

namespace SQLReg.Analysis;

public static class Installer
{
	public static HashSet<string> FoundCompressedProductCodes = new();
	public static HashSet<string> FoundCompressedUpradeCodes = new();
	public static HashSet<string> FoundCompressedPatchCode = new();

	public static SqlProductSum SumSqlProduct = Controller.SumSqlProduct;

	/// <summary>
	///     the main function, to analzye whether registry key is SQL server related or not.
	/// </summary>
	public static void Add()
	{
		FoundCompressedProductCodes.Clear();
		FoundCompressedUpradeCodes.Clear();
		FoundCompressedPatchCode.Clear();

		//reassign if customer click scan again.
		SumSqlProduct = Controller.SumSqlProduct;

		var cnt = 0;

		cnt += Add_HKCR_Products();
		cnt += Add_HKLM_Products();
		//need to called after Products because Products will get patch code
		cnt += Add_HKCR_Patches();
		cnt += Add_HKLM_Patches();
		cnt += Add_HKCR_UpgradeCodes();
		cnt += Add_HKLM_UpgradeCodes();
		//   cnt = cnt + Add_HKLM_Components();
		cnt += Add_HKCR_Dependencies();
		cnt += Add_HKCR_Features();

		Controller.UpdateProgress("Installer Add keys:" + cnt, true);
	} //Add


	private static int Add_HKCR_Products()
	{
		var cnt = 0;
		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Products
		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Products\FCB7990CA27B16A4B88236108DBC3510\SourceList
		var sub = "Products";
		Controller.UpdateProgress(@"Analyzing HKEY_CLASSES_ROOT\Installer\" + sub + "...", true);
		//  RegHive reghive = new RegHive(@"HKEY_CLASSES_ROOT\Installer\" + sub, sk);
		var reghive = Controller.RegHives[@"HKEY_CLASSES_ROOT\Installer\Products"];
		//first, check product code

		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(@"HKEY_CLASSES_ROOT\Installer\" + sub + @"\{0}", key);
			//  Controller.UpdateProgress("Comparing " + reg);


			var comment = "Product code:" + key;
			if (SumSqlProduct.ProductCodeToName.TryGetValue(key, out var value)) comment = value;

			if (FoundCompressedProductCodes.Contains(key)
			    || SumSqlProduct.CompressedProductCodes.Contains(key)
			   )
			{
				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerProductCode, key, comment, true));
				}

				FoundCompressedProductCodes.Add(key);

				//Need to add patch information
				var pKey = reg + "\\Patches";
				if (RegHelper.IsKeyExist(pKey))
				{
					var rk = new RegKey(pKey, "");
					if (rk.Properties.TryGetValue("Patches", out var property))
					{
						var patches = property[1]
							.Split(new[] { "\n" }, StringSplitOptions.RemoveEmptyEntries);
						foreach (var s in patches)
						{
							FoundCompressedPatchCode.Add(s.Trim());
							if (!SumSqlProduct.PatchCodeToName.ContainsKey(s.Trim()))
								SumSqlProduct.PatchCodeToName.Add(s.Trim(), comment);
						}
					}
				}
			} //match
		}

		//second, check package name to add more
		foreach (var kv in reghive.PropertyMap)
			//Just check *.msi, since we don't ship xml about patch.
			if (SumSqlProduct.PackageNames.Contains(Path.GetFileName(kv.Key)))
				foreach (var path in kv.Value)
				{
					var comment = "Package name matches:" + kv.Key;
					var name1 = Path.GetFileName(kv.Key);
					if (SumSqlProduct.PackageToName.TryGetValue(name1, out var value))
						comment = value;


					if (!Controller.SqlRegKeys.ContainsKey(path))
					{
						cnt++;
						Controller.SqlRegKeys.Add(path,
							new Reason(SourceType.FromMsiPackageName, kv.Key, comment, true));
					}

					var start = path.IndexOf("Products\\", StringComparison.Ordinal) + "Products\\".Length;
					var code = path.Substring(start, 32);

					FoundCompressedProductCodes.Add(code);
					SumSqlProduct.ProductCodeToName.TryAdd(code, comment);

					//Need to add patch information
					var pKey = path + "\\Patches";
					if (RegHelper.IsKeyExist(pKey))
					{
						var rk = new RegKey(pKey, "");
						if (rk.Properties.TryGetValue("Patches", out var property))
						{
							var patches = property[1]
								.Split(new[] { "\n" }, StringSplitOptions.RemoveEmptyEntries);
							foreach (var s in patches)
							{
								FoundCompressedPatchCode.Add(s.Trim());
								if (!SumSqlProduct.PatchCodeToName.ContainsKey(s.Trim()))
									SumSqlProduct.PatchCodeToName.Add(s.Trim(), comment);
							}
						}
					}
				} //match

		//third, scan package code to see if any matches...could hit less

		foreach (var rk in reghive.RegKeys)
			if (rk.Properties.TryGetValue("PackageCode", out var property))
			{
				var pcode = property[1];

				if (SumSqlProduct.CompressedPackageCodes.Contains(pcode))
				{
					var comment = "Package Code:" + pcode;
					if (SumSqlProduct.PackageCodeToName.TryGetValue(pcode, out var value))
						comment = value;

					if (!Controller.SqlRegKeys.ContainsKey(rk.Path))
					{
						cnt++;
						Controller.SqlRegKeys.Add(rk.Path,
							new Reason(SourceType.FromMsiPackageCode, pcode, comment, true));
					}

					var start = rk.Path.IndexOf("Products\\", StringComparison.Ordinal) + "Products\\".Length;
					var code = rk.Path.Substring(start, 32);

					FoundCompressedProductCodes.Add(code);
					SumSqlProduct.ProductCodeToName.TryAdd(code, comment);

					//Need to add patch information
					var pKey = rk.Path + "\\Patches";
					if (RegHelper.IsKeyExist(pKey))
					{
						var prk = new RegKey(pKey, "");
						if (prk.Properties.TryGetValue("Patches", out var prkProperty))
						{
							var patches = prkProperty[1]
								.Split(new[] { "\n" }, StringSplitOptions.RemoveEmptyEntries);
							foreach (var s in patches)
							{
								FoundCompressedPatchCode.Add(s.Trim());
								if (!SumSqlProduct.PatchCodeToName.ContainsKey(s.Trim()))
									SumSqlProduct.PatchCodeToName.Add(s.Trim(), comment);
							}
						}
					}
				}
			} //foreach

		Controller.UpdateProgress("Add_HKCR_Products keys:" + cnt, true);
		return cnt;
	}


	private static int Add_HKLM_Products()
	{
		var cnt = 0;
		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Products
		/****************************************************************************************************/
		var sub = "Products";
		Controller.UpdateProgress(
			@"Analyzing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" +
			sub + "...", true);
		// RegHive reghive = new RegHive(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" + sub);
		var reghive =
			Controller.RegHives[
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Products"];
		//first, check product code

		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" + sub +
				@"\{0}", key);
			//  Controller.UpdateProgress("Comparing " + reg);


			if (FoundCompressedProductCodes.Contains(key) //use this to shortcut it if it found already
			    || SumSqlProduct.CompressedProductCodes.Contains(key)
			   )
			{
				var comment = "Product code:" + key;
				if (SumSqlProduct.ProductCodeToName.TryGetValue(key, out var value))
					comment = value;


				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerProductCode, key, comment, true));
				}

				FoundCompressedProductCodes.Add(key);
				SumSqlProduct.ProductCodeToName.TryAdd(key, comment);
				//Save the patch if any.

				var patchKey = reg + "\\Patches";
				var mypatches = RegHelper.GetSubKeys(patchKey);
				foreach (var s in mypatches)
				{
					FoundCompressedPatchCode.Add(s);

					if (!SumSqlProduct.PatchCodeToName.ContainsKey(s.Trim()))
						SumSqlProduct.PatchCodeToName.Add(s.Trim(), comment);
				}
			}
		}

		Controller.UpdateProgress("Add_HKLM_Products keys:" + cnt, true);
		return cnt;
	}

	private static int Add_HKCR_Patches()
	{
		var cnt = 0;


		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Patches
		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Patches\023089E60AE02D343916E2D48AFCAA73\SourceList

		var sub = "Patches";
		Controller.UpdateProgress(@"Analyzing HKEY_CLASSES_ROOT\Installer\" + sub + "...", true);
		//   RegHive reghive = new RegHive(@"HKEY_CLASSES_ROOT\Installer\" + sub, sk);

		var reghive = Controller.RegHives[@"HKEY_CLASSES_ROOT\Installer\Patches"];

		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(@"HKEY_CLASSES_ROOT\Installer\" + sub + @"\{0}", key);
			//  Controller.UpdateProgress("Comparing " + reg);

			//for Patches, use Patch codes!!

			if (FoundCompressedPatchCode.Contains(key)
			    || SumSqlProduct.CompressedPatchCodes.Contains(key))
			{
				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					var comment = "Patch code:" + key;
					if (SumSqlProduct.PatchCodeToName.TryGetValue(key, out var value)) comment = value;


					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerPatchCode, key, comment, true));
				}

				FoundCompressedPatchCode.Add(key);
			}
		}

		//check source->packageName, whether match?
		foreach (var kv in reghive.PropertyMap)
			//check msp as well, sumSQLProduct.packageNames may not have .msp but it could have.msi file
			if (SumSqlProduct.PackageNames.Contains(Path.GetFileName(kv.Key))
			    || SumSqlProduct.PackageNames.Contains(Path.GetFileNameWithoutExtension(kv.Key) + ".msi")
			   )
				foreach (var path in kv.Value)
				{
					var comment = "Package name matches:" + kv.Key;
					var name1 = Path.GetFileName(kv.Key);
					var name2 = Path.GetFileNameWithoutExtension(kv.Key) + ".msi";
					if (SumSqlProduct.PackageToName.TryGetValue(name1, out var value))
						comment = value;

					else if (SumSqlProduct.PackageToName.TryGetValue(name2, out var value1))
						comment = value1;


					if (!Controller.SqlRegKeys.ContainsKey(path))
					{
						cnt++;
						Controller.SqlRegKeys.Add(path,
							new Reason(SourceType.FromMsiPackageName, kv.Key, comment, true));
					}

					var start = path.IndexOf("Patches\\", StringComparison.Ordinal) + "Patches\\".Length;
					var code = path.Substring(start, 32);

					FoundCompressedPatchCode.Add(code);
					SumSqlProduct.PatchCodeToName.TryAdd(code, comment);
				}

		Controller.UpdateProgress("Add_HKCR_Patches keys:" + cnt, true);
		return cnt;
	}

	private static int Add_HKLM_Patches()
	{
		var cnt = 0;
		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Patches
		/****************************************************************************************************/
		var sub = "Patches";
		Controller.UpdateProgress(
			@"Analyzing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" +
			sub + "...", true);
		// RegHive reghive = new RegHive(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" + sub);
		var reghive =
			Controller.RegHives[
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Patches"];

		//first, check product code
		//using regKeys instead subkeys
		foreach (var rk in reghive.RegKeys)
		{
			var reg = rk.Path;

			//   Controller.UpdateProgress("Comparing " + reg);

			if (FoundCompressedPatchCode.Contains(rk.Leaf)
			    || SumSqlProduct.CompressedPatchCodes.Contains(rk.Leaf)
			   )
			{
				var comment = "Patch code:" + rk.Leaf;
				if (SumSqlProduct.PatchCodeToName.TryGetValue(rk.Leaf, out var value))
					comment = value;


				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerPatchCode, rk.Leaf, comment, true));
				}

				FoundCompressedPatchCode.Add(rk.Leaf);
			}
			else
			{
				//read the local package (*.msp) and read its patch code?

				if (rk.Properties.TryGetValue("LocalPackage", out var property))
				{
					var lp = property[1];
					var pkg = new MspPackage(lp);


					if (!string.IsNullOrEmpty(pkg.TargetProductName))
						if (SumSqlProduct.TargetProductNames.Contains(pkg.TargetProductName))
						{
							var comment = "TargetProductName:" + pkg.TargetProductName;
							if (SumSqlProduct.OthersToName.ContainsKey(pkg.TargetProductName))
								comment = SumSqlProduct.PatchCodeToName[pkg.TargetProductName];

							if (!Controller.SqlRegKeys.ContainsKey(reg))
							{
								cnt++;
								Controller.SqlRegKeys.Add(reg,
									new Reason(SourceType.FromMsiTargetProductName, pkg.TargetProductName, comment,
										true));
							}

							FoundCompressedPatchCode.Add(rk.Leaf);
						} //  if (!string.IsNullOrEmpty(pkg.TargetProductName))
				}
			} //else
		}

		Controller.UpdateProgress("Add_HKLM_Patches keys:" + cnt, true);

		return cnt;
	}

	private static int Add_HKCR_Dependencies()
	{
		var cnt = 0;
		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Dependencies
		/****************************************************************************************************/
		var sub = "Dependencies";
		//HKEY_CLASSES_ROOT\Installer\Dependencies\{070C38AC-05CE-43DF-9A20-141332F6AB2B}
		//hive_HKCR_Installer_Dependencies
		Controller.UpdateProgress(@"Analyzing HKEY_CLASSES_ROOT\Installer\" + sub + "...", true);
		//RegHive reghive = new RegHive(@"HKEY_CLASSES_ROOT\Installer\" + sub + "");

		var reghive = Controller.RegHives[@"HKEY_CLASSES_ROOT\Installer\Dependencies"];

		//its subkeys are product codes
		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(@"HKEY_CLASSES_ROOT\Installer\" + sub + @"\{0}", key);
			// Controller.UpdateProgress("Comparing " + reg);


			if (SumSqlProduct.ProductCodes.Contains(key))
			{
				var compKey = Utility.ConvertGuid2CompressedRegistryStyle(key);
				var comment = "Product code from MSI package:" + key;
				if (SumSqlProduct.ProductCodeToName.TryGetValue(compKey, out var value))
					comment = value;

				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerProductCode, compKey, comment));
					cnt++;
				}

				FoundCompressedProductCodes.Add(compKey);
			}
		}

		Controller.UpdateProgress("Add_HKCR_Dependencies keys:" + cnt, true);
		return cnt;
	}

	private static int Add_HKCR_Features()
	{
		var cnt = 0;

		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Features
		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\Features\0040152C8855F3932AB75A480ABAB749
		var sub = "Features";
		Controller.UpdateProgress(@"Analyzing HKEY_CLASSES_ROOT\Installer\" + sub + "...", true);
		//RegHive reghive = new RegHive(@"HKEY_CLASSES_ROOT\Installer\" + sub);
		var reghive = Controller.RegHives[@"HKEY_CLASSES_ROOT\Installer\Features"];

		//its subkeys are compressed product codes
		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(@"HKEY_CLASSES_ROOT\Installer\" + sub + @"\{0}", key);
			//   Controller.UpdateProgress("Comparing " + reg);


			//for Features, use compressedProductCodes
			if (FoundCompressedProductCodes.Contains(key)
			    || SumSqlProduct.CompressedProductCodes.Contains(key))
			{
				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					var comment = "Product code from MSI package:" + key;
					if (SumSqlProduct.ProductCodeToName.TryGetValue(key, out var value))
						comment = value;


					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerProductCode, key, comment, true)
					);
					cnt++;
				}

				FoundCompressedProductCodes.Add(key);
			}
		}

		Controller.UpdateProgress("Add_HKCR_Features keys:" + cnt, true);
		return cnt;
	}


	private static int Add_HKCR_UpgradeCodes()
	{
		var cnt = 0;

		/****************************************************************************************************/
		//HKEY_CLASSES_ROOT\Installer\UpgradeCodes
		/****************************************************************************************************/

		//HKEY_CLASSES_ROOT\Installer\UpgradeCodes\018E681CDBF373D3CA372AA3D490C521
		var sub = "UpgradeCodes";
		Controller.UpdateProgress(@"Analyzing HKEY_CLASSES_ROOT\Installer\" + sub + "...", true);
		//RegHive reghive = new RegHive(@"HKEY_CLASSES_ROOT\Installer\" + sub);

		var reghive = Controller.RegHives[@"HKEY_CLASSES_ROOT\Installer\UpgradeCodes"];

		//first, check upgrade code
		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(@"HKEY_CLASSES_ROOT\Installer\" + sub + @"\{0}", key);
			//  Controller.UpdateProgress("Comparing " + reg);

			if (SumSqlProduct.CompressedUpgradeCodes.Contains(key))
			{
				var comment = "Upgrade Code:" + key;
				if (SumSqlProduct.UpgradeCodeToName.TryGetValue(key, out var value))
					comment = value;


				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerUpgradeCode, key, comment, true));
				}

				FoundCompressedUpradeCodes.Add(key);
				SumSqlProduct.UpgradeCodeToName.TryAdd(key, comment);


				var rk = new RegKey(reg, "");
				foreach (var rp in rk.RegProperties)
					if (rp.Name.Length == 32)
					{
						FoundCompressedProductCodes.Add(rp.Name);
						SumSqlProduct.ProductCodeToName.TryAdd(rp.Name, comment);
					}
			}
		}


		//second,check product code under the key
		//HKEY_CLASSES_ROOT\Installer\UpgradeCodes\0158E79888DB55D45B27961CE0F2428C->will store product code under this key

		foreach (var rk in reghive.RegKeys)
		{
			var found = false;
			foreach (var rp in rk.RegProperties)
			{
				//If any name matches product code
				if (FoundCompressedProductCodes.Contains(rp.Name) ||
				    SumSqlProduct.CompressedProductCodes.Contains(rp.Name))
				{
					var comment = "Product code:" + rp.Name;
					if (SumSqlProduct.ProductCodeToName.TryGetValue(rp.Name, out var value))
						comment = value;


					if (!Controller.SqlRegKeys.ContainsKey(rk.Path))
					{
						cnt++;
						Controller.SqlRegKeys.Add(rk.Path,
							new Reason(SourceType.InstallerProductCode, rp.Name, comment, true));
					}

					FoundCompressedProductCodes.Add(rp.Name);
					SumSqlProduct.ProductCodeToName.TryAdd(rp.Name, comment);

					found = true;
				}


				if (found) break;
			} //foreach
		} //forach

		Controller.UpdateProgress("Add_HKCR_UpgradeCodes keys:" + cnt, true);
		return cnt;
	}


	private static int Add_HKLM_UpgradeCodes()
	{
		var cnt = 0;

		/****************************************************************************************************/
		//HKLM
		/****************************************************************************************************/

		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UpgradeCodes
		/****************************************************************************************************/
		var sub = "UpgradeCodes";
		Controller.UpdateProgress(
			@"Analyzing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\" + sub + "...", true);
		//RegHive reghive = new RegHive(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\" + sub);

		var reghive =
			Controller.RegHives[@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UpgradeCodes"];

		//first, check upgrade code
		foreach (var key in reghive.SubKeys)
		{
			var reg = string.Format(
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\" + sub + @"\{0}", key);
			//   Controller.UpdateProgress("Comparing " + reg);


			if (SumSqlProduct.CompressedUpgradeCodes.Contains(key)
			    || FoundCompressedUpradeCodes.Contains(key)
			   )
			{
				var comment = "Upgrade Code:" + key;
				if (SumSqlProduct.UpgradeCodeToName.TryGetValue(key, out var value))
					comment = value;


				if (!Controller.SqlRegKeys.ContainsKey(reg))
				{
					cnt++;
					Controller.SqlRegKeys.Add(reg,
						new Reason(SourceType.InstallerUpgradeCode, key, comment, true));
				}

				FoundCompressedUpradeCodes.Add(key);
				SumSqlProduct.UpgradeCodeToName.TryAdd(key, comment);


				//Need to add product code under this key

				var rk = new RegKey(reg, "");
				foreach (var rp in rk.RegProperties)
					if (rp.Name.Length == 32)
					{
						FoundCompressedProductCodes.Add(rp.Name);
						SumSqlProduct.ProductCodeToName.TryAdd(rp.Name, comment);
					}
			}
		}

		foreach (var rk in reghive.RegKeys)
		{
			var found = false;
			foreach (var rp in rk.RegProperties)
			{
				//If any name matches product code
				if (FoundCompressedProductCodes.Contains(rp.Name) ||
				    SumSqlProduct.CompressedProductCodes.Contains(rp.Name))
				{
					var comment = "Product code:" + rp.Name;
					if (SumSqlProduct.ProductCodeToName.TryGetValue(rp.Name, out var value))
						comment = value;


					if (!Controller.SqlRegKeys.ContainsKey(rk.Path))
					{
						cnt++;
						Controller.SqlRegKeys.Add(rk.Path,
							new Reason(SourceType.InstallerProductCode, rp.Name, comment, true));
					}

					FoundCompressedProductCodes.Add(rp.Name);
					SumSqlProduct.ProductCodeToName.TryAdd(rp.Name, comment);

					found = true;
				}


				if (found) break;
			} //foreach
		} //forach

		Controller.UpdateProgress("Add_HKLM_UpgradeCodes keys:" + cnt, true);
		return cnt;
	}


	public static void Add_HKLM_Components()
	{
		var cnt = 0;
		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Components
		/****************************************************************************************************/

		var sub = "Components";
		Controller.UpdateProgress(
			@"Analyzing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" +
			sub + "...", true);
		//RegHive reghive = new RegHive(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\" + sub);

		var reghive =
			Controller.RegHives[
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Components"];
		//first, check product code
		//using regKeys instead subkeys
		var k = 0;
		foreach (var rk in reghive.RegKeys)
		{
			var found = false;
			var reg = rk.Path;

			if (k % 2000 == 0)
				Controller.UpdateProgress("Checking " + reg);
			k++;


			foreach (var rp in rk.RegProperties)
			{
				if (FoundCompressedProductCodes.Contains(rp.Name)
				    || SumSqlProduct.CompressedProductCodes.Contains(rp.Name)
				   )
				{
					var comment = "Product code:" + rp.Name;
					if (SumSqlProduct.ProductCodeToName.TryGetValue(rp.Name, out var value))
						comment = value;


					if (!Controller.SqlRegKeys.ContainsKey(reg))
					{
						cnt++;
						Controller.SqlRegKeys.Add(reg,
							new Reason(SourceType.InstallerComponent, rp.Name, comment));
					}

					FoundCompressedProductCodes.Add(rp.Name);

					found = true;
				}
				/*, don't want to check this, though it can add some
				else
				{

				    try
				    {
				        if (sumSQLProduct.files_EXE_DLL.Contains(Path.GetFileName(rp.Data)))
				        {
				            if (!Controller.sqlRegKeys.ContainsKey(reg))
				            {

				                cnt++;
				                Controller.sqlRegKeys.Add(reg,
				                new Reason(SourceType.Installer_Component, rp.Name, "Product Code:" + rp.Name,true));

				            }

				            if (!foundCompressedProductCodes.Contains(rp.Name))
				                foundCompressedProductCodes.Add(rp.Name);
				            found = true;
				        }
				    }
				    catch (Exception ex)
				    {

				    }
				}
				*/

				if (found) break;
			} //foreach
		} //foreach


		Controller.UpdateProgress("Add_HKLM_Components keys:" + cnt, true);

		//  return cnt;
	}
}