using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.AI.OpenAI.Chat;

namespace Nucleus.Modules.AzureAIChat.Models;

// ChatCitation is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
#pragma warning disable AOAI001 

public class ChatItem
{
  /// <summary>
  /// The question asked by the user.
  /// </summary>
  public string Question { get; set; }

  /// <summary>
  /// The date and time the question was asked.
  /// </summary>
  public DateTimeOffset? DateTime { get; set; }

  /// <summary>
  /// The answer returned by the AI.
  /// </summary>
  public string Answer { get; set; }

  /// <summary>
  /// Indicates whether this message represents an error.
  /// </summary>
  public Boolean? IsError { get; set; }

  /// <summary>
  /// Citations used to generate the answer.
  /// </summary>
  public List<ChatCitation> Citations { get; set; } = [];

  /// <summary>
  /// List of intents for this response, returned by the chat completion service.
  /// </summary>
  public List<string> Intents { get; set; } = [];

  /// <summary>
  /// Usage data (output tokens)
  /// </summary>
  public long OutputTokensCount { get; set; }

  /// <summary>
  /// Usage data (input tokens)
  /// </summary>
  public long InputTokensCount { get; set; }
}
