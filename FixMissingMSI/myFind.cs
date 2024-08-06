using System;
using System.Windows.Forms;

namespace FixMissingMSI;

public static class MyFind
{
	public static string LastFindText = "";

	public static DataGridView DataGridView1;
	public static int RowIdx, CellIdx = 1;

	public static void IncreaseStep()
	{
		var rowCnt = DataGridView1.Rows.Count;
		var columnsCnt = DataGridView1.ColumnCount;
		CellIdx++;
		if (CellIdx >= columnsCnt)
		{
			RowIdx++;
			if (RowIdx >= rowCnt) RowIdx = 0;
			CellIdx = 1; //first column is the action column,so from 1 to search
		}
	}

	public static bool Find(string what)
	{
		if (LastFindText == "") return false;
		var whatLowercase = what;
		var processCnt = 0;
		var totalCells = DataGridView1.Rows.Count * (DataGridView1.ColumnCount - 1);

		while (true)
			try
			{
				var rowCnt = DataGridView1.Rows.Count;
				for (var r = RowIdx; r < rowCnt; r++)
				{
					var row = DataGridView1.Rows[r];
					var cnt = row.Cells.Count;
					for (var i = CellIdx; i < cnt; i++)
					{
						processCnt++;

						if (row.Cells[i].Value != null &&
						    row.Cells[i].Value.ToString().Contains(whatLowercase))
						{
							RowIdx = r;
							CellIdx = i;
							DataGridView1.CurrentCell = row.Cells[i];

							return true;
						}
					}

					//Need to set cellIdex=1, if the first row scan doesn't have match
					CellIdx = 1;
				}

				//if we reach here, means it is not found to the end. need to
				if (processCnt >= totalCells) break;
				RowIdx = 0;
				CellIdx = 1;
			}
			catch (Exception exc)
			{
				MessageBox.Show(exc.ToString());
			} //while true

		return false;
	}
}