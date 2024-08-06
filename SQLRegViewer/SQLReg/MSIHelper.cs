using System;
using System.Collections.Generic;
using WixToolset.Dtf.WindowsInstaller;
using WixToolset.Dtf.WindowsInstaller.Linq;

namespace SQLReg;

public static class MsiHelper
{
	public static string[] SqlRuns =
	{
		":SqlRun01.mst", ":SqlRun02.mst", ":SqlRun03.mst", ":SqlRun04.mst", ":SqlRun05.mst", ":SqlRun06.mst",
		":SqlRun07.mst", ":SqlRun08.mst", ":SqlRun09.mst", ":SqlRun10.mst",
		":SqlRun11.mst", ":SqlRun12.mst", ":SqlRun13.mst", ":SqlRun14.mst", ":SqlRun15.mst", ":SqlRun16.mst",
		":SqlRun17.mst", ":SqlRun18.mst", ":SqlRun19.mst", ":SqlRun20.mst",
		":SqlRun21.mst", ":SqlRun22.mst", ":SqlRun23.mst", ":SqlRun24.mst", ":SqlRun25.mst", ":SqlRun26.mst",
		":SqlRun27.mst", ":SqlRun28.mst", ":SqlRun29.mst", ":SqlRun30.mst",
		":SqlRun31.mst", ":SqlRun32.mst", ":SqlRun33.mst", ":SqlRun34.mst", ":SqlRun35.mst", ":SqlRun36.mst",
		":SqlRun37.mst", ":SqlRun38.mst", ":SqlRun39.mst", ":SqlRun40.mst",
		":SqlRun41.mst", ":SqlRun42.mst", ":SqlRun43.mst", ":SqlRun44.mst", ":SqlRun45.mst", ":SqlRun46.mst",
		":SqlRun47.mst", ":SqlRun48.mst", ":SqlRun49.mst", ":SqlRun50.mst"
	};


	//Try to apply transform to msi package and return a list of product codes
	public static HashSet<string> GetTransformProductCode(string msi)
	{
		var productCodes = new HashSet<string>();

		using var db = new QDatabase(msi, DatabaseOpenMode.ReadOnly);
		Logger.LogMsg("******" + msi);
		try
		{
			var cnt = 0;
			foreach (var run in SqlRuns)
			{
				db.ApplyTransform(run, (TransformErrors)319);
				cnt++;
				//example:
				//"SELECT `Table`, `Column`, `Row`, `Data`, `Current` FROM `_TransformView`";
				//table="Property",Column="Value",Row="SqlRun",Data="SqlRun01.mst",Current="SqlRun00"
				//table="Property",Column="Value",Row="ProductCode",Data="{C2D85992-11D5-4BC8-A8BF-77B6749FA9AC}",Current="{18B3B793-092C-4D03-BD6B-D388676CA997}"
				var sqlSelectString = "SELECT `Table`, `Column`, `Row`, `Data`, `Current` FROM `_TransformView`";
				var codeStr = sqlSelectString + " WHERE Row='ProductCode' ";

				var ts = db.ExecuteQuery(codeStr);

				if (ts.Count == 5)
				{
					var productCode = ts[3].ToString();
					productCodes.Add(productCode);
					//Logger.LogMsg("ApplyTransform:ProductCode=" + productCode);
				}
			}

			Logger.LogMsg("ApplyTransform to \"" + msi + "\",Count:" + cnt + " ");
		}
		catch (Exception ex)
		{
			//it is warning instead of error, some msi doesn't have transform
			Logger.LogWarning("ApplyTransform:\"" + msi + "\":" + ex.Message);
		}

		return productCodes;
	}

	public static string Get(string msi, string name)
	{
		using var db = new QDatabase(msi, DatabaseOpenMode.ReadOnly);
		return db.ExecuteScalar("SELECT `Value` FROM `Property` WHERE `Property` = '{0}'", name) as string;
	}
}