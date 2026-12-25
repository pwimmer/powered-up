using System;

namespace SharpBrick.PoweredUp.Bluetooth;

/// <summary>
/// The exception that is thrown when a Bluetooth connection to a hub cannot be established.
/// </summary>
public class BluetoothConnectionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BluetoothConnectionException"/> class.
    /// </summary>
    /// <param name="message">The message that describes why the connection failed.</param>
    public BluetoothConnectionException(string message) : base(message)
    {
    }
}
