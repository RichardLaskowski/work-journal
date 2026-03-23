using Microsoft.JSInterop;

namespace WorkLog.Infrastructure.Persistence.IndexedDb;

public sealed class JsIndexedDbKeyValueStore : IIndexedDbKeyValueStore
{
    private readonly IJSRuntime jsRuntime;

    public JsIndexedDbKeyValueStore(IJSRuntime jsRuntime)
    {
        this.jsRuntime = jsRuntime;
    }

    public ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        return jsRuntime.InvokeVoidAsync("WorkLogIndexedDb.initialize", cancellationToken);
    }

    public ValueTask<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
    {
        return jsRuntime.InvokeAsync<string?>("WorkLogIndexedDb.get", cancellationToken, key);
    }

    public ValueTask<IReadOnlyList<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
    {
        return jsRuntime.InvokeAsync<IReadOnlyList<string>>("WorkLogIndexedDb.listKeys", cancellationToken, prefix);
    }

    public ValueTask SetStringAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        return jsRuntime.InvokeVoidAsync("WorkLogIndexedDb.set", cancellationToken, key, value);
    }
}