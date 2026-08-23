using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SamsungSCX3201Printer.Models;
using SamsungSCX3201Printer.Native;
using SamsungSCX3201Printer.Services;

namespace SamsungSCX3201Printer
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private PrintSettings _settings = new();
        private PrinterService? _printerService;
        private ScannerService _scannerService = new();
        private string _selectedPrinterName = string.Empty;
        private string _connectionStatus = "Checking...";
        private string _usbStatus = "Unknown";
        private bool _isPrinterConnected;

        public event PropertyChangedEventHandler? PropertyChanged;

        public PrintSettings Settings
        {
            get => _settings;
            set { _settings = value; OnPropertyChanged(); }
        }

        public string SelectedPrinterName
        {
            get => _selectedPrinterName;
            set { _selectedPrinterName = value; OnPropertyChanged(); }
        }

        public string ConnectionStatus
        {
            get => _connectionStatus;
            set { _connectionStatus = value; OnPropertyChanged(); }
        }

        public string UsbStatus
        {
            get => _usbStatus;
            set { _usbStatus = value; OnPropertyChanged(); }
        }

        public bool IsPrinterConnected
        {
            get => _isPrinterConnected;
            set { _isPrinterConnected = value; OnPropertyChanged(); }
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshDeviceStatus();
        }

        private void RefreshDeviceStatus()
        {
            try
            {
                // Check USB connection
                var devices = UsbDetection.DetectSamsungSCX3201();
                if (devices.Any(d => d.IsConnected))
                {
                    IsPrinterConnected = true;
                    ConnectionStatus = "Connected";
                    UsbStatus = $"USB Detected ({devices.Count} device(s))";
                }
                else
                {
                    // Check via printer name
                    var allPrinters = UsbDetection.GetAllUsbPrinters();
                    var samsungPrinter = allPrinters.FirstOrDefault(p =>
                        p.Description.Contains("Samsung", StringComparison.OrdinalIgnoreCase) &&
                        p.Description.Contains("SCX-3201", StringComparison.OrdinalIgnoreCase));

                    if (samsungPrinter != null)
                    {
                        IsPrinterConnected = true;
                        ConnectionStatus = "Connected";
                        UsbStatus = "Via Printer Port";
                        SelectedPrinterName = samsungPrinter.Name;
                    }
                    else
                    {
                        IsPrinterConnected = false;
                        ConnectionStatus = "Not Connected";
                        UsbStatus = "Samsung SCX-3201 not detected";
                        SelectedPrinterName = "No printer found";
                    }
                }

                // Get printer name
                var printerName = UsbDetection.GetSCX3201PrinterName();
                if (!string.IsNullOrEmpty(printerName))
                {
                    SelectedPrinterName = printerName;
                    _printerService = new PrinterService(printerName);
                    Settings.PrinterName = printerName;
                }
                else if (allPrinters?.Count > 0)
                {
                    var firstUsb = allPrinters.FirstOrDefault();
                    if (firstUsb != null)
                    {
                        SelectedPrinterName = firstUsb.Name;
                        _printerService = new PrinterService(firstUsb.Name);
                        Settings.PrinterName = firstUsb.Name;
                    }
                }

                UpdateStatus($"Ready | Printer: {SelectedPrinterName}");
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error: {ex.Message}");
                ConnectionStatus = "Error";
            }
        }

        private void UpdateStatus(string message)
        {
            Dispatcher.Invoke(() => { txtStatus.Text = message; });
        }

        #region Button Handlers

        private void SoftwarePhotocopy_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidatePrinter()) return;

            UpdateStatus("Starting Software Photocopy... Place document on scanner bed.");

            _ = _scannerService.SoftwarePhotocopyAsync(SelectedPrinterName, Settings);
        }

        private void ScanDocument_Click(object sender, RoutedEventArgs e)
        {
            var scannerInfo = _scannerService.FindScanner();
            if (scannerInfo == null)
            {
                MessageBox.Show("Samsung SCX-3201 scanner not found. Ensure device is powered on and USB is connected.",
                    "Scanner Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int dpi = 300;
            if (cmbScanDpi.SelectedItem is ComboBoxItem dpiItem && dpiItem.Tag != null)
                int.TryParse(dpiItem.Tag.ToString(), out dpi);

            bool color = false;
            if (cmbScanMode.SelectedItem is ComboBoxItem modeItem && modeItem.Tag?.ToString() == "color")
                color = true;

            UpdateStatus($"Scanning at {dpi} DPI...");

            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                var bitmap = await _scannerService.ScanAsync(dpi, color, Settings.LightnessPercent * 10, Settings.ContrastPercent * 10);
                if (bitmap != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        imgPreview.Source = BitmapToImageSource(bitmap);
                        UpdateStatus($"Scan complete: {bitmap.Width}x{bitmap.Height} pixels");

                        if (chkAutoPrint.IsChecked == true)
                        {
                            try
                            {
                                _printerService?.PrintBitmap(bitmap, Settings);
                                UpdateStatus("Auto-print after scan completed.");
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Auto-print error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    });
                }
                else
                {
                    Dispatcher.Invoke(() => UpdateStatus("Scan failed or cancelled."));
                }
            });
        }

        private void PrintImage_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidatePrinter()) return;

            var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff|All Files|*.*",
                Title = "Select Image to Print"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                UpdateStatus($"Printing {System.IO.Path.GetFileName(dialog.FileName)}...");
                _printerService?.PrintImage(dialog.FileName, Settings);
                UpdateStatus("Print job sent successfully.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Print error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus($"Print failed: {ex.Message}");
            }
        }

        private void RefreshDevice_Click(object sender, RoutedEventArgs e)
        {
            UpdateStatus("Refreshing device status...");
            RefreshDeviceStatus();
        }

        private void cmbPaperSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbPaperSize.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "Custom")
            {
                customSizePanel.Visibility = Visibility.Visible;
            }
            else
            {
                customSizePanel.Visibility = Visibility.Collapsed;
                // Update dimensions based on selection
                if (cmbPaperSize.SelectedItem is ComboBoxItem selected)
                {
                    switch (selected.Tag?.ToString())
                    {
                        case "A4":
                            Settings.PaperWidthMm = 210;
                            Settings.PaperHeightMm = 297;
                            break;
                        case "A5":
                            Settings.PaperWidthMm = 148;
                            Settings.PaperHeightMm = 210;
                            break;
                        case "Letter":
                            Settings.PaperWidthMm = 216;
                            Settings.PaperHeightMm = 279;
                            break;
                        case "Legal":
                            Settings.PaperWidthMm = 216;
                            Settings.PaperHeightMm = 356;
                            break;
                    }
                }
            }
        }

        private void Orientation_Checked(object sender, RoutedEventArgs e)
        {
            if (rbLandscape != null && rbLandscape.IsChecked == true)
                Settings.Orientation = 2;
            else
                Settings.Orientation = 1;
        }

        #endregion

        #region Helpers

        private bool ValidatePrinter()
        {
            if (string.IsNullOrEmpty(SelectedPrinterName) || SelectedPrinterName == "No printer found")
            {
                MessageBox.Show("No Samsung SCX-3201 printer detected. Please connect the printer via USB and refresh.",
                    "Printer Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private static BitmapImage BitmapToImageSource(Bitmap bitmap)
        {
            using var memory = new MemoryStream();
            bitmap.Save(memory, ImageFormat.Png);
            memory.Position = 0;

            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.StreamSource = memory;
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.EndInit();
            bitmapImage.Freeze();
            return bitmapImage;
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }
}
