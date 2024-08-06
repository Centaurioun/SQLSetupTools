using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace FixMissingMSI;

public partial class Form1 : Form
{
	private static Control _lbl;
	private static Control _myform;

	public Form1()
	{
		InitializeComponent();

		_lbl = lbInfo;
		_lbl.Text = "";

		LableSwitch(false);

		Logger.SetupLog();

		MyData.Init(dataGridView1, UpdateStatus, DoneCallBack, DoneCallBack_Last);


		_myform = this;

		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		Text = Text + "  Version " + ver.Replace(".0.0", "");

		splitContainer1.SplitterDistance = splitContainer1.Panel1MinSize;

		MyFind.DataGridView1 = dataGridView1;
	}

	public void LableSwitch(bool isVisible)
	{
		rbAll.Visible
			= rbMissingOrMismatched.Visible
				= lbTotal.Visible
					= lbOK.Visible
						= lbMissing.Visible
							= lbMismatched.Visible
								= isVisible;

		lbInfo.Visible = !isVisible;
	}

	public void UpdateStatistics()
	{
		Logger.LogMsg("UpdateStatistics started.");
		lbTotal.Text = "Total: " + dataGridView1.Rows.Count;
		int mismatched = 0, missing = 0, ok = 0;
		foreach (DataGridViewRow r in dataGridView1.Rows)
			if ((CacheFileStatus)r.Cells["Status"].Value == CacheFileStatus.Mismatched)
				mismatched++;
			else if ((CacheFileStatus)r.Cells["Status"].Value == CacheFileStatus.Missing)
				missing++;
			else if ((CacheFileStatus)r.Cells["Status"].Value == CacheFileStatus.Ok)
				ok++;

		lbOK.Text = "OK: " + ok;
		lbMismatched.Text = "Mismatched: " + mismatched;
		lbMissing.Text = "Missing: " + missing;
		Logger.LogMsg("UpdateStatistics done.");
	}

	public void ShowInfo(string msg)
	{
		lbInfo.Text = msg;
		//lbInfo.Refresh();
	}

	private void SetColumnSort()
	{
		foreach (DataGridViewColumn column in dataGridView1.Columns)
			//设置自动排序
			column.SortMode = DataGridViewColumnSortMode.Automatic;
	}

	public void DoneCallBack()
	{
		_myform.BeginInvoke((MethodInvoker)delegate
		{
			lbInfo.Text = "Scan done. Formatting rows and populating grid view, may take minutes...";
			lbInfo.Refresh();
			MyData.SetRow(); //scan done, update the datasource of the gridview


			UpdateStatistics();

			UpdateColorForDataGridView();
			lbInfo.Text = "";
			lbInfo.Refresh();
			SetColumnSort();
			LableSwitch(true);

			rbAll.Visible = rbMissingOrMismatched.Visible = false;
			lbInfo.Visible = true;

			//Now call afterdone to update FixCommand
			var th = new Thread(MyData.AfterDone);
			th.Start();
		});
	}


	public void DoneCallBack_Last()
	{
		_myform.BeginInvoke((MethodInvoker)delegate
		{
			lbInfo.Visible = false;


			rbAll.Visible = rbMissingOrMismatched.Visible = true;
			menuStrip1.Enabled = true;
			rbAll.Enabled = rbMissingOrMismatched.Enabled = true;
			// lableSwitch(true);


			dataGridView1.CellClick += dataGridView1_CellClick;
		});
	}

	public void UpdateStatus(string msg) // string data, int colorAARRGGBB = 0)
	{
		if (!InvokeRequired)
			ShowInfo(msg);

		else
			_lbl.BeginInvoke((MethodInvoker)delegate { ShowInfo(msg); });
	}


	private void rbMissingOrMismatched_CheckedChanged(object sender, EventArgs e)
	{
		Enabled = false;
		//Missing/Mismtached only
		if (((RadioButton)sender).Checked)
		{
			lbInfo.Visible = true;
			lbInfo.Text = "Refreshing...may take minutes...";
			lbInfo.Refresh();
			MyData.SetFilter(dataGridView1);
			UpdateColorForDataGridView();
			UpdateStatistics();
		}
		else
		{
			lbInfo.Text = "Refreshing...may take minutes...";
			lbInfo.Refresh();
			MyData.RemoveFilter(dataGridView1);
			UpdateColorForDataGridView();
			UpdateStatistics();
		}

		lbInfo.Text = "";
		lbInfo.Refresh();
		lbInfo.Visible = false;
		Enabled = true;
	}


	private void Form1_Load(object sender, EventArgs e)
	{
		typeof(DataGridView).InvokeMember(
			"DoubleBuffered",
			BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
			null,
			dataGridView1,
			new object[] { true });
	}

	private void CopySelectedCell()
	{
		var cnt = dataGridView1.SelectedCells.Count;
		if (cnt <= 0) return;
		var s = "";
		var rowIdx = 0;
		var cells = new List<MyCell>();
		foreach (var cell in dataGridView1.SelectedCells)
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


		if (!string.IsNullOrEmpty(s)) Clipboard.SetText(s.Trim());
		// lbInfo.Text = cnt + " selected cell(s) copied to clipboard.";
	}


	private void copySelectedCellsToolStripMenuItem_Click(object sender, EventArgs e)
	{
		try
		{
			CopySelectedCell();
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.Message);
		}
	}

	private void Form1_Resize(object sender, EventArgs e)
	{
		// ResizeIt();
	}

	public void UpdateColorForDataGridView()
	{
		Logger.LogMsg("UpdateColorForDataGridView started.");
		foreach (DataGridViewRow row in dataGridView1.Rows)
			if ((CacheFileStatus)row.Cells["Status"].Value == CacheFileStatus.Missing)
			{
				row.DefaultCellStyle.BackColor = Color.OrangeRed;
				((DataGridViewButtonCell)row.Cells["FixIt"]).Value = "Fix It";
			}
			else if ((CacheFileStatus)row.Cells["Status"].Value == CacheFileStatus.Mismatched)
			{
				row.DefaultCellStyle.BackColor = Color.Yellow;
				((DataGridViewButtonCell)row.Cells["FixIt"]).Value = "Fix It";
			}

			else if ((CacheFileStatus)row.Cells["Status"].Value == CacheFileStatus.Fixed)
			{
				row.DefaultCellStyle.BackColor = Color.YellowGreen;

				row.Cells["FixIt"].Value = null;
				row.Cells["FixIt"] = new DataGridViewTextBoxCell();
			}

			else
			{
				if (row.Cells["PackageName"].Value != null)
					row.DefaultCellStyle.BackColor =
						row.Cells["PackageName"].Value.ToString().ToUpper().Contains(".MSP")
							? Color.FromArgb(255, 255, 255, 240)
							: Color.White;

				//Hide the Fix it buton
				row.Cells["FixIt"].Value = null;
				row.Cells["FixIt"] = new DataGridViewTextBoxCell();
			}

		Logger.LogMsg("UpdateColorForDataGridView done.");
	}


	private bool CopyFile(string source, string destination)
	{
		var warning = "Do you want to copy [" + source + "] to [" + destination + "] ?";
		var result = MessageBox.Show(warning, "Confirmation",
			MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
		if (result == DialogResult.OK)
		{
			File.Copy(source, destination, true);
			if (File.Exists(destination)) return true;

			MessageBox.Show("Copy [" + source + "] to [" + destination + "] failed.", "Copy failed",
				MessageBoxButtons.OK, MessageBoxIcon.Error);
			return false;
		}

		return false;
	}

	private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
	{
		if (e.ColumnIndex != -1)
			if (dataGridView1.Columns[e.ColumnIndex].Name == "FixIt") //
				//   MessageBox.Show(this.dataGridView1.Rows[e.RowIndex].Cells["PackageName"].Value.ToString());
				if ((CacheFileStatus)dataGridView1.Rows[e.RowIndex].Cells["Status"].Value == CacheFileStatus.Missing
				    || (CacheFileStatus)dataGridView1.Rows[e.RowIndex].Cells["Status"].Value ==
				    CacheFileStatus.Mismatched)
				{
					var rowIndexCellValue = (int)dataGridView1.Rows[e.RowIndex].Cells["Index"].Value;
					MyRow r = null;
					foreach (var rr in MyData.Rows)
						if (rr.Index == rowIndexCellValue)
						{
							r = rr;
							break;
						}


					if (r == null)
					{
						MessageBox.Show("Internal data error! Clicked row not found in rows!");
						return;
					}

					if (r.IsPatch)
					{
						var matchedFile = MyData.FindMsp(r.ProductName, r.PackageName, r.PatchCode);
						if (!string.IsNullOrEmpty(matchedFile))
						{
							var destination = Path.Combine(@"c:\WINDOWS\INSTALLER\", r.CachedMsiMsp);
							var copied = CopyFile(matchedFile, destination);
							if (copied)
							{
								r.Status = CacheFileStatus.Fixed;

								var row = dataGridView1.Rows[e.RowIndex];
								row.DefaultCellStyle.BackColor = Color.YellowGreen;

								row.Cells["FixIt"].Value = null;
								row.Cells["FixIt"] = new DataGridViewTextBoxCell();

								UpdateStatistics();
								Logger.LogMsg("[Copy Done]" + destination + "==>" + destination);
							}
							else
							{
								Logger.LogMsg("[Copy Failed]" + destination + "==>" + destination);
							}
						}
						else
						{
							MessageBox.Show("Missing MSP not found!\n" + r.PackageName, "File Not Found",
								MessageBoxButtons.OK,
								MessageBoxIcon.Exclamation);
						}
					}
					else

					{
						var matchedFile = MyData.FindMsi(r.ProductName, r.PackageName, r.ProductCode, r.ProductVersion,
							r.PackageCode);
						if (!string.IsNullOrEmpty(matchedFile))
						{
							var destination = Path.Combine(@"c:\WINDOWS\INSTALLER\", r.CachedMsiMsp);
							var copied = CopyFile(matchedFile, destination);
							if (copied)
							{
								r.Status = CacheFileStatus.Fixed;

								var row = dataGridView1.Rows[e.RowIndex];
								row.DefaultCellStyle.BackColor = Color.YellowGreen;

								row.Cells["FixIt"].Value = null;
								row.Cells["FixIt"] = new DataGridViewTextBoxCell();

								UpdateStatistics();
								Logger.LogMsg("[Copy Done]" + destination + "==>" + destination);
							}
							else
							{
								Logger.LogMsg("[Copy Failed]" + destination + "==>" + destination);
							}
						}

						else
						{
							MessageBox.Show("Missing MSI not found!\n" + r.PackageName, "File Not Found",
								MessageBoxButtons.OK,
								MessageBoxIcon.Exclamation);
						}
					}
				} //IF CLICK "fix it"
		//if click onte first colum
	}


	private int FixAll()
	{
		var modifed = false;
		var fixedCount = 0;
		foreach (var r in MyData.Rows)
			if (r.Status == CacheFileStatus.Mismatched || r.Status == CacheFileStatus.Missing)
			{
				var destination = Path.Combine(@"c:\WINDOWS\INSTALLER\", r.CachedMsiMsp);

				if (r.IsPatch)
				{
					var matchedFile = MyData.FindMsp(r.ProductName, r.PackageName, r.PatchCode);
					if (!string.IsNullOrEmpty(matchedFile))
					{
						Logger.LogMsg("[Found missing MSP]" + matchedFile);
						File.Copy(matchedFile, destination, true);
						if (File.Exists(destination))
						{
							r.Status = CacheFileStatus.Fixed;
							modifed = true;
							fixedCount++;
							Logger.LogMsg("[Copy Done]" + matchedFile + "==>" + destination);
						}
						else
						{
							Logger.LogMsg("[Copy Failed]" + matchedFile + "==>" + destination);
						}
					}
					else
					{
						Logger.LogMsg("[Missing MSP not found]" + matchedFile);
					}
				}
				else
				{
					var matchedFile = MyData.FindMsi(r.ProductName, r.PackageName, r.ProductCode, r.ProductVersion,
						r.PackageCode);
					if (!string.IsNullOrEmpty(matchedFile))
					{
						Logger.LogMsg("[Found missing MSI]" + matchedFile);
						File.Copy(matchedFile, destination, true);
						if (File.Exists(destination))
						{
							r.Status = CacheFileStatus.Fixed;
							modifed = true;
							fixedCount++;
							Logger.LogMsg("[Copy Done]" + matchedFile + "==>" + destination);
						}
						else
						{
							Logger.LogMsg("[Copy Failed]" + matchedFile + "==>" + destination);
						}
					}
					else
					{
						Logger.LogMsg("[Missing MSI not found]" + matchedFile);
					}
				}
			} //foreach

		if (modifed)
		{
			UpdateColorForDataGridView();
			UpdateStatistics();
		}

		return fixedCount;
	}


	private void dataGridView1_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
	{
		Enabled = false;
		//  lbInfo.Text = "Sorting and coloring...";
		//  lbInfo.Refresh();


		UpdateColorForDataGridView();


		Enabled = true;
		//lbInfo.Text = "Column sorted.";
		// lbInfo.Refresh();
	}

	public void StartScan()
	{
		Form scan = new ScanForm();
		var r = scan.ShowDialog();

		if (r == DialogResult.OK)
		{
			dataGridView1.CellClick -= dataGridView1_CellClick;
			LableSwitch(false);
			rbAll.Enabled = rbMissingOrMismatched.Enabled = false;
			menuStrip1.Enabled = false;


			MyData.RemoveDataSource();
			var th = new Thread(MyData.ScanProducts);
			th.Start();
		}
	}

	private void Form1_Shown(object sender, EventArgs e)
	{
		StartScan();
	}

	private void scanToolStripMenuItem_Click(object sender, EventArgs e)
	{
		StartScan();
	}

	private void exportToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (MyData.Rows.Count == 0)
		{
			MessageBox.Show("Empty result. Nothing to export.", "Empty Warning", MessageBoxButtons.OK,
				MessageBoxIcon.Warning);
			return;
		}


		var dialog = new SaveFileDialog();

		string fileNameTxt;
		string fileNameCsv;

		if (dialog.ShowDialog() == DialogResult.OK)
		{
			var name = Path.GetFileName(dialog.FileName);
			var shortname = Path.GetFileNameWithoutExtension(dialog.FileName);
			var path = dialog.FileName.Replace(name, "");
			fileNameTxt = Path.Combine(path, shortname + ".txt");
			fileNameCsv = Path.Combine(path, shortname + ".csv");
		}
		else
		{
			return;
		}

		lbInfo.Visible = true;
		Enabled = false;
		lbInfo.Text = "Export data to " + fileNameTxt + " as text file, may take minutes...";
		lbInfo.Refresh();
		Logger.LogMsg("Export data to " + fileNameTxt + ", may take minutes...");


		var result = Output.FormatListTxt(MyData.Rows);
		File.WriteAllText(fileNameTxt, result);

		lbInfo.Text = "Export data to " + fileNameCsv + " as csv file, may take minutes...";
		lbInfo.Refresh();
		Logger.LogMsg("Export data to " + fileNameCsv + ", may take minutes...");


		var resultCsv = Output.FormatListCsv(MyData.Rows);
		File.WriteAllText(fileNameCsv, resultCsv);


		lbInfo.Visible = false;
		Enabled = true;
		lbInfo.Text = "Done.";
		lbInfo.Refresh();
		Logger.LogMsg("Export done.");

		MessageBox.Show("Report saved to:\n" + fileNameCsv + "\n" + fileNameTxt, "File Saved", MessageBoxButtons.OK,
			MessageBoxIcon.Information);
	}

	private void logToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!File.Exists(Logger.LogFileName)) return;
		var process = new Process();
		process.StartInfo.FileName = "notepad.exe";
		process.StartInfo.Arguments = Logger.LogFileName;

		process.Start();
	}

	private void fixAllToolStripMenuItem1_Click(object sender, EventArgs e)
	{
		var warning = "Do you want to fix those missing/mismatched msi/msp automatically ?";
		var result = MessageBox.Show(warning, "Confirmation",
			MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
		if (result == DialogResult.OK)
		{
			menuStrip1.Enabled = false;
			rbAll.Enabled = rbMissingOrMismatched.Enabled = false;
			dataGridView1.Enabled = false;

			var count = FixAll();

			MessageBox.Show("Done. Fixed: " + count + " items.", "Fix All");
			// lbInfo.Text = "Fixed: " + count + " items.";
			Logger.LogMsg("Fixed: " + count + " items.");

			menuStrip1.Enabled = true;
			rbAll.Enabled = rbMissingOrMismatched.Enabled = true;
			dataGridView1.Enabled = true;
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

	private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		ver = ver.Replace(".0.0", "");

		MessageBox.Show(
			"FixMissingMSI, Version " + ver +
			"\nA tool to fix missing/mismatched installer cached MSI/MSP files\nBy Simon Su @Microsoft, 2018.1.22",
			"About", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private void Find()
	{
		Form search = new FindWhat();
		var r = search.ShowDialog();
		if (r == DialogResult.Yes)
		{
		}
		else if (r == DialogResult.No)
		{
			MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
	}

	private void findToolStripMenuItem1_Click(object sender, EventArgs e)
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
			}
			else
			{
				MessageBox.Show("Key not found!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
	}

	private void dataGridView1_SelectionChanged(object sender, EventArgs e)
	{
		var cnt = dataGridView1.SelectedCells.Count;
		if (cnt <= 0) return;

		var minRowIdx = int.MaxValue;
		var minCellIdx = int.MaxValue;
		foreach (var cell in dataGridView1.SelectedCells)
			if (cell.GetType() == typeof(DataGridViewTextBoxCell))
			{
				var c = (DataGridViewTextBoxCell)cell;
				minRowIdx = Math.Min(minRowIdx, c.RowIndex);
				minCellIdx = Math.Max(Math.Min(minCellIdx, c.ColumnIndex), 0);
			}

		MyFind.CellIdx = minCellIdx;
		MyFind.RowIdx = minRowIdx;
		MyFind.IncreaseStep();
	}

	private void manualToolStripMenuItem_Click(object sender, EventArgs e)
	{
		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);

		path = Path.Combine(path, "Manual");
		path = Path.Combine(path, "FixMissingMSI Readme.pdf");

		Process.Start("explorer.exe", path);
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