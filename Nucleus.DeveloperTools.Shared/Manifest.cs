using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Nucleus.DeveloperTools.Shared;

public class Manifest
{
  private const string MANIFEST_NAMESPACE_PREFIX = "urn:nucleus/schemas/package/";

  // manifest (package.xml) elements and attributes

  public const string PACKAGE_ID_ATTRIBUTE = "id";
  public const string PACKAGE_NAME_ELEMENT = NAME_ATTRIBUTE_NAME;
  public const string PACKAGE_VERSION_ELEMENT = "version";

  public const string COMPATIBILITY_ELEMENT_NAME = "compatibility";
  public const string COMPATIBILITY_ELEMENT_MINVERSION_ATTRIBUTE = "minVersion";

  public const string PUBLISHER_ELEMENT_NAME = "publisher";

  public const string COMPONENTS_ELEMENT_NAME = "components";
  public const string COMPONENT_ELEMENT_NAME = "component";

  public const string EXTENSION_ELEMENT_NAME = "extension";

  public const string FOLDER_ELEMENT_NAME = "folder";
  public const string FILE_ELEMENT_NAME = "file";

  public const string NAME_ATTRIBUTE_NAME = "name";
  public const string EMAIL_ATTRIBUTE_NAME = "email";
  public const string URL_ATTRIBUTE_NAME = "url";

  private static readonly LoadOptions ManifestLoadOptions = LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace;

  [Flags]
  public enum ManifestFilesFilters
  {
    ContentFiles = 1,   // all files except for those in /bin
    //EmbeddedFiles = 2,
    Binaries = 4        // files in the /bin folder
  }

  /// <summary>
  /// Private constructor to prevent direct instantiation. Use the static methods FromFile, FromStream, FromString to create an instance.
  /// </summary>
  private Manifest() { }

  public XDocument Document { get; private set; }

  public XNamespace Namespace => this.Document.Root.Name.Namespace;

  /// <summary>
  /// Create a new instance of the manifest from the specified <paramref name="filePath"/>. 
  /// </summary>
  /// <param name="filePath"></param>
  /// <returns></returns>
  /// <exception cref="FileNotFoundException"></exception>
  public static Manifest FromFile(string filePath)
  {
    if (!System.IO.File.Exists(filePath))
    {
      throw new FileNotFoundException(filePath);
    }

    using (System.IO.Stream stream = System.IO.File.OpenRead(filePath))
    {
      return FromStream(stream);
    }
  }

  /// <summary>
  /// Create a new instance of the manifest from the specified <paramref name="stream"/>. 
  /// </summary>
  /// <param name="stream"></param>
  /// <returns></returns>
  public static Manifest FromStream(System.IO.Stream stream)
  {
    Manifest manifest = new();

    stream.Position = 0; 
    manifest.Document = XDocument.Load(stream, ManifestLoadOptions);
   
    return manifest;
  }

  /// <summary>
  /// Create a new instance of the manifest from the specified <paramref name="contents"/> XML string.
  /// </summary>
  /// <param name="contents"></param>
  /// <returns></returns>
  public static Manifest FromString(string contents)
  {
    Manifest manifest = new();
      
    using (StringReader reader = new(contents))
    {
      manifest.Document = XDocument.Load(reader, ManifestLoadOptions);
    }

    return manifest;
  }

  /// <summary>
  /// Save the manifest to the specified <paramref name="filePath"/>. If the file does not exist, it will be created.
  /// </summary>
  /// <param name="filePath"></param>
  public void SaveTo(string filePath)
  {
    using (System.IO.Stream stream = System.IO.File.OpenWrite(filePath))
    {
      SaveTo(stream);
    }
  }

  /// <summary>
  /// Save the manifest to the specified <paramref name="stream"/>. The stream must be writable and seekable.
  /// </summary>
  /// <param name="stream"></param>
  public void SaveTo(Stream stream)
  {
    if (!stream.CanSeek)
    {
      throw new InvalidOperationException("The stream must be seekable.");
    }

    if (!stream.CanWrite)
    {
      throw new InvalidOperationException("The stream must be writable.");
    }

    stream.Position = 0; // Reset the entry stream position
    using (StreamWriter writer = new(stream, System.Text.Encoding.UTF8, 4096, true)) 
    {
      writer.Write(this.ToString());
      stream.SetLength(stream.Position);
    }
  }

  /// <summary>
  /// Return whether the specified <paramref name="package"/> is a Nucleus manifest by checking whether the namespace matches the Nucleus manifest file namespace. 
  /// </summary>
  /// <param name="package"></param>
  /// <returns></returns>
  public Boolean IsValidPackage()
  {
    return this.Namespace.NamespaceName.StartsWith(MANIFEST_NAMESPACE_PREFIX);
  }

  /// <summary>
  /// Return all child elements of the specified <paramref name="parent"/> with the specified <paramref name="elementName"/>.
  /// </summary>
  /// <param name="parent"></param>
  /// <param name="elementName"></param>
  /// <returns></returns>
  public IEnumerable<XElement> GetElements(XElement parent, string elementName)
  {
    return parent.Elements(this.Namespace + elementName);
  }

  /// <summary>
  /// Return the first child element of the specified <paramref name="parent"/> with the specified <paramref name="elementName"/>.
  /// </summary>
  /// <param name="parent"></param>
  /// <param name="elementName"></param>
  /// <returns></returns>
  public XElement GetElement(XElement parent, string elementName)
  {
    return parent.Element(this.Namespace + elementName);
  }

  /// <summary>
  /// Return all elements in the manifest with the specified <paramref name="elementName"/>.
  /// </summary>
  /// <param name="elementName"></param>
  /// <returns></returns>
  public IEnumerable<XElement> GetDescendants(string elementName)
  {
    return this.Document.Root.Descendants(this.Namespace + elementName);
  }

  /// <summary>
  /// Return all descendant elements of the specified <paramref name="parent"/> with the specified <paramref name="elementName"/>.
  /// </summary>
  /// <param name="parent"></param>
  /// <param name="elementName"></param>
  /// <returns></returns>
  public IEnumerable<XElement> GetDescendants(XElement parent, string elementName)
  {
    return parent.Descendants(this.Namespace + elementName);
  }

  /// <summary>
  /// Return the root element of the manifest, which is the <package> element.
  /// </summary>
  /// <returns></returns>
  public XElement GetPackageElement()
  {
    return this.Document.Root;
  }

  /// <summary>
  /// Return the <publisher> element of the manifest.
  /// </summary>
  /// <returns></returns>
  public XElement GetPublisherElement()
  {
    return this.Document.Root.Element(this.Namespace + PUBLISHER_ELEMENT_NAME);
  }

  /// <summary>
  /// Return the <compatibility> element of the manifest.
  /// </summary>
  /// <returns></returns>
  public XElement GetCompatibilityElement()
  {
    return this.Document.Root.Element(this.Namespace + COMPATIBILITY_ELEMENT_NAME);
  }

  /// <summary>
  /// Return the <components> element of the manifest.
  /// </summary>
  /// <returns></returns>
  public XElement GetComponentsElement()
  {
    return this.Document.Root.Element(this.Namespace + COMPONENTS_ELEMENT_NAME);
  }

  /// <summary>
  /// Return all <component> elements in the manifest.
  /// </summary>
  /// <returns></returns>
  public IEnumerable<XElement> GetComponentsElements()
  {
    return this.GetComponentsElement().Elements(this.Namespace + COMPONENT_ELEMENT_NAME);
  }

  /// <summary>
  /// Return a flat list of files in the manifest.
  /// </summary
  /// <returns></returns>
  public IEnumerable<ManifestFile> Files(ManifestFilesFilters filter)
  {
    List<ManifestFile> results = [];

    foreach (XElement component in this.GetComponentsElements())
    {
      results.AddRange(GetFiles(component, "", filter));
    } 

    return results; 
  }

  /// <summary>
  /// Recursively get all files in the specified <paramref name="parentElement"/> and its subfolders, starting from the specified <paramref name="path"/>.
  /// </summary>
  /// <param name="parentElement"></param>
  /// <param name="path"></param>
  /// <param name="results"></param>
  private IEnumerable<ManifestFile> GetFiles(XElement parentElement, string path, ManifestFilesFilters filter)
  {
    List<ManifestFile> results = [];

    string pathStart = path.Split(['/', '\\']).FirstOrDefault();
    Boolean isBinFolder = pathStart?.Equals("bin", StringComparison.OrdinalIgnoreCase) == true;

    if ((!isBinFolder && filter.HasFlag(ManifestFilesFilters.ContentFiles)) || (isBinFolder && filter.HasFlag(ManifestFilesFilters.Binaries)))
    {
      foreach (XElement fileElement in parentElement.Elements(this.Namespace + FILE_ELEMENT_NAME))
      {
        string fileName = System.IO.Path.Combine(path, fileElement.Attribute(NAME_ATTRIBUTE_NAME).Value);

        results.Add(new ManifestFile(fileName, fileElement));
      }
    }

    foreach (XElement folderElement in parentElement.Elements(this.Namespace + FOLDER_ELEMENT_NAME))
    {
      string subFolderName = folderElement.Attribute(NAME_ATTRIBUTE_NAME)?.Value;
      results.AddRange(GetFiles(folderElement, System.IO.Path.Combine(path, subFolderName), filter));
    }

    return results;
  }

  /// <summary>
  /// Look for a Folder matching the path of the specified <paramref name="relativePath"/> and add the file to it, or create a new 
  /// set of folder elements and add the file.
  /// </summary>
  /// <param name="relativeFilePath">Path of the file to add, relative to the project root folder.</param>
  /// <returns>
  /// The added xml element.
  /// </returns>
  public XElement AddFile(string relativeFilePath)
  {
    // Homogenize path separators.  We don't have to worry about Windows vs Linux path separators here, because the entries
    // in package.xml end up in a zip file which is generated by System.IO.Compression.ZipArchive, and ZipArchive always
    // uses a forward slash ("/") as the path separator.
    // Reference: https://learn.microsoft.com/en-us/dotnet/framework/migration-guide/mitigation-ziparchiveentry-fullname-path-separator
    relativeFilePath = relativeFilePath.Replace("/", "\\");

    XElement folder = FindFileFolderElement(relativeFilePath, true);

    if (folder != null)
    {
      XElement fileElement = new(XName.Get(FILE_ELEMENT_NAME, this.Namespace.NamespaceName));
      fileElement.SetAttributeValue(NAME_ATTRIBUTE_NAME, System.IO.Path.GetFileName(relativeFilePath));
      
      // position the new <file> element before any child <folder> elements
      XElement existingSubFolder = this.GetElement(folder, FOLDER_ELEMENT_NAME);

      if (existingSubFolder == null)
      {
        folder.Add(fileElement);
      }
      else
      {
        existingSubFolder.AddBeforeSelf(fileElement);
      }

      return fileElement;        
    }

    return null;
  }

  /// <summary>
  /// Find the (component or folder) element which represents the path of the specified <paramref name="relativeFilePath"/>, 
  /// or create it if it is not present.
  /// </summary>
  /// <param name="relativeFilePath"></param>
  /// <returns></returns>
  private XElement FindFileFolderElement(string relativeFilePath, Boolean create)
  {
    string path = System.IO.Path.GetDirectoryName(relativeFilePath);
    string[] pathFolders = path.Split(['/' ,'\\'], StringSplitOptions.RemoveEmptyEntries);
    
    if (pathFolders.Length == 0)
    {
      // file is at the root, return the first <component>
      return this.GetComponentsElements().FirstOrDefault();
    }
    else
    {
      int pathFoldersIndex = 0;
      XElement current = this.GetComponentsElements().FirstOrDefault();
      string foundPath = "";

      while (pathFoldersIndex < pathFolders.Length) 
      {

        XElement folderElement = this.GetElements(current, FOLDER_ELEMENT_NAME)
          .Where(folder => folder.Attribute(NAME_ATTRIBUTE_NAME)?.Value.Equals(pathFolders[pathFoldersIndex], StringComparison.OrdinalIgnoreCase) == true)
          .FirstOrDefault();

        if (folderElement == null)
        {
          if (create)
          {
            XElement newFolderElement = new(XName.Get(FOLDER_ELEMENT_NAME, this.Namespace.NamespaceName));
            newFolderElement.SetAttributeValue(NAME_ATTRIBUTE_NAME, pathFolders[pathFoldersIndex]);
            current.Add(newFolderElement);
            current = newFolderElement;
          }
          else
          {
            return null;
          }
        }
        else
        {
          current = folderElement;
        }

        foundPath += $"{(String.IsNullOrEmpty(foundPath) ? "" : "\\")}{pathFolders[pathFoldersIndex]}";
        pathFoldersIndex++;

        if (foundPath.Equals(path, StringComparison.OrdinalIgnoreCase))
        {
          return current;
        }
      }
    }

    return null;
  }

  /// <summary>
  /// Return a string representation of the manifest (XML). 
  /// </summary>
  /// <returns></returns>
  public override string ToString()
  {
    // XDocument.ToString does not "pretty print" after using XElement.Add/XElement.AddAfterSelf.  It indents property, but the new item
    // does not have a line feed after it.  This technique (of parsing the XDocument contents first, before calling ToString) outputs XML
    // which is formatted as expected.
    this.Document = XDocument.Parse(this.Document.ToString());
    return this.Document.ToString(SaveOptions.OmitDuplicateNamespaces);
  }
}
