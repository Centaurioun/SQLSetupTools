using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using SQLReg.Analysis;

namespace SQLReg;

public enum SourceType
{
	ComClass,
	FromMsi,
	FromMsiFile,
	FromMsiPackageName,
	FromMsiPackageCode,
	FromMsiTargetProductName,
	FromMsiKbArticle,

	InstallerProductCode,
	InstallerPatchCode,
	InstallerComponent,
	InstallerUpgradeCode,
	KnownKey,
	Service,
	Uninstall
}

public class Reason
{
	public bool Cleanable;
	public string Comment;
	public SourceType St;
	public string Tag;

	public Reason(SourceType st0, string tag0, string comment0 = "", bool canClean = false)
	{
		St = st0;
		Comment = comment0;
		Tag = tag0;
		Cleanable = canClean;
	}
}

public static class Controller
{
	public delegate void CallbackDoneBgFunc();

	public delegate void CallbackDoneFunc();

	public delegate void CallbackProgressFunc(string info);

	public static TreeNode RootNode;
	public static TreeNode RootNodeBig;

	private static CallbackProgressFunc _updateUi;
	public static CallbackDoneFunc DoneCallBack;
	public static CallbackDoneBgFunc DoneBgCallBack;


	// public static List<SQLProduct> sqlProducts = new List<SQLProduct>();
	//All found SQL server  related keys
	//  public static HashSet<String> sqlRegKeys = new HashSet<string>();
	public static Dictionary<string, Reason> SqlRegKeys = new();

	//this record why the key is in sqlRegKeys
	//public static Dictionary<string, Reason> keyReason = new Dictionary<string, Reason>();


	//this registry is related to SQL product but cannot be delete because i don't know whether SQL exclusively owns it
	//or not, for example, from MSI, if name!="*", then i will add it to this collection
	//  public static HashSet<String> sqlRegKeys_Shared = new HashSet<string>();
	//we have cleanable in reason object, so we can remove this sqlRegKeys_Shared object

	public static string SqlSetupSource = "";
	public static string LastSqlSetupSource = "";

	public static bool ShowWarning = true;

	public static SqlProductSum SumSqlProduct;

	//  public static List<SQLProduct> products = new List<SQLProduct>();
	public static SqlProductSum SumFromSetupSrc;
	public static string CachedMetaDataFile = null;

	public static Dictionary<string, RegHive> RegHives = new();


	public static Dictionary<string, SubKey> BigKeys = new()
	{
		{ @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Components", null }
	};

	public static List<Thread> BigThreads = new();
	public static List<Thread> NormalThreads = new();
	public static bool ShouldAbort = false;

	public static void Init(CallbackProgressFunc fn, CallbackDoneFunc done, CallbackDoneBgFunc bgDone)
	{
		_updateUi = fn;
		DoneCallBack = done;

		RootNode = new TreeNode("Computer-" + Environment.MachineName)
		{
			Name = "Computer-" + Environment.MachineName
		};
		RootNode.Expand();

		RootNodeBig = new TreeNode("Computer-" + Environment.MachineName)
		{
			Name = "Computer-" + Environment.MachineName
		};


		DoneBgCallBack = bgDone;
		//test();
	}


	public static void UpdateProgress(string msg, bool writeToLogFile = false)
	{
		_updateUi(msg);
		if (writeToLogFile) Logger.LogMsg(msg);
	}

	public static void LoadSqlProductFromSetupSrc()
	{
		LastSqlSetupSource = SqlSetupSource;
		//  string path = @"D:\SETUP Media\2016";
		//  path = @"\\sqlbuilds\Released\SQLServer2016\RTM\13.0.1601.5\release\editions\SQLFull_CHS";
		UpdateProgress("Scanning MSI/MSP packages from:" + SqlSetupSource, true);
		//   SQLProduct sql2016 = new SQLProduct("SQL2016", SQLSetupSource);
		//  sqlProducts.Add(sql2016);

		var folder = Utility.CleanFileName(SqlSetupSource);

		if (folder.Length > 20) folder = folder.Substring(0, 10) + "..." + folder.Substring(folder.Length - 10);

		var name = "Cached_" + folder + DateTime.Now.ToString("_yyyy-MM-dd_HH_mm_ss");

		var sql = new SqlProduct(name, SqlSetupSource);


		try
		{
			//Save it temp folder so that we can copy it to data folder.
			var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
			path = Path.Combine(path, "Cache");
			if (!Directory.Exists(path)) Directory.CreateDirectory(path);
			SumFromSetupSrc = new SqlProductSum(name, SqlSetupSource, "By SQLMsiMspScan.");
			SumFromSetupSrc.InitOrAddHashSet(sql);
			var file = Path.Combine(path, name + ".sum.xml");
			var content = SumFromSetupSrc.DataContractSerializeToXml();
			File.WriteAllText(file, content);
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.Message);
		}
	}


	//load processed data from PreData folder
	public static SqlProductSum LoadSqlProductFromMetaData()
	{
		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
		path = Path.Combine(path, "MetaData");
		if (!Directory.Exists(path))
		{
			Logger.LogMsg("[LoadSQLProductFromMetaData]Data folder doesn't exist:" + path);
			return null;
		}

		UpdateProgress("Loading MSI/MSP meta data from:" + path + ", may take minutes...", true);

		var xmlFiles = Utility.GetFilesFromFolder(path, new[] { "*.xml" });
		var totalSum = new SqlProductSum("All-Pre-Sum", "Pre-MetaData", "Merge All sum in predata folder into one");
		foreach (var f in xmlFiles)
			try
			{
				UpdateProgress(
					"Reading MSI/MSP meta data from pre-processed data:" + Path.GetFileName(f) +
					", may take minutes...", true);
				var sum = OutputProcessor.DataContractDeSerializeToXml<SqlProductSum>(f);
				totalSum.AddProductSum(sum);
			}
			catch (Exception ex)
			{
				Logger.LogError("[LoadSQLProductFromMetaData]:" + ex.Message);
			}

		return totalSum;
	}


	public static void GenerateRegNodes()
	{
		UpdateProgress("Generating treeview nodes from sqlRegKeys:" + SqlRegKeys.Keys.Count + " keys...", true);

		RootNode.Nodes.Clear();
		RegNode.NodesList.Clear();
		var cnt = 0;
		var keys = SqlRegKeys.Keys.OrderBy(p => p).ToList(); //sort them to avoid the treeview node sorter.
		foreach (var regkey in keys)
		{
			// HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Microsoft SQL Server
			if (cnt % 500 == 0)
			{
				UpdateProgress("Processing " + regkey);
				//If closing
				if (ShouldAbort) return;
			}

			cnt++;

			RegNode.AddKey(RootNode, regkey);
		}
	}


	public static List<Thread> LoadRegHives()
	{
		var keys = new Dictionary<string, SubKey>
		{
			//this one will be lazy loaded
			//   {@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Components",null },

			{ @"HKEY_CLASSES_ROOT\Installer\Products", new SubKey("SourceList", "PackageName") },
			{ @"HKEY_CLASSES_ROOT\Installer\Patches", new SubKey("SourceList", "PackageName") },
			{ @"HKEY_CLASSES_ROOT\Installer\Dependencies", null },
			{ @"HKEY_CLASSES_ROOT\Installer\Features", null },
			{ @"HKEY_CLASSES_ROOT\Installer\UpgradeCodes", null },
			{
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Products",
				null
			},
			{
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Patches",
				null
			},

			{ @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UpgradeCodes", null },

			//COM+ related
			{ @"HKEY_CLASSES_ROOT\Wow6432Node\CLSID", new SubKey("InProcServer32", "") },
			{ @"HKEY_CLASSES_ROOT\CLSID", new SubKey("InProcServer32", "") },
			{ @"HKEY_CLASSES_ROOT\Wow6432Node\TypeLib", null },
			{ @"HKEY_CLASSES_ROOT\TypeLib", null },
			{ @"HKEY_CLASSES_ROOT\Wow6432Node\Interface", null },
			{ @"HKEY_CLASSES_ROOT\Interface", null }
		};

		var threads = new List<Thread>();
		foreach (var kv in keys)
		{
			var lrh = new LoadRegHive(kv.Key, kv.Value);
			var th = new Thread(lrh.Load);
			th.Start();
			threads.Add(th);
		}

		return threads;
	}

	public static void ScanSqlRegistry()
	{
		UpdateProgress("Scan starts...", true);

		// var m=LoadSQLProductFromPreData();
		//  m.name = "SQL2008-2017RTM_AllLang";
		//  m.source = "";
		//  m.SaveData("SQL2008-2017RTM_AllLang", @"c:\temp\SQL2008-SQL2017_AllLang.sum.xml");

		////  LoadSQLProductFromSetupSrc();


		if (SumSqlProduct != null) SumSqlProduct.Reset();

		//  SQLProduct sql = new SQLProduct("SQL2012", @"D:\SETUP Media\2016\2016 SQLFull_ENU"); 
		// SQLProduct sql = new SQLProduct("SQL2012", @"\\shlabprod01\Products\Applications\Server\SQL\SQL Server 2012\SQLFULL");
		//    string data = OutputProcessor.SerializeToXML<SQLProduct>(sql);
		/*
		string f = @"c:\temp\SQL2016RTM_ENU.xml";
		//  File.WriteAllText(f, data);
		SQLProduct sql0 = new SQLProduct(f);
		sqlProducts.Add(sql0);
		*/

		Thread sourceTd = null;
		if (SqlSetupSource != "")
		{
			sourceTd = new Thread(LoadSqlProductFromSetupSrc);
			sourceTd.Start();
		}


		//start thread to load registry keys first.
		RegHives.Clear();
		NormalThreads = LoadRegHives();

		//and also load big Items
		BigThreads = LoadBigItems();

		//Load pre-processed data;
		SumSqlProduct = LoadSqlProductFromMetaData();

		if (!string.IsNullOrEmpty(CachedMetaDataFile)) SumSqlProduct.AddProductSumFromFile(CachedMetaDataFile);

		if (sourceTd != null) sourceTd.Join();


		//Time to merge it.
		if (SumFromSetupSrc != null) SumSqlProduct.AddProductSum(SumFromSetupSrc);

		////Now need to add products to gProduct
		//foreach (SQLProduct sql in Controller.products)
		//{
		//    sumSQLProduct.InitOrAddHashSet(sql);
		//}
		//Time to get SQL related keys
		SqlRegKeys.Clear();

		//wait for all thread loading is completed.
		foreach (var th in NormalThreads) th.Join();

		//If closing
		if (ShouldAbort) return;


		KnownKeys.Add();
		Installer.Add();

		Services.Add();
		Uninstall.Add(); //need to call after Installer.Add because it will reference data geot from installer.Add function
		ComClass.Add();

		FromMsi.Add();
		//Now generate nodes for treeview

		Logger.LogMsg("Total found SQL related keys:" + SqlRegKeys.Count);
		GenerateRegNodes();

		Logger.LogMsg("UpdateNodeTextWithNodeCount started.");
		RegNode.UpdateNodeTextWithNodeCount(RootNode);
		Logger.LogMsg("UpdateNodeTextWithNodeCount done.");


		UpdateProgress("Scan done.", true);
		DoneCallBack();
	}

	public static void BackgroundTask()
	{
		//Here we start new thread to load Components which is too big to load so i loaded it in background.
		//List<Thread> bigThreads = LoadBigItems();
		foreach (var th in BigThreads) th.Join();

		//Now start another thread to compare the Component key.
		if (ShouldAbort) return;

		var thComponents = new Thread(Installer.Add_HKLM_Components);
		thComponents.Start();
		thComponents.Join();

		if (ShouldAbort) return;


		GenerateNodeForBigItems();

		Logger.LogMsg("UpdateNodeTextWithNodeCount (BG) started.");
		RegNode.UpdateNodeTextWithNodeCount(RootNodeBig);
		Logger.LogMsg("UpdateNodeTextWithNodeCount (BG) done.");

		DoneBgCallBack();
	}


	public static void GenerateNodeForBigItems()
	{
		var cnt = 0;
		var keys = SqlRegKeys.Keys.OrderBy(p => p).ToList(); //sort them to avoid the treeview node sorter.
		foreach (var s in BigKeys.Keys)
		foreach (var regkey in keys)
			if (regkey.StartsWith(s))
			{
				if (cnt % 500 == 0)
					UpdateProgress("Processing " + regkey);
				cnt++;

				RegNode.AddKey(RootNodeBig, regkey);
			}
	}

	public static List<Thread> LoadBigItems()
	{
		var threads = new List<Thread>();
		foreach (var kv in BigKeys)
		{
			var lrh = new LoadRegHive(kv.Key, kv.Value);
			var th = new Thread(lrh.Load);
			th.Start();
			threads.Add(th);
		}

		return threads;
	}
	/*
	public class typeCnt { public string type; public int count; }
	public static void test()
	{


	    List<typeCnt> result = Controller.sqlRegKeys
	        .GroupBy(p => p.Value.st)
	        .Select(pn => new typeCnt
	        {
	            type = pn.Key.ToString(),
	            count = pn.Count()

	        }).ToList();



	    List<string> file = Controller.sqlRegKeys
	     .Where(p => p.Value.st == SourceType.FromMSI_File)
	     .Select(pn =>   pn.Value.tag
	      ).ToList();
	    File.WriteAllLines(@"c:\temp\files.txt", file.ToArray());

	}*/
}