using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using SecureServerBackup.Models;

namespace SecureServerBackup.Windows
{
	public partial class RestoreItemSelectionWindow : Window
	{
		private readonly RestorePoint _restorePoint;

		public RestoreItemSelectionWindow(AvailableBackupInfo backup, RestorePoint restorePoint)
		{
			InitializeComponent();

			ArgumentNullException.ThrowIfNull(backup);
			ArgumentNullException.ThrowIfNull(restorePoint);

			Backup = backup;
			_restorePoint = restorePoint;
			txtSummary.Text = $"Restore point: {restorePoint.DisplayName}\nSource: {restorePoint.FilePath}";

			Loaded += OnLoadedAsync;
		}

		public AvailableBackupInfo Backup { get; }

		public RestorePoint RestorePoint => _restorePoint;

		public IReadOnlyList<string> SelectedItems { get; private set; } = Array.Empty<string>();

		private async void OnLoadedAsync(object sender, RoutedEventArgs e)
		{
			pnlLoading.Visibility = Visibility.Visible;
			lstBackupItems.Visibility = Visibility.Collapsed;
			btnNext.IsEnabled = false;

			IReadOnlyList<string> items;
			try
			{
				txtLoadingStatus.Text = "Loading backup contents…";
				items = await Task.Run(() => RestoreWindowNew.GetBackupItemsForRestorePoint(_restorePoint));
			}
			catch (Exception ex)
			{
				pnlLoading.Visibility = Visibility.Collapsed;
				CustomDialogService.ShowWarning(this, $"Failed to load backup contents: {ex.Message}", "Load Error");
				DialogResult = false;
				Close();
				return;
			}

			// Populate list in batches so the UI stays responsive
			txtLoadingStatus.Text = $"Populating list ({items.Count} items)…";
			pbLoading.IsIndeterminate = false;
			pbLoading.Maximum = items.Count;
			pbLoading.Value = 0;

			const int batchSize = 200;
			int added = 0;

			foreach (string item in items.Where(item => !string.IsNullOrWhiteSpace(item)))
			{
				lstBackupItems.Items.Add(item);
				added++;

				if (added % batchSize == 0)
				{
					pbLoading.Value = added;
					// Yield to the dispatcher so the progress bar updates
					await Task.Yield();
				}
			}

			pnlLoading.Visibility = Visibility.Collapsed;
			lstBackupItems.Visibility = Visibility.Visible;
			btnNext.IsEnabled = lstBackupItems.Items.Count > 0;

			if (lstBackupItems.Items.Count == 0)
			{
				CustomDialogService.ShowWarning(this, "No selectable files or folders were found for the selected restore point.", "Restore Items Unavailable");
				DialogResult = false;
				Close();
			}
		}

		private void Next_Click(object sender, RoutedEventArgs e)
		{
			List<string> selectedItems = lstBackupItems.SelectedItems.Cast<object>()
				.Select(item => item?.ToString() ?? string.Empty)
				.Where(item => !string.IsNullOrWhiteSpace(item))
				.ToList();

			if (selectedItems.Count == 0)
			{
				CustomDialogService.ShowWarning(this, "Please select at least one file or folder to continue.", "Restore Items Required");
				return;
			}

			SelectedItems = selectedItems;
			DialogResult = true;
		}

		private void Cancel_Click(object sender, RoutedEventArgs e)
		{
			DialogResult = false;
			Close();
		}
	}
}