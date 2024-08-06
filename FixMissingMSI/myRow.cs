using System;
using System.IO;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace FixMissingMSI;

public class MyRow
{
	public bool IsPatch;

	/// <summary>
	///     Add row for MSI package
	/// </summary>
	/// <param name="p"></param>
	public MyRow(ProductInstallation p)
	{
		Index = MyData.Index++;
		try
		{
			ProductVersion = p.ProductVersion.ToString();
			if (!string.IsNullOrEmpty(p.AdvertisedPackageCode)) PackageCode = p.AdvertisedPackageCode;
			var stat = CacheFileStatus.Missing;
			if (!string.IsNullOrEmpty(p.LocalPackage))
			{
				CachedMsiMsp = Path.GetFileName(p.LocalPackage);
				if (File.Exists(p.LocalPackage))
				{
					try
					{
						var ver = MsiHelper.Get(p.LocalPackage, "ProductVersion");
						CachedMsiMspVersion = ver;
						var cachedPackageCode = MsiHelper.GetRevisionNumber(p.LocalPackage);
						if (!string.IsNullOrEmpty(cachedPackageCode) && !string.IsNullOrEmpty(PackageCode))
						{
							if (string.Compare(PackageCode, cachedPackageCode, StringComparison.Ordinal) != 0)
							{
								stat = CacheFileStatus.Mismatched;
								Comment = "Package code doesn't matched. cached file has package code:" +
								          cachedPackageCode + ", but Installer expected:" + PackageCode;
							}
						}
						else
						{
							if (string.IsNullOrEmpty(cachedPackageCode) || string.IsNullOrEmpty(PackageCode))
							{
								stat = CacheFileStatus.Mismatched;
								Comment = "At least one of the package codes is null. cached file has package code:" +
								          cachedPackageCode + ", Installer one:" + PackageCode;
							}
						}
					}
					catch (Exception ex)
					{
						stat = CacheFileStatus.Mismatched;
						Comment = ex.Message;
						Logger.LogError("[Mismatched MSI check failed]" + p.LocalPackage + " \n" + ex.Message);
					}

					if (stat != CacheFileStatus.Mismatched) stat = CacheFileStatus.Ok;
				}
				else
				{
					stat = CacheFileStatus.Missing;
					Comment = p.LocalPackage + " doesn't exist.";
				}
			}
			else
			{
				stat = CacheFileStatus.Empty;
			}

			Status = stat;

			if (p.SourceList != null)
			{
				PackageName = p.SourceList.PackageName;
				LastUsedSource = p.SourceList.LastUsedSource;
			}

			InstallDate = p.InstallDate;
			InstallSource = p.InstallSource;
			IsAdvertised = p.IsAdvertised.ToString();
			ProductCode = p.ProductCode;
			ProductName = p.ProductName;
			Publisher = p.Publisher;
		}
		catch (Exception e)
		{
			Logger.LogError("myRow:ProductInstallation:" + e.Message);
		}
	}

	/// <summary>
	///     Add row for MSP package
	/// </summary>
	/// <param name="p"></param>
	public MyRow(PatchInstallation p)
	{
		Index = MyData.Index++;
		try
		{
			if (!string.IsNullOrEmpty(p.PatchCode)) PatchCode = p.PatchCode;
			var stat = CacheFileStatus.Missing;
			if (!string.IsNullOrEmpty(p.LocalPackage))
			{
				if (File.Exists(p.LocalPackage))
				{
					try
					{
						var cachePatchCode = MsiHelper.GetRevisionNumber(p.LocalPackage);
						if (!string.IsNullOrEmpty(cachePatchCode) && !string.IsNullOrEmpty(PatchCode))
						{
							if (string.Compare(PatchCode, cachePatchCode, StringComparison.Ordinal) != 0)
							{
								stat = CacheFileStatus.Mismatched;
								Comment = "Patch code doesn't matched. cached file has package code:" + cachePatchCode +
								          ", but Installer expected:" + PatchCode;
							}
						}
						else
						{
							if (string.IsNullOrEmpty(cachePatchCode) || string.IsNullOrEmpty(PatchCode))
							{
								stat = CacheFileStatus.Mismatched;
								Comment = "At least one of the patch codes is null. cached file has package code:" +
								          cachePatchCode + ", Installer one:" + PatchCode;
							}
						}
					}
					catch (Exception ex)
					{
						stat = CacheFileStatus.Mismatched;
						Comment = ex.Message;
						Logger.LogError("[Mismatched MSP check failed]" + p.LocalPackage + " \n" + ex.Message);
					}

					if (stat != CacheFileStatus.Mismatched) stat = CacheFileStatus.Ok;
				}
				else
				{
					stat = CacheFileStatus.Missing;
					Comment = p.LocalPackage + " doesn't exist";
				}
			}
			else
			{
				stat = CacheFileStatus.Empty;
			}

			Status = stat;

			if (p.SourceList != null)
			{
				PackageName = p.SourceList.PackageName;
				LastUsedSource = p.SourceList.LastUsedSource;
			}

			InstallDate = p.InstallDate;
			ProductCode = p.ProductCode;
			ProductName = p.DisplayName;
			IsPatch = true;

			if (!string.IsNullOrEmpty(p.LocalPackage))
			{
				CachedMsiMsp = Path.GetFileName(p.LocalPackage);
				if (File.Exists(p.LocalPackage))
				{
					using var db = new QDatabase(p.LocalPackage, DatabaseOpenMode.ReadOnly);
					try
					{
						CachedMsiMspVersion =
							db.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'",
								"PatchVersion") as string;
					}
					catch
					{
					}

					try
					{
						PatchBaselineVersion =
							db.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'",
								"BaselineVersion") as string;
					}
					catch
					{
					}

					try
					{
						MoreInfoUrl =
							db.ExecuteScalar("SELECT `Value` FROM `MsiPatchMetadata` WHERE `Property` = '{0}'",
								"MoreInfoURL") as string;
					}
					catch
					{
					}
				}
			}
		}
		catch (Exception e)
		{
			Logger.LogError("myRow:patch:" + e.Message);
		}
	}

	public MyRow(CacheFileStatus status, string nm, string ver, string pn)
	{
		Status = status;
		PackageName = nm;
		ProductVersion = ver;
		ProductName = pn;
	}

	public int Index { get; set; }
	public CacheFileStatus Status { get; set; }
	public string PackageName { get; set; }
	public string CachedMsiMsp { get; set; }
	public string CachedMsiMspVersion { get; set; }
	public string ProductVersion { get; set; }
	public string PatchBaselineVersion { get; set; }
	public string ProductName { get; set; }
	public string ProductCode { get; set; }
	public string PackageCode { get; set; } //for MSI
	public string PatchCode { get; set; } //For msp
	public string LastUsedSource { get; set; }
	public string IsAdvertised { get; set; }
	public string Publisher { get; set; }
	public DateTime InstallDate { get; set; }
	public string InstallSource { get; set; }
	public string MoreInfoUrl { get; set; }
	public string FixCommand { get; set; }
	public string Comment { get; set; }

	public override string ToString()
	{
		var s = "\"" + Index + "\"";
		s = s + "\"" + Status + "\"";
		if (!string.IsNullOrEmpty(PackageName)) s = s + ",\"" + PackageName + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(CachedMsiMsp)) s = s + ",\"" + CachedMsiMsp + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(CachedMsiMspVersion)) s = s + ",\"" + CachedMsiMspVersion + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(ProductVersion)) s = s + ",\"" + ProductVersion + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(ProductName)) s = s + ",\"" + ProductName + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(ProductCode)) s = s + ",\"" + ProductCode + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(LastUsedSource)) s = s + ",\"" + LastUsedSource + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(IsAdvertised)) s = s + ",\"" + IsAdvertised + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(Publisher)) s = s + ",\"" + Publisher + "\"";
		else s += ",\"\"";

		s = s + ",\"" + InstallDate + "\"";

		if (!string.IsNullOrEmpty(InstallSource)) s = s + ",\"" + InstallSource + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(PatchBaselineVersion)) s = s + ",\"" + PatchBaselineVersion + "\"";
		else s += ",\"\"";

		if (!string.IsNullOrEmpty(MoreInfoUrl)) s = s + ",\"" + MoreInfoUrl + "\"";
		else s += ",\"\"";

		return s;
	}
}