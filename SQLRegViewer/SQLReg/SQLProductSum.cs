using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;

namespace SQLReg;

//  [XmlRootAttribute("g_SQLProduct", IsNullable = false)]
[DataContract(Name = "SQLProductSum")]
public class SqlProductSum
{
	[DataMember] public HashSet<string> CompressedPackageCodes = new();

	[DataMember] public HashSet<string> CompressedPatchCodes = new();

	[DataMember] public HashSet<string> CompressedProductCodes = new();

	[DataMember] public HashSet<string> CompressedUpgradeCodes = new();

	[DataMember] public string Description = "";

	[DataMember] public HashSet<string> FilesExeDll = new();

	[DataMember] public HashSet<string> KbArticles = new();


	[DataMember] public Dictionary<string, string> MsiRegistries = new();

	[DataMember] public string Name = "";

	[DataMember] public Dictionary<string, string> OthersToName = new();

	[DataMember] public HashSet<string> PackageCodes = new();

	[DataMember] public Dictionary<string, string> PackageCodeToName = new();

	[DataMember] public HashSet<string> PackageNames = new();

	[DataMember] public Dictionary<string, string> PackageToName = new();

	[DataMember] public HashSet<string> PatchCodes = new();

	[DataMember] public Dictionary<string, string> PatchCodeToName = new();

	[DataMember] public HashSet<string> ProductCodes = new();

	//use below dictionary to give sqlRegKeys a detailed reason
	[DataMember] public Dictionary<string, string> ProductCodeToName = new();

	[DataMember] public string Source = "";

	[DataMember] public HashSet<string> TargetProductNames = new();

	[DataMember] public HashSet<string> Targets = new();

	[DataMember] public HashSet<string> UpgradeCodes = new();

	[DataMember] public Dictionary<string, string> UpgradeCodeToName = new();

	public SqlProductSum(string nm, string src, string desc)
	{
		Name = nm;
		Description = desc;
		Source = src;
	}


	public void Reset()
	{
		PackageNames.Clear();

		ProductCodes.Clear();

		CompressedProductCodes.Clear();

		UpgradeCodes.Clear();

		CompressedUpgradeCodes.Clear();

		PackageCodes.Clear();

		CompressedPackageCodes.Clear();

		PatchCodes.Clear();

		CompressedPatchCodes.Clear();

		KbArticles.Clear();

		TargetProductNames.Clear();

		Targets.Clear();

		FilesExeDll.Clear();

		MsiRegistries.Clear();

		ProductCodeToName.Clear();
		PatchCodeToName.Clear();
		PackageToName.Clear();
		PackageCodeToName.Clear();
		UpgradeCodeToName.Clear();
		OthersToName.Clear();
	}


	public void AddProductSum(SqlProductSum newsum)
	{
		Source = Source + "|" + newsum.Source;
		Name = Name + "|" + newsum.Name;
		Description = Description + "|" + newsum.Description;

		PackageNames.UnionWith(newsum.PackageNames);
		ProductCodes.UnionWith(newsum.ProductCodes);
		CompressedProductCodes.UnionWith(newsum.CompressedProductCodes);
		UpgradeCodes.UnionWith(newsum.UpgradeCodes);
		CompressedUpgradeCodes.UnionWith(newsum.CompressedUpgradeCodes);
		PackageCodes.UnionWith(newsum.PackageCodes);
		CompressedPackageCodes.UnionWith(newsum.CompressedPackageCodes);
		PatchCodes.UnionWith(newsum.PatchCodes);
		CompressedPatchCodes.UnionWith(newsum.CompressedPatchCodes);
		KbArticles.UnionWith(newsum.KbArticles);
		TargetProductNames.UnionWith(newsum.TargetProductNames);
		Targets.UnionWith(newsum.Targets);
		FilesExeDll.UnionWith(newsum.FilesExeDll);

		MsiRegistries = MsiRegistries.Concat(newsum.MsiRegistries).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);

		ProductCodeToName = ProductCodeToName.Union(newsum.ProductCodeToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
		PatchCodeToName = PatchCodeToName.Union(newsum.PatchCodeToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
		PackageToName = PackageToName.Union(newsum.PackageToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
		PackageCodeToName = PackageCodeToName.Union(newsum.PackageCodeToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
		UpgradeCodeToName = UpgradeCodeToName.Union(newsum.UpgradeCodeToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
		OthersToName = OthersToName.Union(newsum.OthersToName).GroupBy(e => e.Key)
			.ToDictionary(g => g.Key, g => g.First().Value);
	}

	public void InitOrAddHashSet(SqlProduct me)
	{
		Logger.LogMsg("InitOrAddHashSet started.");
		var ignore = 0;
		var cnt = 0;
		foreach (var pkg in me.MsiPackages)
		{
			//If closing
			if (Controller.ShouldAbort) return;


			cnt++;

			try
			{
				//Ignore Visual Studio related things?

				if (string.IsNullOrEmpty(pkg.ProductName))
				{
					ignore++;
					Controller.UpdateProgress("[Ignore]" + pkg.PackageName + " because product name is empty", true);
					continue;
				}
				/*
				if ((pkg.ProductName.Contains("visual studio")
				          || pkg.ProductName.Contains("visualstudio")))
				{
				    ignore++;
				    Controller.UpdateProgress("[Ignore]" + pkg.PackageName + " " + pkg.ProductName, true);
				    continue;
				}
				*/
				//I want to ignore those redist packages

				if (pkg.FullPath.Contains("redist"))
				{
					ignore++;
					Controller.UpdateProgress("[Ignore]" + pkg.FullPath, true);
					continue;
				}


				Controller.UpdateProgress("Analyzing meta data for (" + cnt + ") " + pkg.PackageName);

				if (!string.IsNullOrEmpty(pkg.ProductCode) && !ProductCodes.Contains(pkg.ProductCode))
				{
					var compressedPd = Utility.ConvertGuid2CompressedRegistryStyle(pkg.ProductCode);
					ProductCodes.Add(pkg.ProductCode);
					CompressedProductCodes.Add(compressedPd);
					if (!ProductCodeToName.ContainsKey(compressedPd))
						ProductCodeToName.Add(compressedPd, pkg.ProductName);
				}

				if (pkg.TransformProductCodes != null)
					foreach (var pc in pkg.TransformProductCodes)
						if (!string.IsNullOrEmpty(pc) && !ProductCodes.Contains(pc))
						{
							var compd = Utility.ConvertGuid2CompressedRegistryStyle(pc);
							ProductCodes.Add(pc);
							CompressedProductCodes.Add(compd);
							if (!ProductCodeToName.ContainsKey(compd)) ProductCodeToName.Add(compd, pkg.ProductName);
						}

				if (!string.IsNullOrEmpty(pkg.PackageName))
				{
					var name = Path.GetFileName(pkg.PackageName);
					if (PackageNames.Add(name))
						if (!PackageToName.ContainsKey(name))
							PackageToName.Add(name, pkg.ProductName);
				}

				if (!string.IsNullOrEmpty(pkg.UpgradeCode))
					if (!UpgradeCodes.Contains(pkg.UpgradeCode))
					{
						var ugrpd = Utility.ConvertGuid2CompressedRegistryStyle(pkg.UpgradeCode);
						UpgradeCodes.Add(pkg.UpgradeCode);
						CompressedUpgradeCodes.Add(ugrpd);
						if (!UpgradeCodeToName.ContainsKey(ugrpd)) UpgradeCodeToName.Add(ugrpd, pkg.ProductName);
					}


				if (!string.IsNullOrEmpty(pkg.PackageCode))
					if (!PackageCodes.Contains(pkg.PackageCode))
					{
						var pkgcd = Utility.ConvertGuid2CompressedRegistryStyle(pkg.PackageCode);
						PackageCodes.Add(pkg.UpgradeCode);

						CompressedPackageCodes.Add(pkgcd);
						if (!PackageCodeToName.ContainsKey(pkgcd))
							PackageCodeToName.Add(pkgcd, pkg.ProductName);
					}

				foreach (var f in pkg.Files)
					if (!FilesExeDll.Contains(f)
					    && (f.EndsWith(".dll") || f.EndsWith(".exe"))
					   )
						FilesExeDll.Add(f);


				foreach (var mr in pkg.MsiRegistries) AddKey(mr);
			}
			catch (Exception ex)
			{
				Controller.UpdateProgress("[InitOrAddHashSet]" + pkg.PackageName + "\n" + ex.Message, true);
			}
		} //foreach


		//for MSP

		cnt = 0;
		foreach (var pkg in me.MspPackages)
		{
			//If closing
			if (Controller.ShouldAbort) return;

			cnt++;
			Controller.UpdateProgress("Analyzing meta data for (" + cnt + ") " + pkg.PackageName);

			try
			{
				if (string.IsNullOrEmpty(pkg.DisplayName))
				{
					ignore++;
					Controller.UpdateProgress("[Ignore]" + pkg.PackageName + " because DisplayName  is empty", true);
					continue;
				}
				/*
				//ignore Visual Studio thing
				if ((pkg.DisplayName.Contains("visual studio")
				        || pkg.DisplayName.Contains("visualstudio")))
				{
				    Controller.UpdateProgress("[Ignore]" + pkg.PackageName + " " + pkg.DisplayName, true);
				    continue;
				}
				*/
				//I want to ignore those redist packages

				if (pkg.FullPath.Contains("redist"))
				{
					ignore++;
					Controller.UpdateProgress("[Ignore]" + pkg.FullPath, true);
					continue;
				}


				if (!string.IsNullOrEmpty(pkg.PackageName))
				{
					var name = Path.GetFileName(pkg.PackageName);
					if (PackageNames.Add(name))
						if (!PackageToName.ContainsKey(name))
							PackageToName.Add(name, pkg.DisplayName);
				}


				if (!string.IsNullOrEmpty(pkg.PatchCode))
					if (!PatchCodes.Contains(pkg.PatchCode))
					{
						var pcd = Utility.ConvertGuid2CompressedRegistryStyle(pkg.PatchCode);
						PatchCodes.Add(pkg.PatchCode);
						CompressedPatchCodes.Add(pcd);
						if (!PatchCodeToName.ContainsKey(pcd))
							PatchCodeToName.Add(pcd, pkg.DisplayName);
					}


				if (!string.IsNullOrEmpty(pkg.TargetProductName))
					if (TargetProductNames.Add(pkg.TargetProductName))
						if (!OthersToName.ContainsKey(pkg.TargetProductName))
							OthersToName.Add(pkg.TargetProductName, pkg.DisplayName);

				if (!string.IsNullOrEmpty(pkg.KbArticle))
					if (KbArticles.Add(pkg.KbArticle))
						if (!OthersToName.ContainsKey(pkg.KbArticle))
							OthersToName.Add(pkg.KbArticle, pkg.DisplayName);

				if (!string.IsNullOrEmpty(pkg.Targets))
					if (Targets.Add(pkg.Targets))
						if (!OthersToName.ContainsKey(pkg.Targets))
							OthersToName.Add(pkg.Targets, pkg.DisplayName);
			}
			catch (Exception ex)
			{
				Controller.UpdateProgress("[InitOrAddHashSet]" + pkg.PackageName + "\n" + ex.Message, true);
			}
		} //foreach

		// LoadSQLProductFromSetupSrc is called before LoadSQLProductFromMetaData,
		//so below information will tell how many new things got from user speficied folder.

		Controller.UpdateProgress("==============================================", true);
		Controller.UpdateProgress("Source:" + me.Source, true);
		Controller.UpdateProgress(me.MsiPackages.Count + " MSI packages meta data processed.", true);
		Controller.UpdateProgress(me.MspPackages.Count + " MSP packages meta data processed.", true);
		Controller.UpdateProgress("==============================================", true);
		Controller.UpdateProgress("Cumulative results:", true);
		Controller.UpdateProgress("Unique Packgage Name:" + PackageNames.Count, true);
		Controller.UpdateProgress("Ignore Packgages:" + ignore, true);
		Controller.UpdateProgress("Package Codes:" + PackageCodes.Count, true);
		Controller.UpdateProgress("Product Codes:" + ProductCodes.Count, true);
		Controller.UpdateProgress("Patch Codes:" + PatchCodes.Count, true);
		Controller.UpdateProgress("Upgrade Codes:" + UpgradeCodes.Count, true);
		Controller.UpdateProgress("EXE/DLL files:" + FilesExeDll.Count, true);
		Controller.UpdateProgress("Registries:" + MsiRegistries.Count, true);
		Controller.UpdateProgress("KB Articles:" + KbArticles.Count, true);
		Controller.UpdateProgress("targetProductNames:" + TargetProductNames.Count, true);
		Controller.UpdateProgress("targets:" + Targets.Count, true);

		Controller.UpdateProgress("==============================================", true);
		Controller.UpdateProgress("");
	} //function


	public void AddProductSumFromFile(string f)
	{
		try
		{
			Logger.LogMsg("AddProductSumFromFile:" + f);
			var sum = OutputProcessor.DataContractDeSerializeToXml<SqlProductSum>(f);
			AddProductSum(sum);
		}
		catch (Exception ex)
		{
			Logger.LogError("[AddProductSumFromFile]:" + ex.Message);
		}
	}

	private void AddKey(MsiRegistry mr)
	{
		var keys = MsiRegistries;


		var root = mr.Root;
		if (root == -1) root = 2; //for sql server, should be per machine, not per user. so just use 2.
		if (root < 0 || root > 3)
		{
			Logger.LogWarning("root=" + root + " which is out of valid range," + "" + mr.Key);
			return; //don't check invalid values
		}

		var hk = RegHelper.RootMap[root];
		var path = hk + "\\" + mr.Key;

		if (mr.Name == "-" && string.IsNullOrEmpty(mr.Value))
		{
		}

		//First if it already exists, need to check whether name=* or not

		if (keys.ContainsKey(path))
		{
			//If new one is *, then change existing one
			if (mr.Name == "*")
				keys[path] = "*";
			return;
		}

		//otherwise

		//Check whether it has parent in it
		//If my name!="*" and there is parent there already, don't add it
		//If myname="*" and there is parent in it, add me.
		//

		if (mr.Name == "*")
		{
			//If there is parent, and  parent also =*, don't add it.
			//If there is parent but parent !=*, add it
			//If there is no parent, add it.
			//If there is kid, delete kid
			var hasParent = 0;
			var parentNameIsStar = 0;
			var kids = new List<string>();
			foreach (var kv in keys)
			{
				//check parent keys
				if (path.StartsWith(kv.Key))
				{
					hasParent++;
					if (kv.Value == "*") parentNameIsStar++;
				}

				//check kid
				if (kv.Key.StartsWith(path)) kids.Add(kv.Key);
			}

			//No parent, add it.
			if (hasParent <= 0) keys.Add(path, mr.Name);
			//Has parent,but parent is not star
			else if (parentNameIsStar == 0) keys.Add(path, mr.Name);

			//delete keys, becuase i am with star, any kids should be deleted
			foreach (var s in kids)
				keys.Remove(s);
		}
		/*
		else //Do nothing, don't add them
		{

		    //If there is parent,  don't add it.
		    //If there is no parent, add it.
		    //If there is kid, if kid is star, don't delete it. otherwise delete it
		    int hasParent = 0;
		    int parentNameIsStar = 0;
		    Dictionary<string, string> kids = new Dictionary<string, string>();
		    foreach (KeyValuePair<string, string> kv in keys)
		    {
		        //check parent keys
		        if (path.StartsWith(kv.Key))
		        {
		            hasParent++;
		            if (kv.Value == "*") parentNameIsStar++;
		        }

		        //check kid
		        if (kv.Key.StartsWith(path)) kids.Add(kv.Key, kv.Value);

		    }

		    //No parent, add it.
		    if (hasParent <= 0) keys.Add(path, mr.Name);


		    //delete keys if kid is not star
		    foreach (KeyValuePair<string, string> kv in kids)
		    {
		        if(kv.Value!="*")
		        keys.Remove(kv.Key);
		    }

		}
		*/
	}
}