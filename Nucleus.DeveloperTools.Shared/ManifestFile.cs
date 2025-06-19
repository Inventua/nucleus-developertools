using System.Xml.Linq;

namespace Nucleus.DeveloperTools.Shared;

/// <summary>
/// Represents a file entry in a manifest (package.xml) file.
/// </summary>
public class ManifestFile
{
  public string FileName { get; private set; }

  public XElement Element { get; private set; }
  
  public ManifestFile(string filename, XElement element) 
  {
    this.FileName = filename;
    this.Element = element;
  }
}
