using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WixToolset.Dtf.WindowsInstaller;

namespace FixMissingMSI;

public enum CacheFileStatus
{
	Ok,
	Mismatched,
	Missing,
	Empty,
	Fixed
}

public static class MyData
{
	public delegate void CallbackDoneFunc();

	public delegate void CallbackProgressFunc(string info);

	//this is for the cross UI thread
	public static SortableBindingList<MyRow> Rows = new();


	public static int Index;
	public static List<MsiMspPackage> SourcePkgs = new();
	public static CallbackProgressFunc UpdateUi;
	public static CallbackDoneFunc DoneCallBack;
	public static CallbackDoneFunc DoneCallBackLast;

	public static string SetupSource = "";
	public static string FilterString = "SQL";
	public static bool IsFilterOn = true;

	public static DataGridView DataGridV;

	public static void Init(DataGridView gdv, CallbackProgressFunc fn, CallbackDoneFunc done, CallbackDoneFunc last)
	{
		gdv.ReadOnly = true;
		gdv.AllowUserToAddRows = false;
		gdv.AllowUserToDeleteRows = false;

		UpdateUi = fn;
		DoneCallBack = done;
		DoneCallBackLast = last;
		DataGridV = gdv;
	}

	private static void SetDataSource(SortableBindingList<MyRow> newRows)
	{
		var source = new BindingSource(newRows, null);
		DataGridV.DataSource = source;
	}

	public static void RemoveDataSource()
	{
		var emptyRows = new SortableBindingList<MyRow>();
		var source = new BindingSource(emptyRows, null);
		DataGridV.DataSource = source;
	}

	public static void SetRow()
	{
		SetDataSource(Rows);
	}

	/// <summary>
	///     show only those missing/mismatched rows
	/// </summary>
	public static void SetFilter(DataGridView gdv)
	{
		UpdateUi("Filtering result set...");
		var filteredRows
			= new SortableBindingList<MyRow>(Rows.Where(r => r.Status != CacheFileStatus.Ok).ToList());

		SetDataSource(filteredRows);

		UpdateUi("");
	}

	public static void RemoveFilter(DataGridView gdv)
	{
		UpdateUi("Display all results...may take minutes...");
		SetDataSource(Rows);
		UpdateUi("");
	}

	private static void AddRow(ProductInstallation p)
	{
		var r = new MyRow(p);
		Rows.Add(r);
		Logger.LogMsg(r.ToString());

		try
		{
			var patches = PatchInstallation.GetPatches(null, p.ProductCode, null, UserContexts.All, PatchStates.All);


			foreach (var patch in patches)
			{
				var patchRow = new MyRow(patch);
				Rows.Add(patchRow);
				Logger.LogMsg(patchRow.ToString());
			}
		}
		catch (Exception ex)
		{
			Logger.LogError("AddRow:" + ex.Message);
		}
	}


	public static void ScanSetupMedia()
	{
		var setupSource = SetupSource;
		SourcePkgs.Clear();
		SourcePkgs = MsiMspPackage.ScanSetupMedia(setupSource);
	}

	public static void ScanProducts()
	{
		//clear the row first
		Rows.Clear();
		Index = 1;
		Logger.LogMsg("Scan Installed Products/Patches based on MSI/MSP from setup source:\"" + SetupSource + "\"");

		UpdateUi("GetInstalledProducts...");
		var ps = MsiHelper.GetInstalledProducts();


		var k = 0;
		var t = ps.Count();
		foreach (var p in ps)
		{
			UpdateUi("Checking (" + ++k + "/" + t + ") " + p.ProductName);
			try
			{
				if (IsFilterOn && FilterString != "")
				{
					if (!string.IsNullOrEmpty(p.ProductName))
						if (p.ProductName.Contains(FilterString))
						{
							AddRow(p);
							UpdateUi(p.ProductName + " added.");
						} // if (!String.IsNullOrEmpty(p.ProductName))
				} //filtered on
				else //otherwise add every product
				{
					AddRow(p);
					UpdateUi(p.ProductName + " added.");
				}
			}
			catch (Exception e)
			{
				Logger.LogError("ScanWithSQLSetupSource:ProductCode" + p.ProductCode + " " + e.Message);
			}
		}

		Logger.LogMsg("Installed Products/Patches scan found: " + Rows.Count + " items.");
		DoneCallBack();
	} //ScanWithoutSQLSetupSource

	public static void AfterDone()
	{
		if (SetupSource != "") ScanSetupMedia();
		AddMsiMspPackageFromLastUsedSource();

		// According to recent change, the boot strap cache is no longer valid to copy to c:\windows\installer folder.
		//
		//AddMsiMspPackageFromSQLBootstrapCache();

		UpdateFixCommand();

		DoneCallBackLast();
	}

	private static void AddMsiMspPackageFromLastUsedSource()
	{
		Logger.LogMsg("Add msi/msp packages from LastUsedSource...");
		UpdateUi("Add msi/msp packages from LastUsedSource,may take minutes...");
		var i = 0;
		var j = 0;
		foreach (var r in Rows)
			try
			{
				if (string.IsNullOrEmpty(r.LastUsedSource)) continue;
				j++;
				var path = Path.Combine(r.LastUsedSource, r.PackageName);
				UpdateUi("Checking (" + j + ") " + path);
				if (File.Exists(path))
				{
					Logger.LogMsg(j + " [Found]" + path);
					var pkg = new MsiMspPackage(path);
					if (!pkg.FailedPackage)
						SourcePkgs.Add(new MsiMspPackage(path));
					i++;
				}
				else
				{
					Logger.LogMsg(j + " [Not Found]" + path);
				}
			}
			catch (Exception ex)
			{
				Logger.LogError("AddMsiMspPackageFromLastUsedSource:" + ex);
			}

		Logger.LogMsg("Total " + i + " packages from LastUsedSource added.");
		UpdateUi("Total " + i + " packages from LastUsedSource added.");
	}

	public static string FindMsi(string productName, string pkgName, string pcode, string version, string pkgCode)
	{
		foreach (var pkg in SourcePkgs)
			if ( //pkg.ProductCode == pcode --Cannot compare product code since transform could be applied, which means product code installed is not the same as the one in msi package
			    pkg.MsiMspFileName.ToUpper() == pkgName.ToUpper()
			    //cannot compare version. for example, for sp1, its version is changed, different from RTM version
			    // && pkg.ProductVersion == version
			    //cannot compare product name as well. sp1/sp2 could change it.
			    // && pkg.ProductName == productName
			    //Its package code should be matched
			    && pkg.PackageCode == pkgCode
			   )
			{
				Logger.LogMsg("[Found missing MSI]" + pkg.FullPath);
				UpdateUi("[Found missing MSI]" + pkg.FullPath);
				return pkg.FullPath;
			}

		Logger.LogMsg("[Missing MSI not found]" + pkgName);
		UpdateUi("[Missing MSI not found]" + pkgName);
		return null;
	}


	public static string FindMsp(string displayName, string pkgName, string patchCode)
	{
		foreach (var pkg in SourcePkgs)
			if (pkg.IsMsp
			    //  && pkg.ProductName == displayName //remark this, use patch code and package name is good enough.
			    && pkg.MsiMspFileName.ToUpper() == pkgName.ToUpper()
			    && pkg.PatchCode == patchCode
			   )

			{
				Logger.LogMsg("[Missing MSP found]" + pkg.FullPath);
				UpdateUi("[Missing MSP found]" + pkg.FullPath);
				return pkg.FullPath;
			}

		Logger.LogMsg("[Missing MSP not found]" + pkgName);
		return null;
	}


	public static void UpdateFixCommand()
	{
		BindingList<MyRow> rws = Rows;
		Logger.LogMsg("UpdateFixCommand...");
		UpdateUi("UpdateFixCommand...");
		var cnt = 0;
		foreach (var r in rws)
		{
			UpdateUi("UpdateFixCommand " + cnt);
			cnt++;
			if (r.Status == CacheFileStatus.Missing || r.Status == CacheFileStatus.Mismatched)
			{
				if (r.IsPatch)
				{
					var matchedFile = FindMsp(r.ProductName, r.PackageName, r.PatchCode);
					if (!string.IsNullOrEmpty(matchedFile))
					{
						r.FixCommand = "COPY \"" + matchedFile + "\" \"C:\\WINDOWS\\INSTALLER\\" + r.CachedMsiMsp +
						               "\"";
						Logger.LogMsg("[FixCommand]" + r.FixCommand);
					}
				}
				else
				{
					var matchedFile = FindMsi(r.ProductName, r.PackageName, r.ProductCode, r.ProductVersion,
						r.PackageCode);
					if (!string.IsNullOrEmpty(matchedFile))
					{
						r.FixCommand = "COPY \"" + matchedFile + "\" \"C:\\WINDOWS\\INSTALLER\\" + r.CachedMsiMsp +
						               "\"";
						Logger.LogMsg("[FixCommand]" + r.FixCommand);
					}
				}
			}
		}

		UpdateUi("UpdateFixCommand done.");
		Logger.LogMsg("UpdateFixCommand done.");
	}
} //public class myDAta