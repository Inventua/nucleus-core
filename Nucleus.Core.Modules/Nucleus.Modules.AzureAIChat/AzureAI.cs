using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Azure;
using Azure.AI.OpenAI;
using Azure.AI.OpenAI.Chat;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.AzureAIChat.Models;
using OpenAI.Chat;
using Azure.Search.Documents;

namespace Nucleus.Modules.AzureAIChat;

// The ChatCompletionOptions.AddDataSource is for evaluation purposes only and is subject to change or removal in future updates. AOAI001 must
// be suppressed in order to use it.
#pragma warning disable AOAI001 

// ChatOptions.Seed is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
#pragma warning disable OPENAI001 

public class AzureAI
{
  private Site Site { get; }
  private Models.Settings Settings { get; }

  private readonly char[] MARKDOWN_CHARACTERS = ['#', '*', '-'];
  private readonly char[] HTML_CHARACTERS = ['>', '<'];

  private readonly string PROMPT_INSTRUCTIONS =
    @"At the end of your response please generate a conclusion, encapsulated in <div class=""conclusion""></div> tags:
    - if you include a summary, make it brief and wrap it in <p> tags 
    - followed by a newline
    - a heading ""More Information""
    - followed by a newline
    - suggest up to 3 follow up questions, formatted as a markdown unordered list. Phrase the questions in the form they should be asked of you. ";
  private readonly JsonSerializerOptions JsonSerializerOptions = BuildSerializerOptions();

  public AzureAI(Site site, Models.Settings settings)
  {
    this.Site = site;
    this.Settings = settings;
  }

  private static JsonSerializerOptions BuildSerializerOptions()
  {
    JsonSerializerOptions options = new();
    options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    return options;
  }

  /// <summary>
  /// Submit the specified question and history to the chat completion service and return a parsed response.
  /// </summary>
  /// <param name="question"></param>
  /// <param name="history"></param>
  /// <returns></returns>
  public async Task<ChatItem> Ask(string question, List<ChatItem> history)
  {
    if (string.IsNullOrEmpty(question))
    {
      throw new ArgumentException("Question may not be empty.", nameof(question));
    }

    try
    {
      List<ChatMessage> messages = [];

      // system chat messages in the message array don't seem to work. Use ChatCompletionOptions.RoleInformation instead. See BuildChatOptions()

      if (history != null)
      {
        foreach (var item in history)
        {
          if (!string.IsNullOrEmpty(item.Question))
          {
            messages.Add(new UserChatMessage(item.Question));
          }
          if (!string.IsNullOrEmpty(item.Answer))
          {
            messages.Add(new AssistantChatMessage(item.Answer));
          }
        }
      }

      messages.Insert(0, new SystemChatMessage(this.Settings.OpenAIRoleInfo + PROMPT_INSTRUCTIONS));
      messages.Add(new UserChatMessage(question));

      OpenAI.Chat.ChatCompletion completion = await this.GetCompletion(messages, BuildChatOptions());

      switch (completion.FinishReason)
      {
        case ChatFinishReason.Stop:
          messages.Add(new AssistantChatMessage(completion));
          return await this.ParseContent(question, completion);

        case ChatFinishReason.Length:
          return new()
          {
            Question = question,
            Answer = "Error: The conversation was too long for the context window.",
            IsError = true
          };

        case ChatFinishReason.ContentFilter:
          return new()
          {
            Question = question,
            Answer = "Error: The content was filtered due to policy violations.",
            IsError = true
          };

        // These cases are only relevant if tools or functions are used.
        //case ChatFinishReason.ToolCalls:          
        //  break;

        //case ChatFinishReason.FunctionCall:
        //  break;

        default:
          return new()
          {
            Question = question,
            Answer = $"Error: Unexpected finish reason {completion.FinishReason}.",
            IsError = true
          };
      }

    }
    catch (ClientResultException ex)
    {
      ChatItem errorItem = new()
      {
        Question = question,
        Answer = ex.Message,
        IsError = true
      };

      System.ClientModel.Primitives.PipelineResponse response = ex.GetRawResponse();
      errorItem.Answer += response?.Content.ToString();

      return errorItem;
    }
  }

  private static bool ValidateArgs(Dictionary<string, string> args, List<string> keys)
  {
    foreach (string key in keys)
    {
      if (!args.ContainsKey(key) || string.IsNullOrEmpty(args[key]) || args[key] == "unknown") return false;
    }
    return true;
  }

  /// <summary>
  /// Submit a request to the chat completion service and return the response.
  /// </summary>
  /// <param name="chatHistory"></param>
  /// <returns></returns>
  private async Task<ChatCompletion> GetCompletion(List<ChatMessage> chatHistory, ChatCompletionOptions options)
  {
    int retryCount = 0;

    ChatClient chatClient = BuildChatClient();

    while (true)
    {
      try
      {
        // Create chat completion request
        return await chatClient.CompleteChatAsync
        (
          messages: chatHistory,
          options: options
        );
      }
      catch (ClientResultException)
      {
        // string testError = ex.GetRawResponse()?.Content.ToString();

        if (retryCount >= this.Settings.OpenAIMaxRetries)
        {
          throw;
        }
        retryCount++;
        await Task.Delay(TimeSpan.FromSeconds(this.Settings.OpenAIRetryPauseSeconds));
      }
    }
  }

  private async Task<ChatCompletion> HandleToolResponse<T>(ChatCompletion originalCompletion, List<ChatMessage> messages, ChatToolCall call, T response)
  {
    ChatCompletion newCompletion;

    messages.Add(new AssistantChatMessage(originalCompletion));



    messages.Add(new ToolChatMessage(call.Id, System.Text.Json.JsonSerializer.Serialize(response, this.JsonSerializerOptions) ?? "no data"));

    newCompletion = await this.GetCompletion(messages, BuildToolResponseChatOptions());

    messages.Add(new AssistantChatMessage(newCompletion));

    return newCompletion;
  }

  /// <summary>
  /// Parse a chat completion response.  Convert the content to HTML, merge duplicate citations and remove citations that are not referred
  /// to in the response.
  /// </summary>
  /// <param name="question"></param>
  /// <param name="completion"></param>
  /// <returns></returns>
  private async Task<ChatItem> ParseContent(string question, ChatCompletion completion)
  {
    ChatMessageContext messageContext = completion.GetMessageContext();
    List<Azure.AI.OpenAI.Chat.ChatCitation> originalCitations = messageContext?.Citations?.ToList() ?? [];
    List<Azure.AI.OpenAI.Chat.ChatCitation> referencedCitations = [];

    string answer = "";

    foreach (ChatMessageContentPart item in completion.Content)
    {
      string text = ConvertToHtml(item.Text);

      foreach (Match match in Regex.Matches(text, "\\[doc(?<citationIndex>[0-9]{1,3})\\]").Where(match => match.Success))
      {
        if (int.TryParse(match.Groups["citationIndex"].Value, out int originalCitationIndex))
        {
          if (originalCitations.Count >= originalCitationIndex)
          {
            Azure.AI.OpenAI.Chat.ChatCitation referencedCitation = FindBestCitation(originalCitationIndex, originalCitations);

            if (referencedCitation != null)
            {
              int referencedCitationIndex = TryAddReferencedCitation(referencedCitation, referencedCitations);

              // replace the citation if we found a better match
              if (originalCitationIndex != referencedCitationIndex)
              {
                text = text.Replace($"[doc{originalCitationIndex}]", $"[doc{referencedCitationIndex}]");
              }
            }
          }
        }
      }

      // after we have swapped "good" citations for "bad" ones, if the text has links to both, we can have duplicates - replace duplicates
      for (int citationIndex = 0; citationIndex < originalCitations.Count; citationIndex++)
      {
        while (text.Contains($"[doc{citationIndex}][doc{citationIndex}]"))
        {
          text = text.Replace($"[doc{citationIndex}][doc{citationIndex}]", $"[doc{citationIndex}]");
        }
      }

      // run through the [docN] instances again, and replace with a <a> element
      for (int citationIndex = 0; citationIndex < referencedCitations.Count; citationIndex++)
      {
        Azure.AI.OpenAI.Chat.ChatCitation referencedCitation = referencedCitations[citationIndex];
        string link = $"<a href='{referencedCitation.Url}' class='citation-reference' target='_blank' title='{referencedCitation.Title}'>{citationIndex + 1}</a>";

        text = text.Replace($"[doc{citationIndex}]", link);
      }

      answer += text;



      // turn rendered SVG into actual SVG
      // <code class="language-svg">
      MatchCollection svgMatches = Regex.Matches(text, @"<pre><code class=""language-svg"">(?<svg>.*)<\/code><\/pre>", RegexOptions.Singleline);
      foreach (Match match in svgMatches.OfType<Match>().Where(match => match.Success))
      {
        string svgMarkup = match.Groups["svg"].Value;
        svgMarkup = $"<div class='svg-image'>{System.Net.WebUtility.HtmlDecode(svgMarkup)}</div>";
        answer = answer.Replace(match.Value, svgMarkup);
      }
    }

    List<string> intents = [];
    if (!string.IsNullOrEmpty(messageContext?.Intent))
    {
      try
      {
        intents = JsonSerializer.Deserialize<List<string>>(messageContext.Intent);
      }
      catch (Exception)
      {
        // don't fail if the format of messageContext.Intent changes, or it is not set
        intents = [];
      }
    }

    return new()
    {
      DateTime = completion.CreatedAt,
      Question = question,
      Answer = answer,
      Citations = await EnrichCitations(referencedCitations),
      Intents = intents,
      InputTokensCount = completion.Usage.InputTokenCount,
      OutputTokensCount = completion.Usage.OutputTokenCount
    };

  }

  private async Task<List<Models.ChatCitation>> EnrichCitations(List<Azure.AI.OpenAI.Chat.ChatCitation> referencedCitations)
  {
    List<Models.ChatCitation> results = [];

    foreach (var citation in referencedCitations)
    {
      results.Add(await EnrichCitation(citation));
    }

    return results;
  }

  private async Task<Models.ChatCitation> EnrichCitation(Azure.AI.OpenAI.Chat.ChatCitation chatCitation)
  {
    Models.ChatCitation result = new(chatCitation.Content, chatCitation.Title, chatCitation.Url, chatCitation.FilePath, chatCitation.ChunkId, chatCitation.RerankScore);

    if (!String.IsNullOrEmpty(result.Id))
    {
      Azure.Search.Documents.SearchClient client = new
        (
          endpoint: new Uri(this.Settings.AzureSearchServiceUrl),
          indexName: this.Settings.AzureSearchIndexName,
          credential: new AzureKeyCredential(Models.Settings.DecryptApiKey(this.Site, this.Settings.AzureSearchEncryptedApiKey))
        );

      Response<AzureSearchDocument> response = await client.GetDocumentAsync<AzureSearchDocument>(result.Id);

      if (response != null)
      {
        string categories = string.Join(',', response.Value.Categories);
        if (!String.IsNullOrEmpty(categories))
        {
          result.Title = $"{chatCitation.Title} ({categories})";
        }

        result.SourceId = $"{response.Value.Scope}:{response.Value.SourceId}";
      }
    }

    return result;
  }

  private static Azure.AI.OpenAI.Chat.ChatCitation FindBestCitation(int citationIndex, List<Azure.AI.OpenAI.Chat.ChatCitation> originalCitations)
  {
    Azure.AI.OpenAI.Chat.ChatCitation referencedCitation;

    if (originalCitations[citationIndex - 1].Url == null)
    {
      // the API from September 2024 seems to return citations with a null url - which we can't use as a link. Look for a citation for the parent document,
      // which will have an ID that is "in the middle" of the child document ID
      referencedCitation = originalCitations.Where(citation => citation.Url != null && originalCitations[citationIndex - 1].FilePath.Contains(citation.FilePath)).FirstOrDefault();
    }
    else
    {
      referencedCitation = originalCitations.Where(citation => citation.Url == originalCitations[citationIndex - 1].Url).FirstOrDefault();
    }

    if (referencedCitation == null)
    {
      // can't find a good alternative citation, use the original one
      referencedCitation = originalCitations[citationIndex - 1];
    }

    return referencedCitation;
  }

  private static int TryAddReferencedCitation(Azure.AI.OpenAI.Chat.ChatCitation referencedCitation, List<Azure.AI.OpenAI.Chat.ChatCitation> referencedCitations)
  {
    if (!referencedCitations.Any(citation => citation.Url == referencedCitation.Url))
    {
      referencedCitations.Add(referencedCitation);
      return referencedCitations.FindIndex(citation => citation == referencedCitation);
    }
    else
    {
      return referencedCitations.FindIndex(citation => citation.Url == referencedCitation.Url);
    }
  }

  /// <summary>
  /// Detect whether the content specified by <paramref name="value"/> is in Markdown, HTML or plain-text format, and convert it to HTML.
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  /// <remarks>
  /// The results from this function are not 100% reliable (in terms of content type detection), as we use a fairly simple method to detect 
  /// the content type. Markdown can contain HTML, so we can't just look for html tags
  /// </remarks>
  private string ConvertToHtml(string value)
  {
    // try to determine the format of the response
    string contentType = "text/plain";

    float htmlLikelihood = value.Count(ch => HTML_CHARACTERS.Contains(ch)) / (float)value.Length * 100;
    float markdownLikelihood = value.Count(ch => MARKDOWN_CHARACTERS.Contains(ch)) / (float)value.Length * 100;

    if (markdownLikelihood > 0.2 && markdownLikelihood > htmlLikelihood)
    {
      // if there are more than .2% markdown characters & more markdown characters than HTML characters
      // the threshold for markdown is very low, because we tell it to respond in markdown in the system instructions so we expect
      // most answers to be in markdown.
      contentType = "text/markdown";
    }
    else if (htmlLikelihood > 0.5 && htmlLikelihood > markdownLikelihood)
    {
      // if there are more than .5% HTML characters & more HTML characters than markdown characters
      contentType = "text/html";
    }

    string htmlText = value.ToHtml(contentType);

    if (htmlText.Contains("<body>") && htmlText.Contains("</body>"))
    {
      System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(htmlText, "<body>(?<body>.*)<\\/body>", System.Text.RegularExpressions.RegexOptions.Singleline);
      if (match.Success)
      {
        htmlText = match.Groups["body"].Value.Trim();
      }
    }
    else if (htmlText.Trim().StartsWith("```html"))
    {
      htmlText = htmlText
        .Replace("```html", "")
        .Replace("```", "");
    }

    return htmlText;
  }

  /// <summary>
  /// Return a chat client
  /// </summary>
  /// <returns></returns>
  private ChatClient BuildChatClient()
  {
    AzureKeyCredential credential = new(Models.Settings.DecryptApiKey(this.Site, this.Settings.AzureOpenAIEncryptedApiKey));
    AzureOpenAIClient azureClient = new(new Uri(this.Settings.AzureOpenAIEndpoint), credential);

    ChatClient chatClient = azureClient.GetChatClient(this.Settings.OpenAIChatModelDeploymentName);

    return chatClient;
  }

  /// <summary>
  /// Setup chat completion options with Azure Search data source
  /// </summary>
  /// <returns></returns>
  private ChatCompletionOptions BuildChatOptions()
  {
    ChatCompletionOptions chatOptions = new()
    {
      MaxOutputTokenCount = this.Settings.OpenAIMaxTokens,
      Temperature = (float)this.Settings.OpenAITemperature,
      FrequencyPenalty = (float)this.Settings.OpenAIFrequencyPenalty,
      PresencePenalty = (float)this.Settings.OpenAIPresencePenalty,
      Seed = 100,
      TopP = (float)this.Settings.OpenAITopP
    };

    // https://learn.microsoft.com/en-us/azure/ai-services/openai/concepts/use-your-data?tabs=ai-search%2Ccopilot
    chatOptions.AddDataSource(new AzureSearchChatDataSource()
    {
      Endpoint = new Uri(this.Settings.AzureSearchServiceUrl),
      IndexName = this.Settings.AzureSearchIndexName,
      Authentication = DataSourceAuthentication.FromApiKey(Models.Settings.DecryptApiKey(this.Site, this.Settings.AzureSearchEncryptedApiKey)),
      FieldMappings = BuildFieldMappings(),
      QueryType = DataSourceQueryType.VectorSemanticHybrid,
      SemanticConfiguration = this.Settings.AzureSearchSemanticConfigurationName,
      TopNDocuments = this.Settings.OpenAITopNDocuments,
      InScope = this.Settings.OpenAIInScopeOnly,
      AllowPartialResults = false,

      // this (OutputContextFlags) causes an InvalidOperationException "The requested operation requires an element of type 'Object', but the target element has type 'Array'. This
      // is presumably a deserialization bug in the client library, which should get fixed at some point.
      //OutputContextFlags = DataSourceOutputContextFlags.Intent | DataSourceOutputContextFlags.Citations | DataSourceOutputContextFlags.AllRetrievedDocuments,

      Strictness = this.Settings.OpenAIStrictness,
      VectorizationSource = DataSourceVectorizer.FromDeploymentName(this.Settings.AzureOpenAIDeploymentName),
      Filter = BuildPageNumberFilter()
      //RoleInformation = this.Settings.OpenAIRoleInfo
    });

    return chatOptions;
  }

  /// <summary>
  /// Setup chat completion options with Azure Search data source
  /// </summary>
  /// <returns></returns>
  private ChatCompletionOptions BuildToolResponseChatOptions()
  {
    ChatCompletionOptions chatOptions = new()
    {
      MaxOutputTokenCount = this.Settings.OpenAIMaxTokens,
      Temperature = (float)this.Settings.OpenAITemperature,
      FrequencyPenalty = (float)this.Settings.OpenAIFrequencyPenalty,
      PresencePenalty = (float)this.Settings.OpenAIPresencePenalty,
      Seed = 100,
      TopP = (float)this.Settings.OpenAITopP
    };

    return chatOptions;
  }


  private static string BuildPageNumberFilter()
  {
    // We exclude "page 0" from search results, because it is a repeat of the main document (index entry)
    //return "ChunkNumber ne 1";

    // removed: new logic generally leaves the "main" (parent) entry content field as null, so there isn't 
    // duplicate content anymore
    return "";
  }

  private static DataSourceFieldMappings BuildFieldMappings()
  {
    DataSourceFieldMappings mappings = new()
    {
      UrlFieldName = "Url",
      TitleFieldName = "Title",
      FilePathFieldName = "Id"
    };

    mappings.ContentFieldNames.Add("Content");

    mappings.VectorFieldNames.Add("ContentVector");
    mappings.VectorFieldNames.Add("TitleVector");
    mappings.VectorFieldNames.Add("SummaryVector");

    return mappings;
  }

}
