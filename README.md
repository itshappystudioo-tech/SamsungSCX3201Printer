# Samsung SCX-3201 Universal Printer Controller

**Plug-and-Play Desktop Application** for Samsung SCX-3201 All-in-One Printer with advanced Toner Control, Custom Print Sizes, WIA Scanning, and Software Photocopy.

---

## Features

| Feature | Description |
|---------|-------------|
| **Plug-and-Play USB Detection** | Auto-detects Samsung SCX-3201 via USB VID `04E8` / PID `3441` using WMI |
| **Toner Density Control** | Programmatic DEVMODE manipulation — Eco Mode, Toner Save, Lightness/Contrast sliders |
| **Custom Print Sizes** | Medical Rx slips, Invoices, A4, A5, Letter, Legal, or fully custom dimensions |
| **WIA Scanning** | Full Windows Image Acquisition integration for scanning documents |
| **Software Photocopy** | One-click Scan → Adjust → Auto-Print with low toner density |
| **RAW Spooling** | Direct GDI/RAW print stream support without driver dependency crashes |

---

## Prerequisites

1. **Windows 10/11** (64-bit)
2. **.NET 6.0 SDK** or later — [Download here](https://dotnet.microsoft.com/download)
3. **Samsung SCX-3201 printer drivers** installed (for the Windows Spooler to recognize the device)
4. **Visual Studio 2022** (optional, for GUI design) OR **dotnet CLI** (command-line only)

### Verify .NET Installation
```cmd
dotnet --version
```
Output should show `6.0.xxx` or higher.

---

## Project Structure

```
SamsungSCX3201Printer/
├── SamsungSCX3201Printer.sln
├── SamsungSCX3201Printer.csproj
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
├── Native/
│   ├── SpoolerApi.cs          # Windows Spooler API P/Invoke (DEVMODE, SetPrinter, DocumentProperties)
│   ├── UsbDetection.cs        # USB VID/PID detection via WMI
│   └── Win32Structs.cs        # Additional Win32 interop structures
├── Services/
│   ├── PrinterService.cs      # Print logic, DEVMODE manipulation, RAW spooling
│   └── ScannerService.cs      # WIA scanning and Software Photocopy
├── Models/
│   ├── PrintSettings.cs       # Data model for print configuration
│   └── DeviceInfo.cs          # USB/Printer device info model
└── Converters/
    └── PercentageConverter.cs # WPF value converters for UI binding
```

---

## Build & Run Instructions

### Method 1: Using Visual Studio 2022 (Recommended for GUI editing)

1. **Open the solution:**
   ```
   Double-click SamsungSCX3201Printer.sln
   ```

2. **Restore NuGet packages:**
   ```
   Build → Restore NuGet Packages
   ```

3. **Build the project:**
   ```
   Build → Build Solution (Ctrl+Shift+B)
   ```

4. **Run:**
   ```
   Debug → Start Without Debugging (Ctrl+F5)
   ```

### Method 2: Using Command Line (dotnet CLI)

1. **Navigate to project folder:**
   ```cmd
   cd SamsungSCX3201Printer
   ```

2. **Restore packages:**
   ```cmd
   dotnet restore
   ```

3. **Build:**
   ```cmd
   dotnet build
   ```

4. **Run:**
   ```cmd
   dotnet run
   ```

5. **Publish (for distribution):**
   ```cmd
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ./publish
   ```
   The single `.exe` file will be in `./publish/SamsungSCX3201Printer.exe`

---

## How It Works

### 1. USB Plug-and-Play Detection
```csharp
// Detects Samsung SCX-3201 via WMI Win32_PnPEntity
// VID: 04E8 (Samsung Electronics)
// PID: 3441 (SCX-3200/3201 Series)
var devices = UsbDetection.DetectSamsungSCX3201();
```

### 2. Toner Density / Darkness Control
```csharp
// Programmatically modifies DEVMODE structure via DocumentProperties()
// Forces B&W mode, sets custom DPI, applies Eco/Toner Save flags
var devMode = printerService.GetPrinterDevMode();
devMode.dmColor = DMCOLOR_MONOCHROME;  // Toner save
printerService.ApplyPrintSettings(settings);
```

### 3. Custom Paper Sizes
- Select predefined sizes (A4, A5, Letter, Legal) or enter custom mm dimensions
- DEVMODE `dmPaperSize = 0` triggers custom `dmPaperWidth` / `dmPaperLength`
- No pre-installed driver forms required

### 4. WIA Scanning
```csharp
// Uses WIA COM interop
var imageFile = (ImageFile)item.Transfer(FormatID.wiaFormatJPEG);
```
- Supports 150/300/600 DPI
- Color / Grayscale / Black & White modes
- Brightness/Contrast adjustments before output

### 5. Software Photocopy
- Click **"Software Photocopy"** button
- App scans the document → applies toner-save settings → sends directly to print spooler
- Zero user intervention after placing the document

---

## Windows APIs Used

| API | Purpose |
|-----|---------|
| `winspool.drv` | `SetPrinter`, `GetPrinter`, `DocumentProperties`, `OpenPrinter`, `WritePrinter` |
| `gdi32.dll` | `CreateDC`, `DeleteDC`, `GetDeviceCaps` |
| `WIA (COM)` | Windows Image Acquisition for scanning |
| `WMI` | `Win32_PnPEntity`, `Win32_Printer` for USB detection |
| `System.Drawing` | GDI+ bitmap manipulation, ColorMatrix for brightness/contrast |

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| "Scanner not found" | Ensure Samsung SCX-3201 is powered ON and USB cable is connected. Check Device Manager → Imaging Devices. |
| "Printer not found" | Install official Samsung SCX-3201 drivers first. App detects via driver name. |
| Prints too dark | Enable **Toner Save Mode** and increase **Lightness** slider to +20~+30. |
| Custom size not working | Select "Custom Size" from dropdown, then enter exact Width/Height in mm. |
| Build errors about WIA | Ensure `System.Management` NuGet package is restored. Run `dotnet restore`. |

---

## License

MIT License — Use freely for personal or commercial purposes.

---

## Author

Built for Samsung SCX-3201 All-in-One Printer users who need granular control over print density and custom paper sizes.
