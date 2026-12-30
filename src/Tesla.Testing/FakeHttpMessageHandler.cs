using System.Net;
using System.Text;

namespace Tesla.Testing;

/// <summary>
/// Records requests and returns scripted HTTP responses. Used by Tesla.NET tests and samples.
/// </summary>
public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses = new();

    /// <summary>Gets the requests observed by this handler.</summary>
    public IList<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Gets the request bodies observed by this handler, aligned with <see cref="Requests"/>.</summary>
    public IList<string> RequestBodies { get; } = [];

    /// <summary>
    /// Enqueues a JSON response.
    /// </summary>
    public FakeHttpMessageHandler EnqueueJson(HttpStatusCode statusCode, string json)
    {
        _responses.Enqueue(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });
        return this;
    }

    /// <summary>
    /// Enqueues a response factory.
    /// </summary>
    public FakeHttpMessageHandler Enqueue(Func<HttpRequestMessage, HttpResponseMessage> factory)
    {
        _responses.Enqueue(factory);
        return this;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        Requests.Add(request);
        RequestBodies.Add(body);
        if (_responses.Count == 0)
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("""{"response":null,"error":"not_found","error_description":"no fake response queued"}""", Encoding.UTF8, "application/json"),
            };
        }

        return _responses.Dequeue()(request);
    }
}
