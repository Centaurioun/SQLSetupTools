namespace SQLReg.Analysis;

public static class Uninstall
{
	public static void Add()
	{
		var sumSqlProduct = Controller.SumSqlProduct;


		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall
		/****************************************************************************************************/

		string[] hives = { "", "\\Wow6432Node" };
		Controller.UpdateProgress(@"Analyzing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
			true);
		var cnt = 0;

		foreach (var hiveRoot in hives)
		{
			if (!RegHelper.IsKeyExist(@"HKEY_LOCAL_MACHINE\SOFTWARE" + hiveRoot +
			                          @"\Microsoft\Windows\CurrentVersion\Uninstall"))
				continue;

			var reghive = new RegHive(@"HKEY_LOCAL_MACHINE\SOFTWARE" + hiveRoot +
			                          @"\Microsoft\Windows\CurrentVersion\Uninstall");

			//first, check product code
			//using regKeys instead subkeys

			foreach (var rk in reghive.RegKeys)
			{
				var reg = rk.Path;
				var leaf = rk.Leaf;
				var code = Utility.ConvertGuid2CompressedRegistryStyle(leaf);


				if (!string.IsNullOrEmpty(code))
				{
					if (Installer.FoundCompressedProductCodes.Contains(code)
					    || sumSqlProduct.CompressedProductCodes.Contains(code)
					   )
					{
						if (!Controller.SqlRegKeys.ContainsKey(reg))
						{
							cnt++;
							Controller.SqlRegKeys.Add(reg,
								new Reason(SourceType.Uninstall, code, "Uninstall:Product Code:" + code, true));
						}

						Installer.FoundCompressedProductCodes.Add(code);
					}
				} //if it is GUID
				else //If it is KB article?
				{
					if (sumSqlProduct.KbArticles.Contains(leaf))
					{
						if (!Controller.SqlRegKeys.ContainsKey(reg))
						{
							cnt++;
							Controller.SqlRegKeys.Add(reg,
								new Reason(SourceType.FromMsiKbArticle, leaf, "Uninstall:Product Code:" + leaf, true));
						}
					}
					else //sometimes the meta is outdated so check more:

					{
						//If the key has SQLProductPatchFamilyCode && ProductId="SQLxxx", or ProductId="SQL2008", it is SQL patch key

						if (rk.Properties.ContainsKey("SQLProductPatchFamilyCode")
						    && rk.Properties.ContainsKey("ProductId")
						    && rk.Properties["ProductId"][1].StartsWith("SQL")
						   )
						{
							//it is SQL patch key
							if (!Controller.SqlRegKeys.ContainsKey(reg))
							{
								cnt++;
								Controller.SqlRegKeys.Add(reg,
									new Reason(SourceType.Uninstall, "SQLProductPatchFamilyCode",
										"Uninstall:SQLProductPatchFamilyCode", true));
							}
						}


						else if (
							rk.Properties.ContainsKey("ProductId")
							&& rk.Properties["ProductId"][1].StartsWith("SQL2008")
						)
						{
							//it is SQL patch key
							if (!Controller.SqlRegKeys.ContainsKey(reg))
							{
								cnt++;
								Controller.SqlRegKeys.Add(reg,
									new Reason(SourceType.Uninstall, "ProductId", "ProductId=SQL2008", true));
							}
						}
						else if (rk.Leaf.StartsWith("Microsoft SQL Server"))
						{
							if (!Controller.SqlRegKeys.ContainsKey(reg))
							{
								cnt++;
								Controller.SqlRegKeys.Add(reg,
									new Reason(SourceType.Uninstall, "Microsoft SQL Server",
										"It starts with \"Microsoft SQL Server\".", true));
							}
						}
					}
				}
			}
		} //hiveRoot


		Controller.UpdateProgress("Uninstall Add keys:" + cnt, true);
	}
}