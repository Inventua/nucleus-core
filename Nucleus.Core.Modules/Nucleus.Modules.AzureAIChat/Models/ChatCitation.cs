namespace Nucleus.Modules.AzureAIChat.Models;


/// <summary>
/// Class representing a citation in a chat response.
/// </summary>
public class ChatCitation
{
  /// <summary>
  /// The Id of the index entry which is cited.
  /// </summary>
  public string Id { get; }

  /// <summary>
  /// The content of the index entry which is cited.
  /// </summary>
  public string Content { get; set; }

  /// <summary>
  /// The title of the index entry which is cited.
  /// </summary>
  public string Title { get; set; }

  /// <summary>
  /// The source id of the index entry which is cited.
  /// </summary>
  public string SourceId { get; set; }

  /// <summary>
  /// The Access Url of the index entry which is cited.
  /// </summary>
  public string Url { get; set; }

  /// <summary>
  /// The chunk Id of the index entry which is cited.
  /// </summary>
  public string ChunkId { get; set; }

  /// <summary>
  /// The rerank score of the index entry which is cited.
  /// </summary>
  public double? RerankScore { get; set; }


  /// <summary>
  /// Constructor
  /// </summary>
  /// <param name="content"></param>
  /// <param name="title"></param>
  /// <param name="url"></param>
  /// <param name="id"></param>
  /// <param name="chunkId"></param>
  /// <param name="rerankScore"></param>
  public ChatCitation(string content, string title, string url, string id, string chunkId, double? rerankScore)
  {
    this.Content = content;
    this.Title = title;
    this.Url = url;
    this.Id = id;
    this.ChunkId = chunkId;
    this.RerankScore = rerankScore;
  }

}
