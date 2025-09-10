using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Models.Configuration;

/// <summary>
/// Configuration settings for forwarded headers middleware.
/// </summary>
public class ForwardedHeaders
{

  /// <summary>
  /// Configuration file section.
  /// </summary>
  public const string Section = "Nucleus:ForwardedHeaders";

  /// <summary>
  /// Specifies whether forwarded headers middleware is enabled.
  /// </summary>
  public Boolean Enabled { get; private set; }

  /// <summary>
  /// Address ranges (address and subnet, in CIDR notation) of known proxies to accept forwarded headers from.
  /// </summary>
  public List<KnownNetwork> KnownNetworks { get; private set; } = [];

  /// <summary>
  /// A list of addresses of known proxies to accept forwarded headers from.
  /// </summary>
  public List<string> KnownProxies { get; private set; } = [];

  /// <summary>
  /// Defines a known network in CIDR notation.
  /// </summary>
  public class KnownNetwork
  {
    /// <summary>
    /// Network prefix, expressed in IP address format.
    /// </summary>
    public string Prefix { get; private set; }

    /// <summary>
    /// Subnet mask, in CIDR notation.
    /// </summary>
    /// <example>
    /// Use 24 for a class C address range (this is the same as a subnet mask value of 255.255.255.0)
    /// </example>
    public int PrefixLength { get; private set; }
  }
}
