using System;
using System.Threading;
using System.Threading.Tasks;
using SharpBrick.PoweredUp.Bluetooth;
using Xunit;

namespace SharpBrick.PoweredUp;

/// <summary>
/// Tests how <see cref="BluetoothKernel"/> connects to a hub.
/// </summary>
public class BluetoothKernelTest
{
    /// <summary>
    /// A device that does not return the requested service or characteristic must cause a meaningful exception.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public async Task ConnectAsync_NotReachable_Throws(bool hasService, bool hasCharacteristic)
    {
        var bluetooth = new FakeBluetooth(hasService, hasCharacteristic);
        using var kernel = new BluetoothKernel(bluetooth);

        await Assert.ThrowsAsync<BluetoothConnectionException>(() => kernel.ConnectAsync(() => Task.CompletedTask));

        Assert.False(kernel.IsConnected);

        // The caller releases the device after a failed connection.
        await kernel.DisconnectAsync();
        Assert.True(bluetooth.DeviceDisposed);
    }

    /// <summary>
    /// A device that returns the service and the characteristic is connected.
    /// </summary>
    [Fact]
    public async Task ConnectAsync_Reachable_IsConnected()
    {
        using var kernel = new BluetoothKernel(new FakeBluetooth(true, true));

        await kernel.ConnectAsync(() => Task.CompletedTask);

        Assert.True(kernel.IsConnected);
    }

    /// <summary>
    /// Simulates the Bluetooth adapter and a device.
    /// </summary>
    private sealed class FakeBluetooth : IPoweredUpBluetoothAdapter, IPoweredUpBluetoothDevice
    {
        private readonly bool _hasService;
        private readonly bool _hasCharacteristic;

        /// <summary>Initializes a new instance of the <see cref="FakeBluetooth"/> class.</summary>
        public FakeBluetooth(bool hasService, bool hasCharacteristic)
        {
            _hasService = hasService;
            _hasCharacteristic = hasCharacteristic;
        }

        /// <summary>Gets whether the device was released.</summary>
        public bool DeviceDisposed { get; private set; }

        /// <inheritdoc/>
        public string Name => "Fake";

        /// <inheritdoc/>
        public void Discover(Func<IPoweredUpBluetoothDeviceInfo, Task> discoveryHandler, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<IPoweredUpBluetoothDevice> GetDeviceAsync(IPoweredUpBluetoothDeviceInfo bluetoothDeviceInfo, Func<Task> onDisconnect)
            => Task.FromResult<IPoweredUpBluetoothDevice>(this);

        /// <inheritdoc/>
        public Task<IPoweredUpBluetoothDeviceInfo> CreateDeviceInfoByKnownStateAsync(object state)
            => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<IPoweredUpBluetoothService> GetServiceAsync(Guid serviceId)
            => Task.FromResult<IPoweredUpBluetoothService>(_hasService ? new FakeService(_hasCharacteristic) : null);

        /// <inheritdoc/>
        public void Dispose() => DeviceDisposed = true;
    }

    /// <summary>
    /// Simulates a Bluetooth service and its characteristic.
    /// </summary>
    private sealed class FakeService : IPoweredUpBluetoothService, IPoweredUpBluetoothCharacteristic
    {
        private readonly bool _hasCharacteristic;

        /// <summary>Initializes a new instance of the <see cref="FakeService"/> class.</summary>
        public FakeService(bool hasCharacteristic)
        {
            _hasCharacteristic = hasCharacteristic;
        }

        /// <inheritdoc cref="IPoweredUpBluetoothService.Uuid"/>
        public Guid Uuid => Guid.Empty;

        /// <inheritdoc/>
        public Task<IPoweredUpBluetoothCharacteristic> GetCharacteristicAsync(Guid guid)
            => Task.FromResult<IPoweredUpBluetoothCharacteristic>(_hasCharacteristic ? this : null);

        /// <inheritdoc/>
        public Task<bool> NotifyValueChangeAsync(Func<byte[], Task> notificationHandler) => Task.FromResult(true);

        /// <inheritdoc/>
        public Task<bool> WriteValueAsync(byte[] data) => Task.FromResult(true);

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
