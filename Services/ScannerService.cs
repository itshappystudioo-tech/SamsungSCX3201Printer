using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using WIA;

namespace SamsungSCX3201Printer.Services
{
    /// <summary>
    /// WIA Scanner Service for Samsung SCX-3201 All-in-One.
    /// Handles scanning and Software Photocopy (Scan -> Print).
    /// </summary>
    public class ScannerService
    {
        private const string WIA_DEVICE_TYPE_SCANNER = "{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}";

        /// <summary>
        /// Find Samsung SCX-3201 scanner device.
        /// </summary>
        public DeviceInfo? FindScanner()
        {
            try
            {
                var deviceManager = new DeviceManager();

                foreach (DeviceInfo info in deviceManager.DeviceInfos)
                {
                    if (info.Type == WiaDeviceType.ScannerDeviceType)
                    {
                        string? name = null;
                        try { name = info.Properties["Name"].get_Value()?.ToString(); }
                        catch { }

                        string? manufacturer = null;
                        try { manufacturer = info.Properties["Manufacturer"].get_Value()?.ToString(); }
                        catch { }

                        if (!string.IsNullOrEmpty(name) &&
                            (name.Contains("Samsung", StringComparison.OrdinalIgnoreCase) ||
                             name.Contains("SCX-3201", StringComparison.OrdinalIgnoreCase) ||
                             (!string.IsNullOrEmpty(manufacturer) && manufacturer.Contains("Samsung", StringComparison.OrdinalIgnoreCase))))
                        {
                            return new DeviceInfo
                            {
                                Name = name ?? "Samsung SCX-3201 Scanner",
                                DeviceId = info.DeviceID,
                                IsConnected = true
                            };
                        }
                    }
                }
            }
            catch (COMException comEx)
            {
                // WIA not available or no scanner
                System.Diagnostics.Debug.WriteLine($"WIA COM Exception: {comEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FindScanner error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Scan a document with specified DPI and color mode.
        /// </summary>
        public async Task<Bitmap?> ScanAsync(int dpi = 300, bool color = false, int brightness = 0, int contrast = 0)
        {
            return await Task.Run(() => Scan(dpi, color, brightness, contrast));
        }

        /// <summary>
        /// Synchronous scan method.
        /// </summary>
        public Bitmap? Scan(int dpi = 300, bool color = false, int brightness = 0, int contrast = 0)
        {
            try
            {
                var deviceManager = new DeviceManager();
                Device? wiaDevice = null;

                foreach (DeviceInfo info in deviceManager.DeviceInfos)
                {
                    if (info.Type == WiaDeviceType.ScannerDeviceType)
                    {
                        string? name = null;
                        try { name = info.Properties["Name"].get_Value()?.ToString(); }
                        catch { }

                        if (!string.IsNullOrEmpty(name) &&
                            (name.Contains("Samsung", StringComparison.OrdinalIgnoreCase) ||
                             name.Contains("SCX-3201", StringComparison.OrdinalIgnoreCase) ||
                             name.Contains("3200", StringComparison.OrdinalIgnoreCase)))
                        {
                            wiaDevice = info.Connect();
                            break;
                        }
                    }
                }

                // If no Samsung scanner found, try first available scanner
                if (wiaDevice == null)
                {
                    foreach (DeviceInfo info in deviceManager.DeviceInfos)
                    {
                        if (info.Type == WiaDeviceType.ScannerDeviceType)
                        {
                            wiaDevice = info.Connect();
                            break;
                        }
                    }
                }

                if (wiaDevice == null)
                {
                    MessageBox.Show("No scanner device found. Please ensure Samsung SCX-3201 is connected and powered on.",
                        "Scanner Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return null;
                }

                var item = wiaDevice.Items[1];

                // Set scan properties
                try { item.Properties["6147"].set_Value(dpi); } catch { } // Horizontal resolution
                try { item.Properties["6148"].set_Value(dpi); } catch { } // Vertical resolution
                try { item.Properties["6149"].set_Value(0); } catch { } // Horizontal start position
                try { item.Properties["6150"].set_Value(0); } catch { } // Vertical start position
                try { item.Properties["6151"].set_Value((int)(8.5 * dpi)); } catch { } // Horizontal extent (Letter width)
                try { item.Properties["6152"].set_Value((int)(11 * dpi)); } catch { } // Vertical extent (Letter height)

                // Brightness / Contrast (WIA properties)
                try { item.Properties["6154"].set_Value(brightness); } catch { } // Brightness (-1000 to 1000)
                try { item.Properties["6155"].set_Value(contrast); } catch { } // Contrast (-1000 to 1000)

                // Color mode: 1 = B&W, 2 = Grayscale, 4 = Color
                int colorMode = color ? 4 : 1;
                try { item.Properties["6146"].set_Value(colorMode); } catch { }

                // Scan
                var imageFile = (ImageFile)item.Transfer(FormatID.wiaFormatJPEG);

                if (imageFile == null || imageFile.FileData == null)
                    return null;

                byte[] imageBytes = (byte[])imageFile.FileData.BinaryData;
                using var ms = new MemoryStream(imageBytes);
                var bitmap = new Bitmap(ms);

                return bitmap;
            }
            catch (COMException comEx)
            {
                if ((uint)comEx.HResult == 0x80210015) // WIA_ERROR_PAPER_EMPTY
                {
                    MessageBox.Show("Scanner is empty. Please place a document and try again.",
                        "No Document", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else if ((uint)comEx.HResult == 0x80210006) // WIA_ERROR_BUSY
                {
                    MessageBox.Show("Scanner is busy. Please wait and try again.",
                        "Scanner Busy", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    MessageBox.Show($"Scanning error: {comEx.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected scanning error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        /// <summary>
        /// Software Photocopy: Scan document and immediately print with toner save settings.
        /// </summary>
        public async Task SoftwarePhotocopyAsync(string printerName, Models.PrintSettings printSettings)
        {
            var scanner = FindScanner();
            if (scanner == null)
            {
                MessageBox.Show("Samsung SCX-3201 scanner not found.", "Scanner Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var bitmap = await ScanAsync(printSettings.PrintQuality, false, printSettings.LightnessPercent * 10, printSettings.ContrastPercent * 10);
            if (bitmap == null)
                return;

            try
            {
                var printerService = new PrinterService(printerName);

                // Force toner save for photocopy
                printSettings.TonerSaveMode = true;
                printSettings.EcoMode = true;
                printSettings.ColorMode = false; // B&W for copies

                printerService.PrintBitmap(bitmap, printSettings);

                MessageBox.Show("Software photocopy completed successfully!", "Done", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Photocopy error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                bitmap.Dispose();
            }
        }

        /// <summary>
        /// Preview scan (lower DPI for faster preview).
        /// </summary>
        public async Task<Bitmap?> PreviewScanAsync()
        {
            return await ScanAsync(150, false, 0, 0);
        }
    }

    /// <summary>
    /// Device info for scanner.
    /// </summary>
    public class DeviceInfo
    {
        public string Name { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
    }
}
