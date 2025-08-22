using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;

namespace Nucleus.Core.Services;

public class RestApiClient : Nucleus.Abstractions.IRestApiClient
{
  private HttpClient HttpClient { get; }

  private readonly static Func<HttpRequestMessage, HttpRequestMessage> NullCallback = (HttpRequestMessage msg) => { return msg; };

  public RestApiClient(HttpClient httpClient)
  {
    this.HttpClient = httpClient;
  }

  public async Task<T> GetResponse<T>(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, object content, CancellationToken cancellationToken)
  {
    return await GetResponse<T>(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<T> GetResponse<T>(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, object content, CancellationToken cancellationToken)
  {
    if (httpMethod == HttpMethod.Get)
    {
      apiMethod = BuildQueryString(apiMethod, content);
      return await GetResponse<T>(baseUrl, relativePath, httpMethod, apiMethod, callback, null, cancellationToken);
    }
    else
    {
      return await GetResponse<T>(baseUrl, relativePath, httpMethod, apiMethod, callback, BuildJsonContent(content), cancellationToken);
    }
  }

  public async Task<T> GetResponse<T>(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, HttpContent content, CancellationToken cancellationToken)
  {
    return await GetResponse<T>(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<T> GetResponse<T>(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, HttpContent content, CancellationToken cancellationToken)
  {
    //HttpRequestMessage request = CreateRequest(baseUrl, relativePath, httpMethod, apiMethod, content);

    //request = callback?.Invoke(request) ?? request;

    //HttpResponseMessage response = await this.HttpClient.SendAsync(request);

    HttpResponseMessage response = await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, callback, content, cancellationToken);

    if (!response.IsSuccessStatusCode)
    {
      throw new HttpRequestException(response.ReasonPhrase, null, response.StatusCode);
    }

    return JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync(cancellationToken));    
  }

  public async Task<HttpResponseMessage> GetResponse(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, object content, CancellationToken cancellationToken)
  {
    return await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<HttpResponseMessage> GetResponse(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, object content, CancellationToken cancellationToken)
  {
    if (httpMethod == HttpMethod.Get)
    {
      apiMethod += BuildQueryString(apiMethod, content);
      return await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, callback, null, cancellationToken);
    }
    else
    {
      return await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, callback, BuildJsonContent(content), cancellationToken);
    }
  }

  public async Task<HttpResponseMessage> GetResponse(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, HttpContent content, CancellationToken cancellationToken)
  {
    return await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<HttpResponseMessage> GetResponse(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, HttpContent content, CancellationToken cancellationToken)
  {
    HttpRequestMessage request = CreateRequest(baseUrl, relativePath, httpMethod, apiMethod, content);

    request = callback?.Invoke(request) ?? request;
    
    HttpResponseMessage response = await this.HttpClient.SendAsync(request, cancellationToken);

    return response;
  }

  public async Task<System.IO.Stream> GetResponseAsStream(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, object content, CancellationToken cancellationToken)
  {
    return await GetResponseAsStream(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<System.IO.Stream> GetResponseAsStream(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, object content, CancellationToken cancellationToken)
  {
    if (httpMethod == HttpMethod.Get)
    {
      apiMethod = BuildQueryString(apiMethod, content);
      return await GetResponseAsStream(baseUrl, relativePath, httpMethod, apiMethod, callback, null, cancellationToken);
    }
    else
    {
      return await GetResponseAsStream(baseUrl, relativePath, httpMethod, apiMethod, callback, BuildJsonContent(content), cancellationToken);
    }
  }

  public async Task<System.IO.Stream> GetResponseAsStream(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, HttpContent content, CancellationToken cancellationToken)
  {
    return await GetResponseAsStream(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<System.IO.Stream> GetResponseAsStream(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, HttpContent content, CancellationToken cancellationToken)
  {
    //HttpRequestMessage request = CreateRequest(baseUrl, relativePath, httpMethod, apiMethod, content);

    //request = callback?.Invoke(request) ?? request;

    //HttpResponseMessage response = await this.HttpClient.SendAsync(request);

    HttpResponseMessage response = await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, callback, content, cancellationToken);

    if (!response.IsSuccessStatusCode)
    {
      throw new HttpRequestException(response.ReasonPhrase, null, response.StatusCode);
    }

    return await response.Content.ReadAsStreamAsync(cancellationToken);
  }

  public async Task<string> GetResponseAsString(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, object content, CancellationToken cancellationToken)
  {
    return await GetResponseAsString(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<string> GetResponseAsString(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, object content, CancellationToken cancellationToken)
  {
    if (httpMethod == HttpMethod.Get)
    {
      apiMethod = BuildQueryString(apiMethod, content);
      return await GetResponseAsString(baseUrl, relativePath, httpMethod, apiMethod, null, cancellationToken);
    }
    else
    {
      return await GetResponseAsString(baseUrl, relativePath, httpMethod, apiMethod, BuildJsonContent(content), cancellationToken);
    }
  }

  public async Task<string> GetResponseAsString(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, HttpContent content, CancellationToken cancellationToken)
  {
    return await GetResponseAsString(baseUrl, relativePath, httpMethod, apiMethod, NullCallback, content, cancellationToken);
  }

  public async Task<string> GetResponseAsString(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, Func<HttpRequestMessage, HttpRequestMessage> callback, HttpContent content, CancellationToken cancellationToken)
  {
    //HttpRequestMessage request = CreateRequest(baseUrl, relativePath, httpMethod, apiMethod, content);

    //request = callback?.Invoke(request) ?? request;

    //HttpResponseMessage response = await this.HttpClient.SendAsync(request);

    HttpResponseMessage response = await GetResponse(baseUrl, relativePath, httpMethod, apiMethod, callback, content, cancellationToken );

    if (!response.IsSuccessStatusCode)
    {
      throw new HttpRequestException(response.ReasonPhrase, null, response.StatusCode);
    }

    return await response.Content.ReadAsStringAsync(cancellationToken);
  }


  private static HttpRequestMessage CreateRequest(string baseUrl, string relativePath, HttpMethod httpMethod, string apiMethod, HttpContent content)
  {
    HttpRequestMessage request;

    if (!String.IsNullOrEmpty(relativePath) && !relativePath.EndsWith('/'))
    {
      relativePath += "/";
    }

    request = new(httpMethod, new System.Uri(new(new System.Uri(baseUrl), relativePath), apiMethod))
    {
      Content = content
    };

    return request;
  }

  private static string BuildQueryString(string apiMethod, object query)
  {
    if (query != null)
    {
      Microsoft.AspNetCore.Http.Extensions.QueryBuilder builder;

      if (query is string stringQuery)
      {
        if (!stringQuery.StartsWith('?'))
        {
          stringQuery = '?' + stringQuery;
        }
        return stringQuery.ToString();
      }
      else if (query is Dictionary<string, string> stringDictionary)
      {
        builder = new(stringDictionary);        
      }
      else if (query is Dictionary<string, StringValues> valuesDictionary)
      {
        builder = new(valuesDictionary);
      }
      else
      {
        builder = new
        (
          query.GetType()
            .GetProperties()
            .Select(x => new KeyValuePair<string, string>(x.Name, x.GetValue(query, null).ToString()))
        );
      }

      apiMethod += builder.ToQueryString();
    }

    return apiMethod;
  }

  private static StringContent BuildJsonContent(object content)
  {
    // JsonContent.Create does not set the content-length header
    // return content == null ? null : JsonContent.Create(content);

    if (content == null) return null;

    return new StringContent(System.Text.Json.JsonSerializer.Serialize(content),new System.Net.Http.Headers.MediaTypeHeaderValue("application/json", "utf-8"));
  }
}

