using System;
using System.Collections.Generic;
using System.Text;

namespace Nucleus.Packaging;

public class Signature
{
  public byte[] Value { get; set; }
  public string Algorithm { get; set; }
  public string Padding { get; set; }
  public string Encoding { get; set; }
  public DateTime Date { get; set; }

}
