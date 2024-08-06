using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace SQLReg;

public partial class ScanForm : Form
{
	public static bool IsCachedMode;

	public ScanForm()
	{
		InitializeComponent();
		Init();
	}

	private void Init()
	{
		InitProductList();
		InitCacheFiles();
	}

	private void InitCacheFiles()
	{
		var cachedFiles = GetCachedFile();
		comboBox1.DataSource = cachedFiles;

		if (IsCachedMode && cachedFiles.Count > 0)
		{
			txtSetupSrc.Enabled = btnBrowse.Enabled = false;
			radioButton1.Checked = false;
			radioButton2.Checked = true;
		}
		else
		{
			comboBox1.Enabled = false;
			txtSetupSrc.Enabled = btnBrowse.Enabled = true;
			radioButton1.Checked = true;
			radioButton2.Checked = false;


			if (cachedFiles.Count == 0) radioButton2.Enabled = false;
		}
	}

	private void InitProductList()
	{
		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
		path = Path.Combine(path, "MetaData");
		if (!Directory.Exists(path))
		{
			Logger.LogMsg("[scanForm Init]Data folder doesn't exist:" + path);
			return;
		}

		var file = Path.Combine(path, "LatestSQLVersion.txt");
		if (!File.Exists(file))
		{
			Logger.LogMsg("[scanForm Init]File doesn't exist:" + file);
			return;
		}

		var content = File.ReadAllLines(file);
		foreach (var s in content)
		{
			if (string.IsNullOrEmpty(s)) continue;
			listBox1.Items.Add(s);
		}


		if (Controller.LastSqlSetupSource.Trim() != "") txtSetupSrc.Text = Controller.LastSqlSetupSource.Trim();
	}

	private List<string> GetCachedFile()
	{
		var result = new List<string>();
		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
		path = Path.Combine(path, "Cache");
		if (!Directory.Exists(path))
		{
			Logger.LogMsg("[scanForm Init]Cache folder doesn't exist:" + path);
			return result;
		}

		string[] fileTypes = { "*.xml" };
		//it require .NET 4.5
		//  var xmlFiles = fileTypes.SelectMany(p => di.EnumerateFiles(p, SearchOption.AllDirectories)).OrderByDescending(fi=>fi.CreationTime);
		var xmlFiles = Utility.GetFilesFromFolder(path, fileTypes);


		foreach (var f in xmlFiles)
			try
			{
				result.Add(f);
			}
			catch (Exception ex)
			{
				Logger.LogError("[GetCachedFile]:" + ex.Message);
			}

		return result;
	}

	private void btnScan_Click(object sender, EventArgs e)
	{
		var folder = txtSetupSrc.Text.Trim();

		if (radioButton1.Checked)
		{
			if (folder == "")
			{
				var r = MessageBox.Show
				("SQL setup media folder is not specified, the result could be incompleted.\nPlease click OK to Scan anyway, or Cancle to cancel this operation.",
					"Warning", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
				if (r == DialogResult.OK)
				{
					//do nothing
				}
				else
				{
					return;
				}
			}
			else
			{
				if (folder.Length <= 3)
				{
					MessageBox.Show(
						"The length of the SQL Setup media folder is too short. It should be at least 4 characters).",
						"Warning",
						MessageBoxButtons.OK, MessageBoxIcon.Warning);
					return;
				}

				if (!Directory.Exists(folder))
				{
					MessageBox.Show(folder + " doesnt exist!", "Warning",
						MessageBoxButtons.OK, MessageBoxIcon.Warning);
					return;
				}
			}


			//Now the folder is empty or valid folder
			Controller.CachedMetaDataFile = "";
			Controller.SqlSetupSource = folder;
			DialogResult = DialogResult.OK;
		}
		else //use cached file
		{
			var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
			path = Path.Combine(path, "Cache");

			Controller.CachedMetaDataFile =
				Path.Combine(path, comboBox1.SelectedItem.ToString());
			//Now the folder is empty or valid folder
			Controller.SqlSetupSource = "";
			DialogResult = DialogResult.OK;
		}
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.Cancel;
	}

	private void btnBrowse_Click(object sender, EventArgs e)
	{
		var dialog = new FolderBrowserDialog();
		var setupSource = "";
		while (true)
		{
			dialog.ShowNewFolderButton = false;
			dialog.RootFolder = Environment.SpecialFolder.MyComputer;
			if (dialog.ShowDialog() == DialogResult.OK)
			{
				//  MessageBox.Show("You selected: " + dialog.FileName);


				if (dialog.SelectedPath.Length == 3)
				{
					var dr = MessageBox.Show("Root drive is not allowed, please choose a folder instead.", "Warning",
						MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
					if (dr == DialogResult.OK) continue;

					dialog.SelectedPath = "";
					break;
				}

				if (dialog.SelectedPath.Length > 3)
				{
					setupSource = dialog.SelectedPath;
					break;
				}

				setupSource = "";
				break;
			}

			setupSource = "";
			break;
		} //while

		if (setupSource != "") txtSetupSrc.Text = setupSource;
	}

	private void radioButton1_CheckedChanged(object sender, EventArgs e)
	{
		if (radioButton1.Checked)
		{
			txtSetupSrc.Enabled = true;
			btnBrowse.Enabled = true;
			comboBox1.Enabled = false;
			IsCachedMode = false;
		}
		else
		{
			txtSetupSrc.Enabled = false;
			btnBrowse.Enabled = false;
			comboBox1.Enabled = true;
			IsCachedMode = true;
		}
	}
}