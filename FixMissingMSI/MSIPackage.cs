using System;
using System.Collections.Generic;
using System.IO;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace FixMissingMSI;

public class MsiMspPackage
{
	public string BaselineVersion = ""; //For msp
	public bool FailedPackage;
	public string FullPath;
	public bool IsMsp;
	public string MsiMspFileName;
	public string PackageCode = ""; //for msi
	public string PatchCode = ""; //for msp
	public string ProductCode = ""; //msi, if msp , get it from sumary:targets colume
	public string ProductName;
	public string ProductVersion; //if msp it is PatchVersion

	public string UpgradeCode = "";
	// public QDatabase qData;


	public MsiMspPackage(string msimspFileName)
	{
		MsiMspFileName = Path.GetFileName(msimspFileName);
		FullPath = msimspFileName;

		try
		{
			//Note:have to use using to open the Qdatabase otherwise will get error 110
			//if open a few msi/msp:
			// QDatabase not able to open file name in uppper case. so lower case to open it.
			using var qData = new QDatabase(msimspFileName, DatabaseOpenMode.ReadOnly);
			if (MsiMspFileName.ToUpper().EndsWith(".MSI"))
			{
				foreach (var p in qData.Properties)
				{
					if (p.Property == "ProductName") ProductName = p.Value;
					if (p.Property == "ProductVersion") ProductVersion = p.Value;
					if (p.Property == "ProductCode") ProductCode = p.Value;
					if (p.Property == "UpgradeCode") UpgradeCode = p.Value;
				}

				try
				{
					PackageCode = qData.SummaryInfo.RevisionNumber;
					if (string.IsNullOrEmpty(PackageCode)) FailedPackage = true;
				}
				catch (Exception ex)
				{
					Logger.LogError("SummaryInfo.RevisionNumber:" + ex.Message);
					FailedPackage = true;
				}
			}
			else if (MsiMspFileName.ToUpper().EndsWith(".MSP"))
			{
				var tbl = qData.Tables["MsiPatchMetadata"];

				if (tbl != null)
				{
					var props = qData.ExecuteStringQuery("SELECT `Property`,`Value` FROM `MsiPatchMetadata`");


					for (var i = 0; i < props.Count - 1; i++)
					{
						var prop = props[i];
						if (prop == "DisplayName") ProductName = props[i + 1];
						if (prop == "PatchVersion") ProductVersion = props[i + 1];
						if (prop == "BaselineVersion") BaselineVersion = props[i + 1];
					}

					//  var  PatchVersion= qData.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'", "PatchVersion") ;
					//  string name = qData.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'", "DisplayName") as string;
					// string baselineVersion = qData.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'", "BaselineVersion") as string;
				}

				ProductCode = qData.SummaryInfo.Template;
				IsMsp = true;

				try
				{
					PatchCode = qData.SummaryInfo.RevisionNumber;
					if (string.IsNullOrEmpty(PatchCode)) FailedPackage = true;
				}
				catch (Exception ex)
				{
					FailedPackage = true;
					Logger.LogError("SummaryInfo.RevisionNumber:" + ex.Message);
				}
			}

			else
			{
				throw new InvalidDataException("Invalid file name:" + msimspFileName);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError("MsiMspPackage:" + ex.Message);

			FailedPackage = true;
		}
	}


	public static List<MsiMspPackage> ScanSetupMedia(string folder)
	{
		var msiFiles = Utility.GetFilesFromFolder(folder, new[] { "*.msi", "*.msp" });

		var tmpPackages = new List<MsiMspPackage>();


		//now for each msi file, get its product code

		foreach (var f in msiFiles)
		{
			if (f.ToUpper().Contains("IA64")) continue;
			var pkg = new MsiMspPackage(f);
			if (!pkg.FailedPackage) tmpPackages.Add(pkg);
		}

		return tmpPackages;
	}
}