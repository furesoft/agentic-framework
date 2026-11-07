namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Kinds of model providers the app can talk to. All of them speak the OpenAI-compatible API, so
/// the kind only decides defaults (endpoint, placeholder key, attribution headers) and the label
/// shown in the UI — never the request format.
/// </summary>
public enum ModelProviderKind
{
    /// <summary>
    /// LM Studio on the local machine. The default, and the value an unknown or missing kind falls
    /// back to so a hand-edited settings file keeps working.
    /// </summary>
    LmStudio = 0,

    /// <summary>Ollama on the local machine; exposes an OpenAI-compatible route below <c>/v1</c>.</summary>
    Ollama = 1,

    /// <summary>OpenRouter in the cloud; requires a real API key and asks for attribution headers.</summary>
    OpenRouter = 2,

    /// <summary>Any other OpenAI-compatible service (vLLM, llama.cpp server, a company gateway).</summary>
    OpenAiCompatible = 3,
}
