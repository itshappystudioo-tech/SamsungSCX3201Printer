using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using SamsungSCX3201Printer.Models;
using SamsungSCX3201Printer.Native;

namespace SamsungSCX3201Printer.Services
{
    /// <summary>
    /// Printer Service: Handles DEVMODE manipulation, RAW spooling, custom sizes, and toner control.
    /// </summary>
    public class PrinterService
    {
        private string _printerName = string.Empty;

        public PrinterService(string printerName)
        {
            _printerName = printerName;
        }

        public void SetPrinterName(string printerName)
        {
            _printerName = printerName;
        }

        /// <summary>
        /// Get current printer DEVMODE.
        /// </summary>
        public SpoolerApi.DEVMODE? GetPrinterDevMode()
        {
            IntPtr hPrinter = IntPtr.Zero;
            try
            {
                var defaults = new SpoolerApi.PRINTER_DEFAULTS
                {
                    pDatatype = IntPtr.Zero,
                    pDevMode = IntPtr.Zero,
                    DesiredAccess = SpoolerApi.PRINTER_ACCESS_USE
                };

                if (!SpoolerApi.OpenPrinter(_printerName, out hPrinter, ref defaults))
                {
                    throw new Exception($"Failed to open printer. Error: {Marshal.GetLastWin32Error()}");
                }

                int needed = 0;
                SpoolerApi.GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out needed);
                if (needed == 0) return null;

                IntPtr ptrInfo = Marshal.AllocHGlobal(needed);
                try
                {
                    if (!SpoolerApi.GetPrinter(hPrinter, 2, ptrInfo, needed, out needed))
                        return null;

                    var info = Marshal.PtrToStructure<SpoolerApi.PRINTER_INFO_2>(ptrInfo);
                    if (info.pDevMode == IntPtr.Zero)
                        return null;

                    return Marshal.PtrToStructure<SpoolerApi.DEVMODE>(info.pDevMode);
                }
                finally
                {
                    Marshal.FreeHGlobal(ptrInfo);
                }
            }
            finally
            {
                if (hPrinter != IntPtr.Zero)
                    SpoolerApi.ClosePrinter(hPrinter);
            }
        }

        /// <summary>
        /// Apply print settings including toner density, custom sizes, and eco mode.
        /// </summary>
        public bool ApplyPrintSettings(PrintSettings settings)
        {
            IntPtr hPrinter = IntPtr.Zero;
            try
            {
                var defaults = new SpoolerApi.PRINTER_DEFAULTS
                {
                    pDatatype = IntPtr.Zero,
                    pDevMode = IntPtr.Zero,
                    DesiredAccess = SpoolerApi.PRINTER_ALL_ACCESS
                };

                if (!SpoolerApi.OpenPrinter(_printerName, out hPrinter, ref defaults))
                {
                    throw new Exception($"Failed to open printer for settings. Error: {Marshal.GetLastWin32Error()}");
                }

                // Get existing DEVMODE
                int needed = 0;
                SpoolerApi.GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out needed);
                if (needed == 0) return false;

                IntPtr ptrInfo = Marshal.AllocHGlobal(needed);
                try
                {
                    if (!SpoolerApi.GetPrinter(hPrinter, 2, ptrInfo, needed, out needed))
                        return false;

                    var info = Marshal.PtrToStructure<SpoolerApi.PRINTER_INFO_2>(ptrInfo);

                    // DocumentProperties to get full DEVMODE
                    IntPtr hDevMode = IntPtr.Zero;
                    int modeSize = SpoolerApi.DocumentProperties(IntPtr.Zero, hPrinter, _printerName, IntPtr.Zero, IntPtr.Zero, 0);
                    if (modeSize <= 0)
                        return false;

                    hDevMode = Marshal.AllocHGlobal(modeSize);
                    try
                    {
                        int result = SpoolerApi.DocumentProperties(IntPtr.Zero, hPrinter, _printerName, hDevMode, IntPtr.Zero, SpoolerApi.DM_OUT_BUFFER);
                        if (result < 0)
                            return false;

                        var devMode = Marshal.PtrToStructure<SpoolerApi.DEVMODE>(hDevMode);

                        // Apply settings
                        devMode.dmFields |= SpoolerApi.DM_PAPERSIZE | SpoolerApi.DM_PRINTQUALITY |
                                            SpoolerApi.DM_COPIES | SpoolerApi.DM_COLOR |
                                            SpoolerApi.DM_ORIENTATION;

                        // Paper size
                        devMode.dmPaperSize = settings.GetWindowsPaperSize();
                        if (settings.PaperSizeName == "Custom")
                        {
                            devMode.dmFields |= SpoolerApi.DM_PAPERWIDTH | SpoolerApi.DM_PAPERLENGTH;
                            devMode.dmPaperWidth = settings.PaperWidthDevMode;
                            devMode.dmPaperLength = settings.PaperHeightDevMode;
                            devMode.dmPaperSize = 0; // Custom
                        }

                        // Print quality / DPI
                        devMode.dmPrintQuality = (short)settings.PrintQuality;

                        // Copies
                        devMode.dmCopies = (short)settings.Copies;

                        // Color mode (B&W for toner save)
                        devMode.dmColor = settings.ColorMode ? SpoolerApi.DMCOLOR_COLOR : SpoolerApi.DMCOLOR_MONOCHROME;

                        // Orientation
                        devMode.dmOrientation = (short)settings.Orientation;

                        // Duplex
                        if (settings.Duplex)
                        {
                            devMode.dmFields |= SpoolerApi.DM_DUPLEX;
                            devMode.dmDuplex = 2; // Long edge
                        }

                        // Write back to buffer
                        Marshal.StructureToPtr(devMode, hDevMode, false);

                        // Merge with driver
                        result = SpoolerApi.DocumentProperties(IntPtr.Zero, hPrinter, _printerName,
                            hDevMode, hDevMode, SpoolerApi.DM_IN_BUFFER | SpoolerApi.DM_OUT_BUFFER);
                        if (result < 0)
                            return false;

                        // Update printer info
                        info.pDevMode = hDevMode;
                        int infoSize = Marshal.SizeOf<SpoolerApi.PRINTER_INFO_2>();
                        IntPtr ptrNewInfo = Marshal.AllocHGlobal(infoSize);
                        try
                        {
                            Marshal.StructureToPtr(info, ptrNewInfo, false);
                            if (!SpoolerApi.SetPrinter(hPrinter, 2, ptrNewInfo, 0))
                            {
                                throw new Exception($"SetPrinter failed. Error: {Marshal.GetLastWin32Error()}");
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(ptrNewInfo);
                        }

                        return true;
                    }
                    finally
                    {
                        if (hDevMode != IntPtr.Zero)
                            Marshal.FreeHGlobal(hDevMode);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(ptrInfo);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Printer settings error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            finally
            {
                if (hPrinter != IntPtr.Zero)
                    SpoolerApi.ClosePrinter(hPrinter);
            }
        }

        /// <summary>
        /// Print an image with brightness/contrast adjustments.
        /// </summary>
        public void PrintImage(string imagePath, PrintSettings settings)
        {
            if (string.IsNullOrEmpty(_printerName))
                throw new InvalidOperationException("Printer not selected.");

            // Apply settings first
            ApplyPrintSettings(settings);

            // Load and adjust image
            using var original = Image.FromFile(imagePath);
            using var adjusted = AdjustImageBrightnessContrast(original, settings.LightnessPercent, settings.ContrastPercent);

            // Print via PrintDocument
            using var pd = new System.Drawing.Printing.PrintDocument();
            pd.PrinterSettings.PrinterName = _printerName;
            pd.PrinterSettings.Copies = (short)settings.Copies;

            // Custom paper size
            if (settings.PaperSizeName == "Custom")
            {
                pd.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("Custom",
                    (int)(settings.PaperWidthMm / 25.4 * 100), (int)(settings.PaperHeightMm / 25.4 * 100));
            }

            pd.DefaultPageSettings.Landscape = settings.Orientation == 2;

            pd.PrintPage += (sender, e) =>
            {
                var pageBounds = e.PageBounds;
                e.Graphics.DrawImage(adjusted, pageBounds);
                e.HasMorePages = false;
            };

            pd.Print();
        }

        /// <summary>
        /// Print a bitmap directly with custom dimensions.
        /// </summary>
        public void PrintBitmap(Bitmap bitmap, PrintSettings settings)
        {
            if (string.IsNullOrEmpty(_printerName))
                throw new InvalidOperationException("Printer not selected.");

            ApplyPrintSettings(settings);

            using var adjusted = AdjustImageBrightnessContrast(bitmap, settings.LightnessPercent, settings.ContrastPercent);

            using var pd = new System.Drawing.Printing.PrintDocument();
            pd.PrinterSettings.PrinterName = _printerName;
            pd.PrinterSettings.Copies = (short)settings.Copies;

            if (settings.PaperSizeName == "Custom")
            {
                pd.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("Custom",
                    (int)(settings.PaperWidthMm / 25.4 * 100), (int)(settings.PaperHeightMm / 25.4 * 100));
            }

            pd.DefaultPageSettings.Landscape = settings.Orientation == 2;

            pd.PrintPage += (sender, e) =>
            {
                e.Graphics.DrawImage(adjusted, e.PageBounds);
                e.HasMorePages = false;
            };

            pd.Print();
        }

        /// <summary>
        /// RAW print for ESC/P or PCL commands (advanced use).
        /// </summary>
        public void PrintRaw(byte[] data)
        {
            IntPtr hPrinter = IntPtr.Zero;
            try
            {
                var defaults = new SpoolerApi.PRINTER_DEFAULTS
                {
                    DesiredAccess = SpoolerApi.PRINTER_ACCESS_USE
                };

                if (!SpoolerApi.OpenPrinter(_printerName, out hPrinter, ref defaults))
                    throw new Exception("Failed to open printer for RAW printing.");

                var docInfo = new DOCINFOA
                {
                    pDocName = "RAW Document",
                    pDataType = "RAW"
                };

                if (StartDocPrinterA(hPrinter, 1, docInfo) == 0)
                    throw new Exception("StartDocPrinter failed.");

                if (!StartPagePrinter(hPrinter))
                    throw new Exception("StartPagePrinter failed.");

                IntPtr ptrData = Marshal.AllocHGlobal(data.Length);
                try
                {
                    Marshal.Copy(data, 0, ptrData, data.Length);
                    int written = 0;
                    if (!WritePrinter(hPrinter, ptrData, data.Length, out written))
                        throw new Exception("WritePrinter failed.");
                }
                finally
                {
                    Marshal.FreeHGlobal(ptrData);
                }

                EndPagePrinter(hPrinter);
                EndDocPrinter(hPrinter);
            }
            finally
            {
                if (hPrinter != IntPtr.Zero)
                    SpoolerApi.ClosePrinter(hPrinter);
            }
        }

        /// <summary>
        /// Adjust image brightness and contrast.
        /// </summary>
        public static Bitmap AdjustImageBrightnessContrast(Image source, int lightnessPercent, int contrastPercent)
        {
            var bmp = new Bitmap(source.Width, source.Height);
            using var g = Graphics.FromImage(bmp);

            // Build color matrix for brightness + contrast
            float brightness = lightnessPercent / 100f;
            float contrast = (100f + contrastPercent) / 100f;
            float offset = 0.5f * (1f - contrast) + brightness;

            var cm = new ColorMatrix(new float[][]
            {
                new float[] { contrast, 0, 0, 0, 0 },
                new float[] { 0, contrast, 0, 0, 0 },
                new float[] { 0, 0, contrast, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { offset, offset, offset, 0, 1 }
            });

            using var ia = new ImageAttributes();
            ia.SetColorMatrix(cm);
            g.DrawImage(source, new Rectangle(0, 0, bmp.Width, bmp.Height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, ia);

            return bmp;
        }

        #region RAW Printer API

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)]
            public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)]
            public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)]
            public string pDataType;
        }

        [DllImport("winspool.drv", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern int StartDocPrinterA(IntPtr hPrinter, int Level, [In] DOCINFOA pDocInfo);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBuf, int cbBuf, out int pcWritten);

        #endregion
    }
}
