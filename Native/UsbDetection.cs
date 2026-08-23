using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using SamsungSCX3201Printer.Models;

namespace SamsungSCX3201Printer.Native
{
    /// <summary>
    /// USB Device Detection for Samsung SCX-3201 Plug-and-Play.
    /// Uses WMI and SetupAPI for robust detection.
    /// </summary>
    public static class UsbDetection
    {
        // Samsung Electronics Co., Ltd
        public const string SAMSUNG_VID = "04E8";
        // Samsung SCX-3200/3201 Series
        public const string SCX3201_PID = "3441";

        public static readonly string SCX3201_HARDWARE_ID = $"USB\\VID_{SAMSUNG_VID}&PID_{SCX3201_PID}";

        /// <summary>
        /// Detect Samsung SCX-3201 via WMI Win32_PnPEntity.
        /// </summary>
        public static List<DeviceInfo> DetectSamsungSCX3201()
        {
            var devices = new List<DeviceInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity WHERE DeviceID LIKE '%USB%'");

                foreach (ManagementObject device in searcher.Get())
                {
                    string? deviceId = device["DeviceID"]?.ToString();
                    string? name = device["Name"]?.ToString();
                    string? status = device["Status"]?.ToString();
                    string? description = device["Description"]?.ToString();
                    string? pnpDeviceId = device["PNPDeviceID"]?.ToString();

                    if (!string.IsNullOrEmpty(pnpDeviceId) &&
                        pnpDeviceId.Contains($"VID_{SAMSUNG_VID}", StringComparison.OrdinalIgnoreCase) &&
                        pnpDeviceId.Contains($"PID_{SCX3201_PID}", StringComparison.OrdinalIgnoreCase))
                    {
                        devices.Add(new DeviceInfo
                        {
                            Name = name ?? "Samsung SCX-3201",
                            DeviceId = deviceId ?? pnpDeviceId,
                            PnpDeviceId = pnpDeviceId,
                            Status = status ?? "Unknown",
                            Description = description ?? "Samsung SCX-3201 Series",
                            IsConnected = string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"WMI detection error: {ex.Message}");
            }

            // Fallback: Also check Win32_USBHub and Win32_Printer
            if (devices.Count == 0)
            {
                devices.AddRange(DetectViaPrinterPort());
            }

            return devices;
        }

        /// <summary>
        /// Alternative detection via Win32_Printer using port names containing USB.
        /// </summary>
        private static List<DeviceInfo> DetectViaPrinterPort()
        {
            var devices = new List<DeviceInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_Printer WHERE PortName LIKE 'USB%'");

                foreach (ManagementObject printer in searcher.Get())
                    {
                        string? name = printer["Name"]?.ToString();
                        string? portName = printer["PortName"]?.ToString();
                        string? driverName = printer["DriverName"]?.ToString();
                        string? status = printer["Status"]?.ToString();
                        bool? isDefault = (bool?)printer["Default"];

                        if (!string.IsNullOrEmpty(driverName) &&
                            driverName.Contains("Samsung", StringComparison.OrdinalIgnoreCase) &&
                            driverName.Contains("SCX-3201", StringComparison.OrdinalIgnoreCase))
                        {
                            devices.Add(new DeviceInfo
                            {
                                Name = name ?? "Samsung SCX-3201",
                                DeviceId = portName ?? "USB001",
                                PnpDeviceId = $"USB\\VID_{SAMSUNG_VID}&PID_{SCX3201_PID}",
                                Status = status ?? "OK",
                                Description = driverName,
                                IsConnected = string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Printer WMI detection error: {ex.Message}");
            }

            return devices;
        }

        /// <summary>
        /// Get all USB-connected printers.
        /// </summary>
        public static List<DeviceInfo> GetAllUsbPrinters()
        {
            var printers = new List<DeviceInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Printer");

                foreach (ManagementObject printer in searcher.Get())
                {
                    string? name = printer["Name"]?.ToString();
                    string? portName = printer["PortName"]?.ToString();
                    string? driverName = printer["DriverName"]?.ToString();
                    string? status = printer["Status"]?.ToString();
                    bool? isDefault = (bool?)printer["Default"];
                    bool? isNetwork = (bool?)printer["Network"];

                    // Only local USB printers
                    if (isNetwork != true && !string.IsNullOrEmpty(portName) &&
                        portName.StartsWith("USB", StringComparison.OrdinalIgnoreCase))
                    {
                        printers.Add(new DeviceInfo
                        {
                            Name = name ?? "Unknown Printer",
                            DeviceId = portName,
                            PnpDeviceId = portName,
                            Status = status ?? "Unknown",
                            Description = driverName ?? "Local USB Printer",
                            IsConnected = string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase),
                            IsDefault = isDefault ?? false
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetAllUsbPrinters error: {ex.Message}");
            }

            return printers;
        }

        /// <summary>
        /// Check if Samsung SCX-3201 is currently connected.
        /// </summary>
        public static bool IsSCX3201Connected()
        {
            return DetectSamsungSCX3201().Any(d => d.IsConnected);
        }

        /// <summary>
        /// Get the default Samsung SCX-3201 printer name.
        /// </summary>
        public static string? GetSCX3201PrinterName()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_Printer WHERE Default = True");

                foreach (ManagementObject printer in searcher.Get())
                {
                    string? name = printer["Name"]?.ToString();
                    string? driverName = printer["DriverName"]?.ToString();

                    if (!string.IsNullOrEmpty(name) &&
                        !string.IsNullOrEmpty(driverName) &&
                        driverName.Contains("Samsung", StringComparison.OrdinalIgnoreCase) &&
                        driverName.Contains("SCX-3201", StringComparison.OrdinalIgnoreCase))
                    {
                        return name;
                    }
                }

                // Fallback: Return any Samsung SCX-3201 printer
                using var searcher2 = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_Printer WHERE DriverName LIKE '%Samsung%SCX-3201%'");

                foreach (ManagementObject printer in searcher2.Get())
                {
                    string? name = printer["Name"]?.ToString();
                    if (!string.IsNullOrEmpty(name))
                        return name;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetSCX3201PrinterName error: {ex.Message}");
            }

            return null;
        }
    }
}
