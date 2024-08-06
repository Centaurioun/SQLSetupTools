using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SQLReg;

public class FindResult
{
	public int HitCol;

	public int HitRow;
	public bool IsNodeText;
	public TreeNode Node;
}

public static class RegNode
{
	private static int _index;

	//to stastify Find function
	public static List<TreeNode> NodesList = new();
	public static int NodeIndex;
	private static int _total;
	public static string LastFindText = "";
	public static TreeNode TreeViewSelectedNode = null;
	public static int GridSelectedRowIdx, GridSelectedColumnIdx;
	public static FindResult FindResult = new();

	public static void InitNodesList(TreeNode node)
	{
		if (node.Tag != null)
		{
			NodesList.Add(node);
			var rk = (RegKey)node.Tag;
			rk.NodeIndex = NodeIndex;
			NodeIndex++;
		}

		foreach (TreeNode nd in node.Nodes) InitNodesList(nd);
	}

	/// <summary>
	///     Check whether this node has been expanded (all subkeys has been enumurated)
	/// </summary>
	/// <param name="node"></param>
	/// <returns></returns>
	private static bool IsDone(TreeNode node)
	{
		if (node.Tag == null) return false;
		var rk = (RegKey)node.Tag;
		if (rk.Done) return true;
		return false;
	}

	public static void SetSelectedInfo(int row, int col)
	{
		GridSelectedRowIdx = row;
		GridSelectedColumnIdx = col;
	}

	public static void GetAllSubKeys_Recursive(TreeNode node)
	{
		if (IsDone(node)) return;

		var fullPath = node.Name;

		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		// string nodeKey = fullPath.Substring(idx + 1);


		var queue = new Queue<TreeNode>();

		queue.Enqueue(node);

		while (queue.Count > 0)
		{
			var currentNode = queue.Dequeue();

			if (Controller.ShouldAbort) return;

			if (_index % 500 == 0) Controller.UpdateProgress("Adding Node (" + _index + ") " + currentNode.Name);
			//If closing
			_index++;


			var myKey = currentNode.Name.Substring(idx + 1);
			var rk = RegHelper.HkMap[hk].OpenSubKey(myKey);

			if (rk == null) return;

			var subkeys = rk.GetSubKeyNames().OrderBy(p => p).ToArray();
			foreach (var key in subkeys)
			{
				var nodeName = currentNode.Name + "\\" + key;

				//Check to see if middle nodes exists or not
				if (!currentNode.Nodes.ContainsKey(nodeName))
				{
					var nd = new TreeNode(key)
					{
						Name = nodeName
					};
					//Need to get its  values
					var regK = new RegKey(nodeName, "", RegHelper.GetValuesAndData(nodeName));
					nd.Tag = regK;

					if (nd != node) nd.ForeColor = node.ForeColor;

					currentNode.Nodes.Add(nd);
				}

				if (!IsDone(currentNode.Nodes[nodeName])) queue.Enqueue(currentNode.Nodes[nodeName]);
			}

			//mark this node done already
			((RegKey)currentNode.Tag).Done = true;
		} //while queue.count>0
	}

	public static TreeNode AddKey(TreeNode rootNode, string fullPath)
	{
		var idx = fullPath.IndexOf("\\", StringComparison.Ordinal);
		var hk = fullPath.Substring(0, idx);
		var mykey = fullPath.Substring(idx + 1);

		var hkxx = RegHelper.HkMap[hk];


		return AddKey(rootNode, hkxx, mykey);
	}


	public static TreeNode AddKey(TreeNode rootNode, RegistryKey hkxx, string key)
	{
		//Logger.LogMsg("AddKey:" + key);

		var rk = hkxx.OpenSubKey(key);
		// RegistryKey rk = RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine,
		// RegistryView.Registry64).OpenSubKey(key);


		if (rk == null)
		{
			Logger.LogMsg(hkxx.Name + "\\" + key + " doesn't exist.");

			return null;
		}

		rk.Close();

		//Check to see if HKXX exists, if not create it
		TreeNode hkNode;
		if (!rootNode.Nodes.ContainsKey(hkxx.Name))
		{
			var hk = new TreeNode(hkxx.Name)
			{
				Name = hkxx.Name
			};

			//hk.Expand(); //HKCR has many nodes, so don't expand
			rootNode.Nodes.Add(hk);
			hkNode = hk;
		}
		else
		{
			hkNode = rootNode.Nodes[hkxx.Name];
		}

		//Now add other nodes in the middle of the path
		var middleNames = key.Split(new[] { "\\" }, StringSplitOptions.RemoveEmptyEntries);
		var parent = hkNode;
		TreeNode current = null;
		foreach (var t in middleNames)
		{
			var nodeName = parent.Name + "\\" + t;
			//Check to see if middle nodes exists or not
			if (!parent.Nodes.ContainsKey(nodeName))
			{
				var nd = new TreeNode(t)
				{
					Name = nodeName
				};

				//Need to get its  values
				var regK = new RegKey(nodeName, "",
					RegHelper.GetValuesAndData(hkxx, nodeName.Replace(hkNode.Name + "\\", "")));
				nd.Tag = regK;


				parent.Nodes.Add(nd);
			}

			parent = parent.Nodes[nodeName];
			current = parent;
		}

		//now current is the last key, we need to get its subkeys recurivsly
		if (Controller.SqlRegKeys.TryGetValue(current.Name, out var regKey))
		{
			if (regKey.Cleanable)
			{
				((RegKey)current.Tag).IsSqlOwned = true;
				((RegKey)current.Tag).IsSqlRoot = true;
				current.ForeColor = Color.DarkBlue;
			}
			else
			{
				((RegKey)current.Tag).IsSqlOwned = false;
				((RegKey)current.Tag).IsSqlRoot = true;
				current.ForeColor = Color.DarkBlue; //same color anyway
			}
		}
		else
		{
			/*
			2018 - 02 - 06 21:36:48[ERROR][RegNode.cs:231:AddKey]sqlRegKeys doesn't have this node name! HKEY_CLASSES_ROOT\TypeLib\{3F98D457-551B-48C5-BDE8-7FDECCD5AFA5} vs key:TYPELIB\{3F98D457-551B-48C5-BDE8-7FDECCD5AFA5}
			2018 - 02 - 06 21:36:49[ERROR][RegNode.cs:231:AddKey]sqlRegKeys doesn't have this node name! HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\MMC\Snapins\{d52e5f54-75d9-4a93-91b7-2215ea5cbed2} vs key:Software\Microsoft\MMC\Snapins\{d52e5f54-75d9-4a93-91b7-2215ea5cbed2}
			2018 - 02 - 06 21:36:49[ERROR][RegNode.cs:231:AddKey]sqlRegKeys doesn't have this node name! HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\MMC\Snapins\{f66ae3a2-97c7-4e45-9c70-4ecea8b3bfa0} vs key:Software\Microsoft\MMC\Snapins\{f66ae3a2-97c7-4e45-9c70-4ecea8b3bfa0}

			I got above error in some cases, but it doesn't matther, because GetAllSubKeys_Recursive() will still be called on it.
			just IsSQLRoot is not able to set.
			 */


			var found = false;
			foreach (var s in Controller.SqlRegKeys.Keys)
				if (s.ToUpper() == current.Name.ToUpper())
				{
					var r = Controller.SqlRegKeys[s];
					if (r.Cleanable)
					{
						((RegKey)current.Tag).IsSqlOwned = true;
						((RegKey)current.Tag).IsSqlRoot = true;
						current.ForeColor = Color.DarkBlue;
					}
					else
					{
						((RegKey)current.Tag).IsSqlOwned = false;
						((RegKey)current.Tag).IsSqlRoot = true;
						current.ForeColor = Color.DarkBlue; //same color anyway
					}

					found = true;
					break;
				}

			if (!found)
				Logger.LogError("sqlRegKeys doesn't have this node name! " + current.Name + " vs key:" + hkNode.Name +
				                "\\" + key);
		}

		GetAllSubKeys_Recursive(current);

		return current;
		//  Logger.LogMsg("AddKey " + key);
	}

	//Check whether a node is SQL ownered key, or its parent owns this key.
	//This check is for export function. we cannot cleanup/delete those keys that is not SQL owned exclusivley

	public static bool IsMeOrParentSqlRoot(TreeNode node)
	{
		var current = node;
		while (current != null)
		{
			if (current.Tag != null)
			{
				var rk = (RegKey)current.Tag;
				if (rk.IsSqlRoot) return true;
			}

			current = current.Parent;
		}

		return false;
	}

	public static void UpdateNodeTextWithNodeCount(TreeNode root)
	{
		var cnt = root.GetNodeCount(true);
		var sub = root.Nodes.Count;
		if (cnt > 0) root.Text = root.Text + "  (" + sub + "-" + cnt + ")";

		foreach (TreeNode n in root.Nodes) UpdateNodeTextWithNodeCount(n);
	}

	//Find node and its kids for specified name
	public static TreeNode FindFromTree(TreeNode node, string name)
	{
		if (node.Name == name) return node;

		//not match
		foreach (TreeNode nd in node.Nodes)
		{
			var result = FindFromTree(nd, name);
			if (result != null) return result;
		}

		return null;
	}

	//Given a node, find the lowest exists child from another tree
	public static TreeNode FindLowestParent(TreeNode root, TreeNode node)
	{
		if (node == null) return null;

		var result = FindFromTree(root, node.Name);
		if (result != null) return result;


		return FindLowestParent(root, node.Parent);
		//doesn't match, need to check node's parent
	}

	public static void UpdateParentNodeText(TreeNode parent)
	{
		if (parent == null) return;
		var cnt = parent.GetNodeCount(true);
		var sub = parent.Nodes.Count;
		var idx = parent.Name.LastIndexOf("\\", StringComparison.Ordinal);
		var txt = parent.Name;
		if (idx > 0) txt = parent.Name.Substring(idx + 1);
		if (cnt > 0) parent.Text = txt + "  (" + sub + "-" + cnt + ")";

		UpdateParentNodeText(parent.Parent);
	}

	public static bool IsNodeMatch(TreeNode node, string what)
	{
		if (node.Text.Contains(what))
		{
			FindResult.Node = node;
			FindResult.IsNodeText = true;

			FindResult.HitRow = FindResult.HitCol = -1;
			return true;
		}

		if (node.Tag == null) return false;
		var rk = (RegKey)node.Tag;
		var row = 0;
		foreach (var rp in rk.RegProperties)
		{
			if (rp.Name.Contains(what))
			{
				FindResult.Node = node;
				FindResult.IsNodeText = false;

				FindResult.HitRow = row;
				FindResult.HitCol = 0;
				return true;
			}

			if (rp.Data.Contains(what))
			{
				FindResult.Node = node;
				FindResult.IsNodeText = false;

				FindResult.HitRow = row;
				FindResult.HitCol = 2;

				return true;
			}

			row++;
		}

		return false;
	}

	public static bool Find(string what)
	{
		if (Controller.RootNode.Nodes.Count <= 0) return false;
		if (NodesList.Count == 0)
		{
			InitNodesList(Controller.RootNode);
			_total = NodeIndex;
		}

		if (TreeViewSelectedNode is { Tag: not null })
		{
			var rk = (RegKey)TreeViewSelectedNode.Tag;
			var node = TreeViewSelectedNode;
			NodeIndex = rk.NodeIndex;

			//do something specialfor current selected node
			//Same as regedit.exe, for current select node
			/*
			if (if Grid doesn't have selected cells, search from first row)
			if (if Grid is selected cells, move to next row to match)
			won't check match from node text (same behavior as regedit.exe)
		 */
			//Now find out latest row and col index in reg property
			//the grid max col number is 2 (total 3 columns)
			int nextRow = 0, nextCol = 0;
			if (GridSelectedRowIdx >= 0) nextRow = GridSelectedRowIdx;
			if (GridSelectedColumnIdx == -1)
			{
				nextRow = 0; //if no selection
			}
			else if (GridSelectedColumnIdx <= 1)
			{
				nextCol = 2; //color 0,1
			}
			else if (GridSelectedColumnIdx > 1) // 2
			{
				nextRow++;
				nextCol = 0;
			}


			if (nextRow < rk.RegProperties.Count)
				for (var k = nextRow; k < rk.RegProperties.Count; k++)
				{
					var rp = rk.RegProperties[k];
					if (nextCol == 0)
						if (rp.Name.Contains(what))
						{
							FindResult.Node = node;
							FindResult.IsNodeText = false;

							FindResult.HitRow = k;
							FindResult.HitCol = 0;
							return true;
						}


					if (rp.Data.Contains(what))
					{
						FindResult.Node = node;
						FindResult.IsNodeText = false;

						FindResult.HitRow = k;
						FindResult.HitCol = 2;

						return true;
					}


					nextCol = 0;
				} //for
			//if
			//the selected node doesn't match
			//Go to next node

			NodeIndex++;
			if (NodeIndex == _total) NodeIndex = 0;
		}
		else
		{
			NodeIndex = 0;
		}


		var cnt = 0;
		var isFound = false;

		while (cnt < _total)
		{
			var current = NodesList[NodeIndex];

			if (IsNodeMatch(current, what))
			{
				//need to advance to next
				isFound = true;
				SetSelectedInfo(-1, -1);
				NodeIndex++;
				if (NodeIndex == _total) NodeIndex = 0;

				break;
			}


			NodeIndex++;
			if (NodeIndex == _total) NodeIndex = 0;


			cnt++;
		} //while

		return isFound;
	}
}