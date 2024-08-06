using System;
using System.Collections.Generic;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace FixMissingMSI;

public static class MsiHelper
{
	public static IEnumerable<ProductInstallation> GetInstalledProducts()
	{
		//List<string> products = new List<string>();

		return ProductInstallation.GetProducts(null, null, UserContexts.All);
	}


	public static string Get(string msi, string name)
	{
		using var db = new QDatabase(msi, DatabaseOpenMode.ReadOnly);
		return db.ExecuteScalar("SELECT `Value` FROM `Property` WHERE `Property` = '{0}'", name) as string;
	}

	public static string GetRevisionNumber(string msimsp)
	{
		try
		{
			using var db = new QDatabase(msimsp, DatabaseOpenMode.ReadOnly);
			return db.SummaryInfo.RevisionNumber;
		}
		catch (Exception ex)
		{
			Logger.LogError("GetRevisionNumber:" + ex.Message);
		}

		return "";
	}
}