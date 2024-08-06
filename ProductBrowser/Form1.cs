using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ProductBrowser;

public partial class Form1 : Form
{
	private static Control _lblInfo;

	private static Control _myform;

	public Form1()
	{
		InitializeComponent();
		Init();
	}

	public void Init()
	{
		_lblInfo = label1;
		_myform = this;

		label1.Visible = false;
		label1.Text = "";

		Logger.SetupLog();

		Product.Init(UpdateStatus, DoneCallBack);
		treeView1.TreeViewNodeSorter = new NodeSorter();

		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		Text = Text + "  Version " + ver.Replace(".0.0", "");
	}

	public void Start()
	{
		var th = new Thread(Product.Execute);
		menuStrip1.Enabled = false; //it will be enaled in callback function

		treeView1.Nodes.Clear();
		th.Start();
	}

	public void ShowInfo(string msg)
	{
		_lblInfo.Text = msg;
		//lbInfo.Refresh();
	}

	public void DoneCallBack()
	{
		_myform.BeginInvoke((MethodInvoker)delegate
		{
			var msg = "Populating TreeiView nodes...";
			Logger.LogMsg(msg);
			_lblInfo.Text = msg;
			_lblInfo.Refresh();


			treeView1.Nodes.Add(Product.Root);

			menuStrip1.Enabled = true;
			_lblInfo.Text = "";
			_lblInfo.Refresh();
			_lblInfo.Visible = false;

			Logger.LogMsg("TreeView  populate done.");
		});
	}

	public void UpdateStatus(string msg) // string data, int colorAARRGGBB = 0)
	{
		if (!InvokeRequired)
			ShowInfo(msg);

		else
			_lblInfo.BeginInvoke((MethodInvoker)delegate { ShowInfo(msg); });
	}

	private void toolStripMenuItem1_Click(object sender, EventArgs e)
	{
		Form scanf = new ScanForm();
		var r = scanf.ShowDialog();
		if (r == DialogResult.OK)
		{
			label1.Visible = true;
			label1.Text = "Scanning...may take minutes.";
			Start();
		}
	}

	private void logToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!File.Exists(Logger.LogFileName)) return;
		var process = new Process();
		process.StartInfo.FileName = "notepad.exe";
		process.StartInfo.Arguments = Logger.LogFileName;

		process.Start();
	}

	private void exportAllToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var dialog = new SaveFileDialog();


		if (dialog.ShowDialog() == DialogResult.OK)
		{
			var filename = dialog.FileName;

			if (!filename.Contains(".txt")) filename += ".txt";
			var result = Product.GetAllNodesText();
			if (result.Count > 0)
			{
				File.WriteAllLines(filename, result.ToArray());
				MessageBox.Show("File saved to:\n" + filename, "File Saved", MessageBoxButtons.OK,
					MessageBoxIcon.Information);
			}
		}
	}

	private void exitToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void Form1_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (MessageBox.Show("Are you sure you want to exit?", "Exit Confirmation", MessageBoxButtons.YesNo,
			    MessageBoxIcon.Question) == DialogResult.No) e.Cancel = true;
	}

	private void Find()
	{
		Form search = new FindWhat();
		var r = search.ShowDialog();
		if (r == DialogResult.Yes)
			MyFind.FindResult.Node.TreeView.SelectedNode = MyFind.FindResult.Node;
		//   if (myFind.findResult.isNodeText) this.treeView1.Focus();
		else if (r == DialogResult.No)
			MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

		treeView1.Focus();
	}

	private void Form1_Shown(object sender, EventArgs e)
	{
		Form scanf = new ScanForm();
		var r = scanf.ShowDialog();
		if (r == DialogResult.OK)
		{
			label1.Visible = true;
			label1.Text = "Scanning...may take minutes.";
			Start();
		}
	}

	private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
	{
		MyFind.TreeViewSelectedNode = e.Node;
	}

	private void treeView1_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			treeView1.SelectedNode = e.Node;
			contextMenuStrip1.Tag = e.Node;
			contextMenuStrip1.Show(treeView1, e.Location);
		}
	}

	private void findToolStripMenuItem1_Click(object sender, EventArgs e)
	{
		Find();
	}

	private void findToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Find();
	}

	private void findNextToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!string.IsNullOrEmpty(MyFind.LastFindText))
		{
			var isFound = MyFind.Find(MyFind.LastFindText);
			if (isFound)
			{
				MyFind.FindResult.Node.TreeView.SelectedNode = MyFind.FindResult.Node;

				if (MyFind.FindResult.IsNodeText) treeView1.Focus();
			}
			else
			{
				MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
	}

	private void helpToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		ver = ver.Replace(".0.0", "");

		MessageBox.Show(
			"Product Browser, Version " + ver +
			"\nA tool to list Windows Installer Products\nBy Simon Su @Microsoft, 2018.1.22", "About",
			MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private void copyNodeNameToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var text = treeView1.SelectedNode.Text;
		if (!string.IsNullOrEmpty(text)) Clipboard.SetText(treeView1.SelectedNode.Text);
	}

	private void copyNodeAndChildrenToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var result = Product.GetNodeAndChildren(treeView1.SelectedNode);
		if (result.Count > 0)
		{
			var sb = new StringBuilder();
			foreach (var s in result) sb.AppendLine(s);
			Clipboard.SetText(sb.ToString());
		}
		else
		{
			Clipboard.SetText("Please select a product to copy.");
		}
	}

	public class NodeSorter : IComparer
	{
		public int Compare(object x, object y)
		{
			var tx = (TreeNode)x;
			var ty = (TreeNode)y;
			if (string.Compare(tx.Name, ty.Name, StringComparison.Ordinal) > 0) return 1;
			if (string.Compare(tx.Name, ty.Name, StringComparison.Ordinal) == 0) return 0;
			return -1;
		}
	}
}