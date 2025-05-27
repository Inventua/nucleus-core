using System;
using System.Collections.Generic;
using System.Linq;

namespace Nucleus.Extensions;

/// <summary>
/// Extension methods for <see cref="Nucleus.Abstractions.Models.Configuration.AllowedFileType" />.
/// </summary>
public static class AllowedFileTypeExtensions
{
  /// <summary>
  /// Return whether the bytes in the stream match one or more "allowed" file signatures.
  /// </summary>
  /// <param name="allowedFileType"></param>
  /// <param name="stream"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function does not close the stream, the caller must close the stream.
  /// </remarks>
  public static Boolean IsValid(this Nucleus.Abstractions.Models.Configuration.AllowedFileType allowedFileType, System.IO.Stream stream)
  {
    byte[] sample = GetSample(stream);
    foreach (string signature in allowedFileType.Signatures)
    {
      if (IsValid(signature, sample))
      {
        return true;
      }
    }

    return false;
  }

  /// <summary>
  /// Retrieve a 64 byte sample from the start of a stream. If the stream contains less than 64 bytes, retrieve all bytes.
  /// </summary>
  /// <param name="stream"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function is used when validating that file contents match the expected signature for the relevant file type/extension.
  /// If the stream supports seeking, this function reads 64 bytes from the start of ths stream and then resets the stream position 
  /// back to 0. If the stream does not support seeking, this function reads 64 bytes from the current position and the stream position 
  /// will not be reset.  Callers which send a stream which cannot seek and which continue to process the stream must account for this by 
  /// consuming the returned byte[] array.
  /// </remarks>
  public static byte[] GetSample(System.IO.Stream stream)
  {
    byte[] sample = new byte[63];

    if (stream.CanSeek) stream.Position = 0;
    int bytes = stream.Read(sample, 0, sample.Length);
    if (stream.CanSeek) stream.Position = 0;

    return sample.Take(bytes).ToArray();
  }

  /// <summary>
  /// Return whether the bytes in <paramref name="sample"/> match the <paramref name="signature"/>.
  /// </summary>
  /// <param name="signature"></param>
  /// <param name="sample"></param>
  /// <returns></returns>
  /// <remarks>
  /// The <paramref name="signature"/> is a hex-encoded string. The signature can contain ?? to represent a byte position which is 
  /// ignored when checking whether sample bytes match the signature.
  /// </remarks>
  private static Boolean IsValid(string signature, byte[] sample)
  {
    List<string> signatureBytes = [];

    for (int count = 0; count < (int)Math.Floor(signature.Length / (double)2); count++)
    {
      signatureBytes.Add(signature.Substring(count * 2, 2));
    }

    if (sample.Length < signatureBytes.Count) return false;

    for (int count = 0; count < signatureBytes.Count; count++)
    {
      if (signatureBytes[count] != "??")
      {
        if (!signatureBytes[count].Equals(sample[count].ToString("X2"), StringComparison.OrdinalIgnoreCase)) return false;
      }
    }

    return true;
  }
}
