namespace SamsungSCX3201Printer.Models
{
    /// <summary>
    /// Device information model for detected printers/scanners.
    /// </summary>
    public class DeviceInfo
    {
        public string Name { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public string PnpDeviceId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public bool IsDefault { get; set; }
    }
}
