namespace SamsungSCX3201Printer.Models
{
    /// <summary>
    /// Print settings model including toner density, custom sizes, and quality.
    /// </summary>
    public class PrintSettings
    {
        public string PrinterName { get; set; } = string.Empty;
        public string PaperSizeName { get; set; } = "A4";
        public int PaperWidthMm { get; set; } = 210;
        public int PaperHeightMm { get; set; } = 297;
        public int PrintQuality { get; set; } = 600; // DPI
        public int Copies { get; set; } = 1;
        public bool ColorMode { get; set; } = false; // false = B&W (toner save)
        public bool Duplex { get; set; } = false;
        public int Orientation { get; set; } = 1; // 1 = Portrait, 2 = Landscape

        // Darkness / Toner Density Control (-50 to +50)
        public int LightnessPercent { get; set; } = 0;
        public int ContrastPercent { get; set; } = 0;

        // Toner Save / Eco Mode
        public bool TonerSaveMode { get; set; } = true;
        public bool EcoMode { get; set; } = true;

        // Custom form dimensions in tenths of a millimeter (for DEVMODE)
        public short PaperWidthDevMode => (short)(PaperWidthMm * 10);
        public short PaperHeightDevMode => (short)(PaperHeightMm * 10);

        // Predefined paper sizes mapping to Windows DM_PAPERSIZE constants
        public short GetWindowsPaperSize()
        {
            return PaperSizeName switch
            {
                "A4" => 9,
                "A5" => 11,
                "Letter" => 1,
                "Legal" => 5,
                "B5" => 13,
                "Executive" => 7,
                "Custom" => 0, // Use dmPaperLength and dmPaperWidth
                _ => 9 // Default A4
            };
        }
    }
}
