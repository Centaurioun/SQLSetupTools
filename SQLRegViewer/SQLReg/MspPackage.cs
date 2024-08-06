using System;
using System.IO;
using System.Xml.Serialization;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace SQLReg;

[XmlRoot("MspPackage", IsNullable = false)]
public class MspPackage
{
	[XmlAttribute("BaselineVersion")] public string BaselineVersion = ""; //For msp

	[XmlAttribute("Description")] public string Description;

	[XmlAttribute("DisplayName")] public string DisplayName;


	[XmlAttribute("failedPackage")] public bool FailedPackage;

	[XmlAttribute("FullPath")] public string FullPath;

	[XmlAttribute("KBArticle")] public string KbArticle = "";

	[XmlAttribute("MoreInfoURL")] public string MoreInfoUrl;

	[XmlAttribute("PackageName")] public string PackageName;

	[XmlAttribute("PatchCode")] public string PatchCode = "";

	[XmlAttribute("PatchFamily")] public string PatchFamily;

	[XmlAttribute("PatchVersion")] public string PatchVersion; //if msp it is PatchVersion

	[XmlAttribute("TargetProductName")] public string TargetProductName = "";

	[XmlAttribute("Targets")] public string Targets;

	public MspPackage()
	{
	}

	public MspPackage(string mspFile)
	{
		PackageName = Path.GetFileName(mspFile);
		FullPath = mspFile;

		try
		{
			//Note:have to use using to open the Qdatabase otherwise will get error 110
			//if open a few msi/msp:
			// QDatabase not able to open file name in uppper case. so lower case to open it.
			using var qData = new QDatabase(mspFile, DatabaseOpenMode.ReadOnly);
			if (mspFile.ToUpper().EndsWith(".MSP"))
			{
				var tbl = qData.Tables["MsiPatchMetadata"];

				if (tbl != null)
				{
					var props = qData.ExecuteStringQuery("SELECT `Property`,`Value` FROM `MsiPatchMetadata`");


					for (var i = 0; i < props.Count - 1; i++)
					{
						var prop = props[i];
						switch (prop)
						{
							case "DisplayName":
								DisplayName = props[i + 1];
								break;
							case "PatchVersion":
								PatchVersion = props[i + 1];
								break;
							case "BaselineVersion":
								BaselineVersion = props[i + 1];
								break;
							case "TargetProductName":
								TargetProductName = props[i + 1];
								break;
							case "MoreInfoURL":
								MoreInfoUrl = props[i + 1];
								break;
							case "KBArticle":
								KbArticle = props[i + 1];
								break;
							case "Description":
								Description = props[i + 1];
								break;
						}
					}
				}


				PatchCode = qData.SummaryInfo.RevisionNumber;
				Targets = qData.SummaryInfo.Template;
			}

			else
			{
				throw new InvalidDataException("Invalid file name:" + mspFile);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError("MspPackage:" + ex.Message);

			FailedPackage = true;
		}
	}
}