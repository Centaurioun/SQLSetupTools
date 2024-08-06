using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace SQLReg;

public class MsiRegistry
{
	[XmlAttribute("Key")] public string Key;

	[XmlAttribute("Name")] public string Name;

	[XmlAttribute("Root")] public int Root;

	[XmlAttribute("Value")] public string Value;
}

[XmlRoot("MsiPackage", IsNullable = false)]
public class MsiPackage
{
	[XmlAttribute("Cpu")] public string Cpu; //PlatformId, x86 or x64

	[XmlAttribute("failedPackage")] public bool FailedPackage;

	public HashSet<string> Files = new(); //files in the MSI package

	[XmlAttribute("FullPath")] public string FullPath;

	// registry keys from MSI package

	public List<MsiRegistry> MsiRegistries = new();

	[XmlAttribute("PackageCode")] public string PackageCode;

	[XmlAttribute("PackageName")] public string PackageName;

	[XmlAttribute("ProductCode")] public string ProductCode = ""; //msi,

	[XmlAttribute("ProductLanguage")] public string ProductLanguage;

	[XmlAttribute("ProductName")] public string ProductName;

	[XmlAttribute("ProductVersion")] public string ProductVersion;
	// public QDatabase qData;

	//list of products after transform
	public HashSet<string> TransformProductCodes = new();

	[XmlAttribute("UpgradeCode")] public string UpgradeCode = "";

	public MsiPackage()
	{
	}

	public MsiPackage(string msiFile)
	{
		//Do we need to take care of upcase or lower case, say, SQL_TOOLS.msi or sql_tools.msi??
		PackageName = Path.GetFileName(msiFile);
		FullPath = msiFile;

		try
		{
			//Note:have to use using to open the Qdatabase otherwise will get error 110
			//if open a few msi/msp:
			// QDatabase not able to open file name in uppper case. so lower case to open it.
			using var qData = new QDatabase(msiFile, DatabaseOpenMode.ReadOnly);
			if (msiFile.ToUpper().EndsWith(".MSI"))
			{
				foreach (var p in qData.Properties)
					switch (p.Property)
					{
						case "ProductName":
							ProductName = p.Value;
							break;
						case "ProductVersion":
							ProductVersion = p.Value;
							break;
						case "ProductCode":
							ProductCode = p.Value;
							break;
						case "UpgradeCode":
							UpgradeCode = p.Value;
							break;
						case "PlatformId":
							Cpu = p.Value;
							break;
						case "ProductLanguage":
							ProductLanguage = p.Value;
							break;
					}

				//Now try to apply transform and get its product code list after transform
				TransformProductCodes = MsiHelper.GetTransformProductCode(FullPath);
				PackageCode = qData.SummaryInfo.RevisionNumber;

				//Now to read File list
				foreach (var f in qData.Files)
				{
					var names = f.FileName.Split('|');
					if (names.Length > 1)
					{
						if (!string.IsNullOrEmpty(names[1]))
							Files.Add(names[1]);
					}
					else
					{
						Files.Add(f.FileName);
					}
				}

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

				//Now read regitry keys
				/*
				     if is is "*" The key is to be created, if absent, when the component is installed. Additionally, the key is to be deleted, if present, with all of its values and subkeys, when the component is uninstalled.
				     */
				//only read those whose name is "*" which means the setup owns this key excusivlly
				//we cannot delete the key shared with others, say, setup add things under key created by others


				//some msi doesn't have registry

				try
				{
					foreach (var r in qData.Registries)
					{
						var smr = new MsiRegistry
						{
							Root = (int)r.Root,
							Key = r.Key,
							Name = r.Name,
							Value = r.Value
						};

						MsiRegistries.Add(smr);
					}
				}
				catch (Exception ex)
				{
					Logger.LogError("MsiPackage:qData.Registries:\n" + ex.Message);
				}
			}
			else
			{
				throw new InvalidDataException("[" + msiFile + "]The file doesn't have msi extension!");
			}
		}
		catch (Exception ex)
		{
			Logger.LogError("MsiPackage:" + ex.Message);

			FailedPackage = true;
		}
	}
}