using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using WixToolset.Dtf.WindowsInstaller;

namespace ProductBrowser;

public static class Product
{
	public delegate void CallbackDoneFunc();

	public delegate void CallbackProgressFunc(string info);

	private static CallbackProgressFunc _updateUi;
	public static CallbackDoneFunc DoneCallBack;


	public static TreeNode Root;
	public static string FilterString = "SQL";
	public static bool IsFilterOn = false;

	public static void Init(CallbackProgressFunc fn, CallbackDoneFunc done)
	{
		var computer = Environment.MachineName;
		Root = new TreeNode(computer);


		_updateUi = fn;
		DoneCallBack = done;
	}

	public static void UpdateProgress(string msg, bool writeToLogFile = false)
	{
		_updateUi(msg);
		if (writeToLogFile) Logger.LogMsg(msg);
	}

	public static void Execute()
	{
		Root.Nodes.Clear();
		GetAllProducts();
		DoneCallBack();
	}

	public static void AddProductProperty(TreeNode node, ProductInstallation p)
	{
		var nd = new TreeNode("ProductName : " + p.ProductName)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};
		nd.Name = nd.Text;
		node.Nodes.Add(nd);

		nd = new TreeNode("ProductVersion : " + p.ProductVersion);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);


		nd = new TreeNode("AdvertisedLanguage : " + p.AdvertisedLanguage);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedPackageCode : " + p.AdvertisedPackageCode)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};

		nd.Name = nd.Text;
		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedPackageName : " + p.AdvertisedPackageName);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedPerMachine : " + p.AdvertisedPerMachine);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedProductName : " + p.AdvertisedProductName);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedTransforms : " + p.AdvertisedTransforms);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("AdvertisedVersion : " + p.AdvertisedVersion);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("Context : " + p.Context);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("InstallLocation : " + p.InstallLocation);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("InstallSource : " + p.InstallSource);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("IsAdvertised : " + p.IsAdvertised);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("IsElevated : " + p.IsElevated);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("IsInstalled : " + p.IsInstalled);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("LocalPackage : " + p.LocalPackage);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		nd = new TreeNode("ProductCode : " + p.ProductCode);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;


		nd = new TreeNode("ProductId : " + p.ProductId);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;


		nd = new TreeNode("Publisher : " + p.Publisher);
		nd.Name = nd.Text;
		node.Nodes.Add(nd);
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		if (p.SourceList != null)
		{
			nd = new TreeNode("SourceList");
			nd.Name = nd.Text;
			node.Nodes.Add(nd);

			var ndkid = new TreeNode("PackageName : " + p.SourceList.PackageName);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);

			ndkid = new TreeNode("LastUsedSource : " + p.SourceList.LastUsedSource);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);


			ndkid = new TreeNode("MediaPackagePath : " + p.SourceList.MediaPackagePath);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);
		}
		else
		{
			nd = new TreeNode("SourceList : ");
			nd.Name = nd.Text;
			node.Nodes.Add(nd);
			nd.ImageIndex = 1;
			nd.SelectedImageIndex = 1;
		}
	}

	public static void AddPatchProperty(TreeNode node, PatchInstallation p)
	{
		var nd = new TreeNode("DisplayName : " + p.DisplayName)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};
		nd.Name = nd.Text;
		node.Nodes.Add(nd);

		nd = new TreeNode("InstallDate : " + p.InstallDate);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);


		nd = new TreeNode("IsInstalled : " + p.IsInstalled);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("IsObsoleted : " + p.IsObsoleted)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};

		nd.Name = nd.Text;
		node.Nodes.Add(nd);

		nd = new TreeNode("IsSuperseded : " + p.IsSuperseded);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);


		nd = new TreeNode("LocalPackage : " + p.LocalPackage);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("PatchCode : " + p.PatchCode)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};

		nd.Name = nd.Text;
		node.Nodes.Add(nd);

		nd = new TreeNode("ProductCode : " + p.ProductCode);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);


		nd = new TreeNode("Transforms : " + p.Transforms);
		nd.Name = nd.Text;
		nd.ImageIndex = 1;
		nd.SelectedImageIndex = 1;

		node.Nodes.Add(nd);

		nd = new TreeNode("Uninstallable : " + p.Uninstallable)
		{
			ImageIndex = 1,
			SelectedImageIndex = 1
		};

		nd.Name = nd.Text;
		node.Nodes.Add(nd);


		if (p.SourceList != null)
		{
			nd = new TreeNode("SourceList");
			nd.Name = nd.Text;
			node.Nodes.Add(nd);

			var ndkid = new TreeNode("PackageName : " + p.SourceList.PackageName);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);

			ndkid = new TreeNode("LastUsedSource : " + p.SourceList.LastUsedSource);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);


			ndkid = new TreeNode("MediaPackagePath : " + p.SourceList.MediaPackagePath);
			ndkid.Name = ndkid.Text;
			ndkid.ImageIndex = 1;
			ndkid.SelectedImageIndex = 1;

			nd.Nodes.Add(ndkid);
		}
		else
		{
			nd = new TreeNode("SourceList : ");
			nd.Name = nd.Text;
			node.Nodes.Add(nd);
			nd.ImageIndex = 1;
			nd.SelectedImageIndex = 1;
		}
	}

	public static void GetAllProducts()
	{
		var allPrds = ProductInstallation.GetProducts(null, null, UserContexts.All);

		var i = 0;
		if (IsFilterOn && FilterString != "")
			Root.Text = Environment.MachineName + " filtered by \"" + FilterString + "\"";
		else Root.Text = Environment.MachineName;
		foreach (var p in allPrds)
		{
			// if (string.IsNullOrEmpty(p.ProductName)) continue;
			if (IsFilterOn && FilterString != "")
			{
				if (string.IsNullOrEmpty(p.ProductName)) continue;
				if (!p.ProductName.Contains(FilterString)) continue;
			}

			try
			{
				UpdateProgress("Processing (" + i + ") " + p.ProductName);
				i++; //if (i > 40) break;
				var node = new TreeNode(p.ProductName)
				{
					Name = p.ProductName
				};
				Root.Nodes.Add(node);
				var nodeProp = new TreeNode("Properties");
				node.Nodes.Add(nodeProp);
				try
				{
					AddProductProperty(nodeProp, p);
				}
				catch (Exception ex)
				{
					var error = new TreeNode(ex.Message);
					nodeProp.Nodes.Add(error);
					Logger.LogError(p.ProductName + ":" + ex.Message);
				}


				var patches = PatchInstallation.GetPatches(null, p.ProductCode, null, UserContexts.All, PatchStates.All)
					.ToList();
				if (patches.Count > 0)
				{
					var pa = new TreeNode("Patches");
					node.Nodes.Add(pa);
					foreach (var pch in patches)
					{
						var nd = new TreeNode(pch.DisplayName)
						{
							Name = pch.DisplayName
						};
						pa.Nodes.Add(nd);

						try
						{
							AddPatchProperty(nd, pch);
						}
						catch (Exception ex)
						{
							var error = new TreeNode(ex.Message);
							nd.Nodes.Add(error);
							Logger.LogError(pch.DisplayName + ":" + ex.Message);
						}
					}
				}

				if (p.Features != null)
				{
					var lst = p.Features.ToList();
					if (lst.Count > 0)
					{
						var pa = new TreeNode("Features");
						node.Nodes.Add(pa);

						foreach (var fi in lst)
						{
							var txt = "FeatureName : " + fi.FeatureName + "; State : " + fi.State;
							var nd = new TreeNode(txt);
							nd.Name = nd.Text;
							pa.Nodes.Add(nd);
							nd.ImageIndex = 1;
							nd.SelectedImageIndex = 1;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Logger.LogError("GetAllProducts:ProductCode:" + p.ProductCode + "\n" + ex.Message);
			}
		}
	}

	public static void NodeTextToList(List<string> lst, TreeNode node, int level)
	{
		var indent = (level - 2) * 3;
		if (indent < 0) indent = 0;

		lst.Add(node.Text.PadLeft(node.Text.Length + indent, ' '));
		if (level == 1) lst.Add("".PadLeft(node.Text.Length + 1, '='));
		foreach (TreeNode nd in node.Nodes) NodeTextToList(lst, nd, level + 1);

		if (level == 1) lst.Add("\n");
	}

	public static List<string> GetAllNodesText()
	{
		var result = new List<string>();

		var level = 0;
		NodeTextToList(result, Root, level);

		return result;
	}

	public static List<string> GetNodeAndChildren(TreeNode node)
	{
		var result = new List<string>();
		if (node == Root) return result;

		var level = node.Level;
		NodeTextToList(result, node, level);

		return result;
	}
}