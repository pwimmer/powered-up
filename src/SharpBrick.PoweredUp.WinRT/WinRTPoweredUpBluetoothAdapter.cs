using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SharpBrick.PoweredUp.Bluetooth;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;

namespace SharpBrick.PoweredUp.WinRT;

public class WinRTPoweredUpBluetoothAdapter : IPoweredUpBluetoothAdapter
{
    /// <summary>
    /// The signal strength in dBm with which Windows reports that a device is out of range.
    /// </summary>
    private const short OutOfRangeSignalStrength = -127;

    private readonly ILogger<WinRTPoweredUpBluetoothAdapter> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="WinRTPoweredUpBluetoothAdapter"/> class.
    /// </summary>
    /// <param name="logger">The logger used to record advertisements that could not be handled.</param>
    public WinRTPoweredUpBluetoothAdapter(ILogger<WinRTPoweredUpBluetoothAdapter> logger)
    {
        _logger = logger;
    }

    public void Discover(Func<IPoweredUpBluetoothDeviceInfo, Task> discoveryHandler, CancellationToken cancellationToken = default)
    {
        var watcher = new BluetoothLEAdvertisementWatcher
        {
            ScanningMode = BluetoothLEScanningMode.Active
        };

        watcher.AdvertisementFilter.Advertisement.ServiceUuids.Add(new Guid(PoweredUpBluetoothConstants.LegoHubService));

        watcher.Received += ReceivedHandler;

        cancellationToken.Register(() =>
        {
            watcher.Stop();
            watcher.Received -= ReceivedHandler;
        });

        watcher.Start();

        async void ReceivedHandler(BluetoothLEAdvertisementWatcher watcher, BluetoothLEAdvertisementReceivedEventArgs eventArgs)
        {
            // Windows generates such an advertisement 60 seconds after the last real one. The device is not available
            // anymore then.
            if (eventArgs.RawSignalStrengthInDBm == OutOfRangeSignalStrength)
            {
                return;
            }

            var info = new PoweredUpBluetoothDeviceInfoWithMacAddress();

            if (eventArgs.Advertisement.ManufacturerData.Count > 0)
            {
                var reader = DataReader.FromBuffer(eventArgs.Advertisement.ManufacturerData[0].Data);
                var data = new byte[reader.UnconsumedBufferLength];
                reader.ReadBytes(data);

                info.ManufacturerData = data;

                try
                {
                    // Block instead of await, so that two advertisements of a hub are not handled simultaneously.
                    using var device = BluetoothLEDevice.FromBluetoothAddressAsync(eventArgs.BluetoothAddress).AsTask().GetAwaiter().GetResult();

                    info.Name = device.Name;
                }
                catch (Exception e)
                {
                    // Windows may fail to open the device. An unhandled exception would end the application here. The
                    // hub is discovered with its next advertisement instead.
                    _logger.LogWarning(e, "Unable to open the advertised Bluetooth device. The advertisement is ignored.");
                    return;
                }
            }

            info.MacAddressAsUInt64 = eventArgs.BluetoothAddress;

            await discoveryHandler(info);
        }
    }

    public async Task<IPoweredUpBluetoothDevice> GetDeviceAsync(IPoweredUpBluetoothDeviceInfo bluetoothDeviceInfo, Func<Task> onDisconnect)
    {
        var bluetoothAddress = (bluetoothDeviceInfo is PoweredUpBluetoothDeviceInfoWithMacAddress local) ? local.MacAddressAsUInt64 : throw new ArgumentException("DeviceInfo not created by adapter", nameof(bluetoothDeviceInfo));

        var device = await BluetoothLEDevice.FromBluetoothAddressAsync(bluetoothAddress);

        return new WinRTPoweredUpBluetoothDevice(device, onDisconnect);
    }


    public Task<IPoweredUpBluetoothDeviceInfo> CreateDeviceInfoByKnownStateAsync(object state)
        => Task.FromResult<IPoweredUpBluetoothDeviceInfo>(state switch
        {
            ulong address => new PoweredUpBluetoothDeviceInfoWithMacAddress() { MacAddressAsUInt64 = address },
            _ => null,
        });
}
