namespace WaveLink.Client;

/// <summary>Why Wave Link refused a request. The numbers are those of its answers.</summary>
public enum WaveLinkError
{
    /// <summary>The request was no JSON.</summary>
    ParseError = -32700,

    /// <summary>Wave Link failed at it.</summary>
    InternalError = -32603,

    /// <summary>A parameter is missing or wrong. Also the answer to an id Wave Link does not know.</summary>
    InvalidParameters = -32602,

    /// <summary>This version of Wave Link does not have the method.</summary>
    MethodNotFound = -32601,

    /// <summary>The request was no request.</summary>
    InvalidRequest = -32600,

    /// <summary>It is not possible now, such as playing a sound while there is none.</summary>
    InvalidState = -32001,

    /// <summary>Nothing was refused: the request got no answer, or an unreadable one.</summary>
    None = 0,
}
