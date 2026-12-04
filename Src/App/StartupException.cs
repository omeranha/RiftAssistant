using System;

namespace RiftAssistant;

internal sealed class StartupException(string message, Exception? inner = null) : Exception(message, inner);
