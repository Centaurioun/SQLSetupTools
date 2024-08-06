using System.Collections.Generic;
using System.Xml.Serialization;

namespace SQLReg;

[XmlRoot("SQLProduct", IsNullable = false)]
public class SqlProduct
{
	public List<MsiPackage> MsiPackages = new();
	public List<MspPackage> MspPackages = new();

	[XmlAttribute("ProductFamily")] public string ProductFamily = "";

	[XmlIgnore] public string Source;


	public SqlProduct()
	{
	}

	public SqlProduct(string pdFamily, string path)
	{
		ProductFamily = pdFamily;

		Source = path;


		ScanSetupMedia(path);
		//   Controller.gSQLProduct.InitOrAddHashSet(this);
	}

	//load SQLProduct from meta
	public SqlProduct(string filePath)
	{
		var p = (SqlProduct)OutputProcessor.DeserializeFromXml<SqlProduct>(filePath);
		MsiPackages = p.MsiPackages;
		MspPackages = p.MspPackages;

		if (true)
		{
			//    Controller.gSQLProduct.InitOrAddHashSet(this);
		}
	}

	public void ScanSetupMedia(string folder)
	{
		Controller.UpdateProgress("Scanning msi/msp from " + folder + ",may take minutes...", true);
		var msiFiles = Utility.GetFilesFromFolder(folder, new[] { "*.msi", "*.msp" });


		//now for each msi file, get its product code

		Controller.UpdateProgress("Generate packages" + "...", true);
		var cnt = 0;
		//package code and patch code can uniquely identity a package
		var packageCodes = new HashSet<string>();

		foreach (var f in msiFiles)
		{
			Controller.UpdateProgress("Reading (" + cnt + ") " + f);
			if (f.ToUpper().Contains("IA64"))
			{
				Controller.UpdateProgress("[WARNING]" + f + " contains \"IA64\",ignore it");
				continue;
			}

			//If closing
			if (Controller.ShouldAbort) return;


			/*
			    //ignore those VC related
			    if (f.Contains("\\redist"))
			    {
			        Controller.UpdateProgress("[WARNING]" + f + " contains \"Redist\",ignore it");
			        continue;
			    }
			    */

			if (f.EndsWith(".msi"))
			{
				var mp = new MsiPackage(f);

				if (!string.IsNullOrEmpty(mp.PackageCode))
				{
					if (!packageCodes.Add(mp.PackageCode)) continue;
				}
				else
				{
					Controller.UpdateProgress("[WARNING]" + mp.PackageName + ":package code is empty or null", true);
				}
				//if (!string.IsNullOrEmpty(mp.ProductName)
				//    &&  (mp.ProductName.Contains("visual studio")
				//    || mp.ProductName.Contains("visualstudio"))
				//    )
				//{
				//    Controller.UpdateProgress("[WARNING]" + f + " contains \"Visual Studio\",ignore it");
				//    continue;
				//}


				if (!mp.FailedPackage) MsiPackages.Add(mp);
			}
			else //msp
			{
				var mp = new MspPackage(f);

				if (!string.IsNullOrEmpty(mp.PatchCode))
				{
					if (!packageCodes.Add(mp.PatchCode)) continue;
				}
				else
				{
					Controller.UpdateProgress("[WARNING]" + mp.PackageName + ":patch code is empty or null", true);
				}

				//if (!string.IsNullOrEmpty(mp.DisplayName) &&
				//      (mp.DisplayName.Contains("visual studio")
				//       || mp.DisplayName.Contains("visualstudio"))
				//       )
				//{
				//    Controller.UpdateProgress("[WARNING]" + f + " contains \"Visual Studio\",ignore it");
				//    continue;
				//}


				if (!mp.FailedPackage) MspPackages.Add(mp);
			}

			cnt++;
		}

		Controller.UpdateProgress("======== Total " + cnt + " Packages" + " processed.========");
	}
}