using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using SQLReg.Analysis;
using ThreadState = System.Threading.ThreadState;

namespace SQLReg;

public partial class Form1 : Form
{
	private static Control _lblInfo;
	private static Control _myform;

	public Form1()
	{
		InitializeComponent();
		Init();
	}

	public void Start()
	{
		Form scan = new ScanForm();
		var r = scan.ShowDialog();
		if (r == DialogResult.OK) GoScan();
	}

	public void Init()
	{
		_lblInfo = textBox2;
		_myform = this;


		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		Text = Text + "  Version " + ver.Replace(".0.0", "");

		Logger.SetupLog();

		Controller.Init(UpdateStatus, DoneCallBack, DoneBgCallBack);

		propertyGrid.ReadOnly = true;
		propertyGrid.AllowUserToAddRows = false;
		propertyGrid.AllowUserToDeleteRows = false;


		textBox1.Text = "";

		var minSize = textBox1.Height + 2;
		splitContainer_outest
			.Panel1MinSize = minSize;
		splitContainer_outest.SplitterDistance = minSize;
		splitContainer_middle.Panel2MinSize = minSize;
		splitContainer_middle.SplitterDistance = splitContainer_middle.Height - minSize;

		textBox2.Width = Width - 80;

		//keys already sorted then generate the nodes. so we don't need the sorter, can save 4-12 seconds.
		//  regTree.TreeViewNodeSorter = new NodeSorter();
	}

	public void PopulateTreeView()
	{
		//use myData.rows to populate treeview
		regTree.Nodes.Add(Controller.RootNode);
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
			var msg = "Populating TreeiView (" + Controller.RootNode.GetNodeCount(true) +
			          " nodes), may take serveral minutes...";
			Logger.LogMsg(msg);
			_lblInfo.Text = msg;
			_lblInfo.Refresh();
			//      myData.SetRow();//scan done, update the datasource of the gridview

			PopulateTreeView();


			menuStrip1.Enabled = true;
			_lblInfo.Text = "";
			_lblInfo.Refresh();
			Logger.LogMsg("TreeView  populate done. Background task is still running.");

			var background = new Thread(Controller.BackgroundTask);

			exportMenu.Enabled = exportToolStripMenuItem.Enabled = false;
			scanRegistryToolStripMenuItem.Enabled = false;
			findToolStripMenuItem.Enabled = findToolStripMenuItem1.Enabled = false;
			findNextToolStripMenuItem.Enabled = false;

			background.Start();
		});
	}

	//background task completed.
	public void DoneBgCallBack()
	{
		_myform.BeginInvoke((MethodInvoker)delegate
		{
			var msg = "Background task finished, update treeview, may take minutes...";
			Logger.LogMsg(msg);
			_lblInfo.Text = msg;
			_lblInfo.Refresh();

			//now bigItems load completed. now need to add it to my node.

			foreach (var key in Controller.BigKeys.Keys)
			{
				var node = RegNode.FindFromTree(Controller.RootNodeBig, key);
				if (node != null)
				{
					//TreeNode pnode = RegNode.FindFromTree(Controller.rootNode, parent);

					var pnode = RegNode.FindLowestParent(Controller.RootNode, node);
					var bigRightNode = RegNode.FindFromTree(Controller.RootNodeBig, pnode.Name);
					if (bigRightNode != null)
					{
						foreach (TreeNode nd in bigRightNode.Nodes) pnode.Nodes.Add(nd);
						RegNode.UpdateParentNodeText(pnode);
					}
					else
					{
						if (true) Logger.LogMsg("bigRightNode is null.");
						Logger.LogError("node's parent not found:" + node.Name);
					}
				}
				else
				{
					Logger.LogError("node not found for big key:" + key);
				}
			}

			exportMenu.Enabled = exportToolStripMenuItem.Enabled = true;
			scanRegistryToolStripMenuItem.Enabled = true;
			findToolStripMenuItem.Enabled = findToolStripMenuItem1.Enabled = true;
			findNextToolStripMenuItem.Enabled = true;


			Logger.LogMsg("TreeView updated.");
			_lblInfo.Text = "";
			MessageBox.Show("Scan Finished.", "Finish", MessageBoxButtons.OK, MessageBoxIcon.Information);
		});
	}

	public void UpdateStatus(string msg) // string data, int colorAARRGGBB = 0)
	{
		if (!InvokeRequired)
			ShowInfo(msg);

		else
			_lblInfo.BeginInvoke((MethodInvoker)delegate { ShowInfo(msg); });
	}

	private void Form1_Resize(object sender, EventArgs e)
	{
		// tbInfo.Width = this.Width - 80;
		textBox2.Width = Width - 80;
	}

	private void GoScan()
	{
		var th = new Thread(Controller.ScanSqlRegistry);
		menuStrip1.Enabled = false; //it will be enaled in callback function
		regTree.Nodes.Clear();
		th.Start();
	}


	private void scanRegistryToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Start();
	}

	public void SetDataSource(TreeNode node)
	{
		RegNode.SetSelectedInfo(-1, -1);

		if (node.Tag == null)
		{
			propertyGrid.DataSource = null;
			propertyGrid.Rows.Clear();
			return;
		}

		var lst = ((RegKey)node.Tag).RegProperties;
		if (lst != null)
		{
			var blst = new BindingList<RegProperty>(lst);
			var src = new BindingSource(blst, null);
			propertyGrid.DataSource = src;
		}
		else
		{
			propertyGrid.DataSource = null;
			propertyGrid.Rows.Clear();
		}
	}

	private void SelectNode(TreeNode nd)
	{
		var node = nd;
		RegNode.TreeViewSelectedNode = node;
		textBox1.Text = node.Name;
		textBox2.Text = "";
		SetDataSource(node);

		RegNode.SetSelectedInfo(-1, -1);
		propertyGrid.ClearSelection();

		if (node.Tag != null && ((RegKey)node.Tag).IsSqlRoot)
			if (Controller.SqlRegKeys.TryGetValue(node.Name, out var r))
				textBox2.Text = "Reason:" + (string.IsNullOrEmpty(r.Comment) ? r.Tag : r.Comment);
	}

	private void regTree_AfterSelect(object sender, TreeViewEventArgs e)
	{
		SelectNode(e.Node);
	}

	private void propertyGrid_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
	{
		//clear the first selected cell at the very beginning
		propertyGrid.ClearSelection();
	}

	private void logToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!File.Exists(Logger.LogFileName)) return;
		var process = new Process();
		process.StartInfo.FileName = "notepad.exe";
		process.StartInfo.Arguments = Logger.LogFileName;

		process.Start();
	}

	private string GetAllNodes_DepthFirst(TreeNode node)
	{
		//Get current nodes' details
		var sb = new StringBuilder();

		if (node.Tag != null)
		{
			var rk = (RegKey)node.Tag;
			if (Controller.SqlRegKeys.TryGetValue(rk.Path, out var key))
				sb.AppendLine("\n[" + key.Comment + "]");
			else sb.AppendLine("\n");
			sb.AppendLine("[" + rk.Path + "]");
			foreach (var rp in rk.RegProperties)
				sb.AppendLine($"{"\"" + rp.Name + "\"",-20} {rp.Type,-16} \"{rp.Data}\"");
		}

		foreach (TreeNode nd in node.Nodes)
		{
			var s = GetAllNodes_DepthFirst(nd);
			sb.AppendLine(s);
		}

		return sb.ToString();
	}

	private void Export(string prefix, TreeNode node)
	{
		var dialog = new SaveFileDialog();
		Controller.UpdateProgress("Saving result to file...");

		if (dialog.ShowDialog() == DialogResult.OK)
		{
			var name = Path.GetFileName(dialog.FileName);
			var shortname = Path.GetFileNameWithoutExtension(dialog.FileName);
			//If it has details or outline remove it.
			shortname = shortname.Replace("_detail", "").Replace("_outline", "");

			var path = dialog.FileName.Replace(name, "");
			var fileNameDetail = Path.Combine(path, shortname + "_detail.txt"); //detailed one
			var fileNameOutline = Path.Combine(path, shortname + "_outline.csv"); //outline one


			List<string> sorted;
			if (prefix == "")
			{
				sorted = Controller.SqlRegKeys.Keys.OrderBy(s => s).ToList();
			}
			else
			{
				var pl = Controller.SqlRegKeys.Keys.Where(s => s.StartsWith(prefix));
				sorted = pl.OrderBy(s => s).ToList();
			}

			if (sorted.Count > 0)
			{
				var sb = new StringBuilder();
				foreach (var s in sorted) sb.AppendLine("\"" + s + "\"");
				File.WriteAllText(fileNameOutline, sb.ToString());
			}
			else //nothing found, just export itself 
			{
				File.WriteAllText(fileNameOutline, prefix);
			}

			//Now save the details

			var detail = GetAllNodes_DepthFirst(node);
			File.WriteAllText(fileNameDetail, detail);

			Process.Start("explorer.exe", path);

			Logger.LogMsg("Export to:\n\"" + fileNameDetail + " \"\n\"" + fileNameOutline + "\"");
			MessageBox.Show("Export Finished. Files saved to:\n" + fileNameDetail + "\n" + fileNameOutline,
				"Export Successfully", MessageBoxButtons.OK, MessageBoxIcon.Information);
			Controller.UpdateProgress("");
		}
		else
		{
			Controller.UpdateProgress("");
		}
	}

	public static string[] GetCleanUpForKey(string path, string comment = "")
	{
		var sb = new StringBuilder();
		var sbRestore = new StringBuilder();

		var filename = Utility.CleanFileName(path) + ".hiv";
		sb.AppendLine("");
		if (comment != "") sb.AppendLine("REM " + comment);
		sb.AppendLine("REG SAVE " + "\"" + path + "\" \"" + filename + "\" /y /reg:64");
		sb.AppendLine("REG DELETE " + "\"" + path + "\" /f /reg:64");

		sbRestore.AppendLine("");
		if (comment != "") sbRestore.AppendLine("REM " + comment);
		sbRestore.AppendLine("REG ADD " + "\"" + path + "\"  /f ");
		sbRestore.AppendLine("REG RESTORE " + "\"" + path + "\" \"" + filename + "\" /f ");

		string[] result = { sb.ToString(), sbRestore.ToString() };
		return result;
	}

	public string[] GetCleanup(string prefix)
	{
		var sb = new StringBuilder();
		var sbRestore = new StringBuilder();

		var sorted = Controller.SqlRegKeys.OrderBy(p => p.Value.Comment);
		foreach (var kv in sorted)
		{
			var s = kv.Key;
			var comment = kv.Value.Comment;

			var matched = false;
			if (string.IsNullOrEmpty(prefix)) matched = true;
			else if (s.StartsWith(prefix)) matched = true;

			if (matched)
				if (Controller.SqlRegKeys[s].Cleanable)
				{
					var r = GetCleanUpForKey(s, comment);
					sb.Append(r[0]);
					sbRestore.AppendLine(r[1]);
				}
		}

		string[] result = { sb.ToString(), sbRestore.ToString() };
		return result;
	}


	public void GenerateCleanupScript(TreeNode node)
	{
		//at this moment, the functionality to generate cleanup script for a node (not root) is removed. but the code is here still.

		var result = RegNode.IsMeOrParentSqlRoot(node)
			? GetCleanUpForKey(node.Name)
			:
			//we should export all its child keys which are SQL exclusively owned.
			GetCleanup(node == Controller.RootNode ? "" : node.Name);

		var name = Utility.CleanFileName(node.Name);
		SaveCleanupScript(name, result);
	}

	//just delete installer\products and patches, don't touch others.
	//Also generate msiexec.exe /X {xxx-xxx-xxx-xxx} /quiet /L*V xxx.log
	public string GetMsiExecUninstallScript()
	{
		var sb = new StringBuilder();
		/*
		List<string> keys = new List<string>() {
		    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Products",
		    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Patches",
		    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UpgradeCodes",
		    @"HKEY_CLASSES_ROOT\Installer\Products",
		    @"HKEY_CLASSES_ROOT\Installer\Patches",
		    @"HKEY_CLASSES_ROOT\Installer\UpgradeCodes"
		            };
		            */

		foreach (var pd in Installer.FoundCompressedProductCodes)
		{
			var pcode = Utility.ConvertCompressedCodeToNormal(pd);
			var cmd = "msiexec.exe /X {" + pcode + "} /quiet /L*V {" + pcode + "}.log";
			var comment = "";
			if (Controller.SumSqlProduct.ProductCodeToName.TryGetValue(pd, out var value))
				comment = "REM " + value;
			if (comment != "") sb.AppendLine(comment);
			sb.AppendLine(cmd);
			sb.AppendLine("");
		}


		return sb.ToString();
	}

	private List<string> GetReadMeTxt()
	{
		var readme = new List<string>
		{
			"Please always try to uninstall SQL server from control panel->uninstall or from SQL setup program. ",
			"\n",
			"In case the normal way doesn't work, you can try below cleanup steps:",
			"\n",
			"About the Cleanup Script",
			"===========================",
			"1)Backup the machine, its registry key, and your SQL server databases.",
			@"2)Backup ""C:\Program Files\Microsoft SQL Server"" and ""C:\Program Files (x86)\Microsoft SQL Server"". If it is  not ""C:\"" in your machine please change it accordingly.",
			@"3)Go to [Computer Management]->[Local users and Groups], delete those SQL server related users or groups.",
			"4)Rename RegCleanUp_xxx_xxx.txt to RegCleanUp.bat, and run it in a DOS prompt window with admin rights.",
			"5)Reboot the machine.",
			@"6)Delete ""C:\Program Files\Microsoft SQL Server"" and ""C:\Program Files (x86)\Microsoft SQL Server""",
			"If the two folders cannot be deleted due to file in use error, check whether there are any running SQL related services or applications holding the files. If any please stop them and try again.",
			"Once the above two folders are deleted, your are done, and you can go ahead to install SQL server again.",
			"\n",
			"About the Restore Script",
			"==========================",
			"In case you need to restore the stuff deleted by the cleanup script, ",
			@"1)Restore ""C:\Program Files\Microsoft SQL Server"" and ""C:\Program Files (x86)\Microsoft SQL Server""",
			"2)Rename the RegRestore_xxx_xxx.txt to RegRestore.bat and run it in DOS prompt window with admin rights, ",
			"3)Go to [Computer Management]->[Local users and Groups], add back the deleted users and groups.Add them to admin group if you don't know their permission configurations.",
			"4)Reboot the machine."
		};


		return readme;
	}

	public void SaveCleanupScript(string name, string[] result)
	{
		var folderDlg = new FolderBrowserDialog();
		folderDlg.RootFolder = Environment.SpecialFolder.MyComputer;

		//   System.Windows.Forms.SaveFileDialog dialog = new SaveFileDialog();
		Controller.UpdateProgress("Saving Cleanup script to files...");

		name = name.Replace("Computer-", "");

		if (folderDlg.ShowDialog() == DialogResult.OK)
		{
			var folder = folderDlg.SelectedPath;
			string target;
			var subFolder = DateTime.Now.ToString("MM-dd_HH_mm_ss");
			//if it is 
			if (folder.Contains(subFolder))
			{
				target = folder;
			}
			else
			{
				target = Path.Combine(folder, subFolder);

				if (!Directory.Exists(target)) Directory.CreateDirectory(target);
			}

			GetMsiExecUninstallScript();

			var fileNameMsi = Path.Combine(target, "msiexec_uninstall_" + name + ".txt");
			var readmeFile = Path.Combine(target, "readme.txt");
			var fileNameDelete = Path.Combine(target, "RegCleanUp_" + name + ".txt"); //detailed one
			var fileNameRestore = Path.Combine(target, "RegRestore_" + name + ".txt"); //outline one

			var sbAdmin = new StringBuilder();
			sbAdmin.AppendLine("REM ***********************************************");
			sbAdmin.AppendLine("REM Check whether batch is running in Admin mode...");
			sbAdmin.AppendLine("@echo off");
			sbAdmin.AppendLine("fsutil dirty query %systemdrive% >nul 2>nul");
			sbAdmin.AppendLine("if %errorlevel% NEQ 0 (");
			sbAdmin.AppendLine("echo Please run the batch with admin rights.");
			sbAdmin.AppendLine("GOTO END");
			sbAdmin.AppendLine(") ");
			sbAdmin.AppendLine("@echo on");
			sbAdmin.AppendLine("REM ***********************************************");
			sbAdmin.AppendLine("\n");


			File.WriteAllLines(readmeFile, GetReadMeTxt().ToArray());

			/*
			//msiexec /X
			//I don't want to provide this one because it is not restorable?
			File.WriteAllText(fileNameMsi, sbAdmin.ToString() + msiexec + "\n:END\n");
		   */
			//installer
			File.WriteAllText(fileNameDelete, sbAdmin + result[0]);

			//service
			foreach (var s in Services.ServiceCleanupScript)
			{
				File.AppendAllText(fileNameDelete, s + "\n\r");
				File.AppendAllText(fileNameDelete, "\n\r");
			}

			File.AppendAllText(fileNameDelete, "\n\r:END");
			//restore
			File.WriteAllText(fileNameRestore, sbAdmin + result[1]);
			foreach (var s in Services.ServiceRestoreScript)
			{
				File.AppendAllText(fileNameRestore, s + "\n\r");
				File.AppendAllText(fileNameDelete, "\n\r");
			}

			File.AppendAllText(fileNameRestore, "\n\r:END");

			Process.Start("explorer.exe", target);

			Logger.LogMsg("Cleanup script to:\n\r\"" + fileNameMsi + "\n\r" + fileNameDelete + " \"\n\r\"" +
			              fileNameRestore + "\"");
			MessageBox.Show("Cleanup script saved. Files saved to:\n" + fileNameDelete + "\n" + fileNameRestore,
				"Cleanup Script Saved Successfully", MessageBoxButtons.OK, MessageBoxIcon.Information);
			Controller.UpdateProgress("");
		}
		else
		{
			Controller.UpdateProgress("");
		}
	}

	private void exportMenu_Click(object sender, EventArgs e)
	{
		Export("", Controller.RootNode);
	}

	private void Find()
	{
		Form search = new SearchForm();
		var r = search.ShowDialog();
		if (r == DialogResult.Yes)
		{
			RegNode.FindResult.Node.TreeView.SelectedNode = RegNode.FindResult.Node;
			SetSelectedForGrid();
			if (RegNode.FindResult.IsNodeText) regTree.Focus();
			else propertyGrid.Focus();
		}
		else if (r == DialogResult.No)
		{
			MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}

		regTree.Focus();
	}

	private void findToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Find();
	}

	private void SetSelectedForGrid()
	{
		propertyGrid.ClearSelection();
		var row = RegNode.FindResult.HitRow;
		var col = RegNode.FindResult.HitCol;
		if (row >= 0 && row < propertyGrid.Rows.Count
		             && col is >= 0 and <= 2)
			propertyGrid.Rows[row].Cells[col].Selected = true;
	}

	private void findNextToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!string.IsNullOrEmpty(RegNode.LastFindText))
		{
			var isFound = RegNode.Find(RegNode.LastFindText);
			if (isFound)
			{
				RegNode.FindResult.Node.TreeView.SelectedNode = RegNode.FindResult.Node;
				SetSelectedForGrid();
				if (RegNode.FindResult.IsNodeText) regTree.Focus();
				else propertyGrid.Focus();
			}
			else
			{
				MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
	}

	private void propertyGrid_SelectionChanged(object sender, EventArgs e)
	{
		var cnt = propertyGrid.SelectedCells.Count;
		if (cnt == 0) return;
		var minCol = 0;
		var minRow = 0;
		minRow = Math.Max(propertyGrid.SelectedCells[0].RowIndex, minRow);
		minCol = Math.Max(propertyGrid.SelectedCells[0].ColumnIndex, minCol);
		for (var i = 1; i < cnt; i++)
		{
			minRow = Math.Min(propertyGrid.SelectedCells[i].RowIndex, minRow);
			minCol = Math.Min(propertyGrid.SelectedCells[i].ColumnIndex, minCol);
		}

		RegNode.SetSelectedInfo(minRow, minCol);
		//   textBox2.Text = minRow + ":" + minCol;
	}


	private void exitToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void cleanupScriptToolStripMenuItem_Click(object sender, EventArgs e)
	{
		// MessageBox.Show("Cleanup Script function is still under testing, will be released in next update.");
		//  return;

		if (Controller.ShowWarning)
		{
			Form warning = new CleanupWarning();
			var r =
				warning.ShowDialog();

			if (r == DialogResult.Cancel) return;
		}

		GenerateCleanupScript(Controller.RootNode);
	}

	private void findToolStripMenuItem1_Click(object sender, EventArgs e)
	{
		Find();
	}

	private void regTree_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			regTree.SelectedNode = e.Node;
			contextMenuStrip1.Tag = e.Node;
			contextMenuStrip1.Show(regTree, e.Location);
		}
	}

	private void copyKeyToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var text = regTree.SelectedNode.Name;
		if (!string.IsNullOrEmpty(text))
		{
			Clipboard.SetText(regTree.SelectedNode.Name);
			UpdateStatus(text + " copied to clipboard.");
		}
	}

	private void goToRegEditToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var process = new Process();
		process.StartInfo.FileName = "RegEdit.exe";
		var path = "Computer\\" + regTree.SelectedNode.Name;
		Logger.LogMsg("GotoRegEdit:" + path);
		if (!string.IsNullOrEmpty(path))
		{
			var rKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Applets\Regedit",
				true);
			if (rKey != null)
			{
				rKey.SetValue("LastKey", path);
				process.StartInfo.Arguments = "/m"; //multiple instance
				process.Start();
				Logger.LogMsg("Start RegEdit.exe with " + path);
			}
			else
			{
				//  RegistryKey rKey2 = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Applets\Regedit");


				//No one ever run regedit.exe. so just run it and close it.
				Logger.LogMsg("rKey is null! " + path);
				process.Start();
				process.Close(); //Now it shoudl have the key set.
			}
		}
	}

	private void exportToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (regTree.SelectedNode == Controller.RootNode)
			Export("", Controller.RootNode);
		else
			Export(regTree.SelectedNode.Name, regTree.SelectedNode);
	}

	private void CopySelectedCell()
	{
		var cnt = propertyGrid.SelectedCells.Count;
		if (cnt <= 0) return;
		var s = "";
		var rowIdx = 0;
		var cells = new List<MyCell>();
		foreach (var cell in propertyGrid.SelectedCells)
			if (cell.GetType() == typeof(DataGridViewTextBoxCell))
			{
				var c = (DataGridViewTextBoxCell)cell;
				cells.Add(new MyCell(c.RowIndex, c.ColumnIndex, c.Value == null ? "" : c.Value.ToString()));
			}

		cells = cells.OrderBy(p => p.RowIdx).ThenBy(p => p.ColIdx).ToList();
		var isFirst = true;
		foreach (var c in cells)
		{
			if (rowIdx != c.RowIdx)
			{
				rowIdx = c.RowIdx;
				s += "\n\r";
				isFirst = true;
			}

			//first cell
			if (isFirst)
			{
				s = s + "\"" + c.Value + "\"";
				isFirst = false;
			}
			else
			{
				s = s + "," + "\"" + c.Value + "\"";
			}
		}


		if (!string.IsNullOrEmpty(s))
		{
			Clipboard.SetText(s.Trim());
			UpdateStatus(cnt + " selected cell(s) copied to clipboard.");
		}
	}

	private void copyToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var cnt = propertyGrid.SelectedCells.Count;
		if (cnt <= 0)
		{
			UpdateStatus("Please select at least one cell to copy.");
			return;
		}

		try
		{
			CopySelectedCell();
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.Message);
		}
	}

	private void Form1_Shown(object sender, EventArgs e)
	{
		Start();
	}

	private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Form about = new AboutForm();
		about.ShowDialog();
	}

	private void readMeToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);

		path = Path.Combine(path, "Manual");
		path = Path.Combine(path, "SQLRegistryViewer Manual.pdf");

		Process.Start("explorer.exe", path);
	}

	[Obsolete("Obsolete")]
	private void Form1_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (MessageBox.Show("Are you sure you want to exit?", "Exit Confirmation", MessageBoxButtons.YesNo,
			    MessageBoxIcon.Question) == DialogResult.No)
		{
			e.Cancel = true;
		}
		else
		{
			//Need to destroy those running threads
			Controller.ShouldAbort = true;
			Text += " Closing,Please wait for a while...";
			foreach (var td in Controller.NormalThreads)
				if (td.ThreadState != ThreadState.Stopped)
					td.Abort();

			foreach (var td in Controller.BigThreads)
				if (td.ThreadState != ThreadState.Stopped)
					td.Abort();

			//Now wait for them to exit
			foreach (var td in Controller.NormalThreads) td.Join();

			foreach (var td in Controller.BigThreads) td.Join();
		}
	}


	private class MyCell
	{
		public readonly int ColIdx;
		public readonly int RowIdx;
		public readonly string Value;

		public MyCell(int ri, int ci, string v)
		{
			RowIdx = ri;
			ColIdx = ci;
			Value = v;
		}
	}
}