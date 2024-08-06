using System.Collections.Generic;
using System.Windows.Forms;

namespace ProductBrowser;

public class FindResult
{
	public bool IsNodeText;
	public TreeNode Node;
}

public static class MyFind
{
	private static int _index = 0;

	//to stastify Find function
	public static List<TreeNode> NodesList = new();
	public static int NodeIndex;
	private static int _total;
	public static string LastFindText = "";
	public static TreeNode TreeViewSelectedNode = null;
	public static FindResult FindResult = new();

	public static void InitNodesList(TreeNode node)
	{
		node.Tag = NodeIndex;
		NodesList.Add(node);
		NodeIndex++;

		foreach (TreeNode nd in node.Nodes) InitNodesList(nd);
	}


	public static bool Find(string what)
	{
		if (Product.Root.Nodes.Count <= 1) return false; //if to avoid the failure becase we start with nodeIndex=1

		if (NodesList.Count == 0)
		{
			InitNodesList(Product.Root);
			_total = NodeIndex;
		}

		if (TreeViewSelectedNode is { Tag: not null })
		{
			var node = TreeViewSelectedNode;
			NodeIndex = (int)node.Tag;

			//Don't search current node. just advance one
			NodeIndex++;

			if (NodeIndex == _total) NodeIndex = 1;
		}
		else
		{
			NodeIndex = 1; //first node i 0 is the root. dont'  check it so set it to 1
		}


		var cnt = 1;
		var isFound = false;

		while (cnt < _total)
		{
			var current = NodesList[NodeIndex];

			if (IsNodeMatch(current, what))
			{
				//need to advance  for next Find call.
				NodeIndex++;

				isFound = true;

				if (NodeIndex == _total) NodeIndex = 1;

				break;
			}


			NodeIndex++;
			if (NodeIndex == _total) NodeIndex = 1;


			cnt++;
		} //while

		return isFound;
	}


	public static bool IsNodeMatch(TreeNode node, string what)
	{
		if (node.Text.Contains(what))
		{
			FindResult.Node = node;
			FindResult.IsNodeText = true;

			return true;
		}


		return false;
	}
}