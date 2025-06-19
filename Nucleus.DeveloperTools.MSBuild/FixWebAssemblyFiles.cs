using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Build.Framework;
using Nucleus.DeveloperTools.MSBuild.Properties;
using Nucleus.DeveloperTools.Shared;

namespace Nucleus.DeveloperTools.MSBuild;

/// <summary>
/// MSBuild task to "fix" .wasm file entries by searching for files in the package which match the specified file name 
/// but with a "fingerprint" before the file extension, and then replacing the file name in the package.xml manifest 
/// with the fingerprinted file name.
/// </summary>
/// <example>
//  <Target Name = "FixWebAssemblyFiles" AfterTargets="PackageExtension">
//    <FixWebAssemblyFiles PackageFile = "Package.xml" ZipFile="$(ExtensionFolder)_Extension_$(PackageVersion).zip">        
//      
//    </FixWebAssemblyFiles>
//  </Target>
//  <UsingTask
//    TaskName = "FixWebAssemblyFiles"
//    AssemblyFile="$(NUCLEUS_TOOLS_PATH)\Nucleus.DeveloperTools.MSBuild.dll">
//  </UsingTask>
/// </example>
/// <remarks>
/// A prerequisite for this task is the <see cref="GetPackageAssemblies"/> task, which returns a list of files to include in the package zip file 
/// after checking the file system for wasm files with a fingerprint and substituting the fingerprinted file names for the original names from the 
/// manifest.
/// </remarks>
public class FixWebAssemblyFiles : Microsoft.Build.Utilities.Task
{
  /// <summary>
  /// The name of the manifest (package.xml) file, located inside the zip file specified by ZipFile.
  /// </summary>
  [Required]
  public ITaskItem PackageFile { get; set; }

  /// <summary>
  /// The package zip file path and name.
  /// </summary>
  [Required]
  public ITaskItem ZipFile { get; set; }

  /// <summary>
  /// Look for wasm outputs files in the package, search for files with the same name but 
  /// with a fingerprint before the file extension, and update the package.xml manifest to use the fingerprinted 
  /// file name.
  /// </summary>
  public override Boolean Execute()
  {
    Boolean result = true;

    try
    {
      string zipFileName = this.ZipFile.ItemSpec;
      string packageManifestFilename = this.PackageFile.ItemSpec;

      using (FileStream zipFileStream = new(zipFileName, FileMode.Open, FileAccess.ReadWrite))
      {
        using (ZipArchive archive = new(zipFileStream, ZipArchiveMode.Update))
        {
          ZipArchiveEntry entry = archive.Entries
            .Where(zipEntry => zipEntry.Name.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();

          if (entry == null)
          {
            // package.xml is not present
            this.LogError(Resources.NUCL001_CODE, this.PackageFile.ItemSpec);
            result = false;
          }
          else
          {
            using (Stream manifestEntryStream = entry.Open())
            {
              // Read the package.xml file 
              Manifest manifest = Manifest.FromStream(manifestEntryStream);

              if (manifest.IsValidPackage())
              {
                foreach (ManifestFile wasmFile in manifest.Files(Manifest.ManifestFilesFilters.Binaries))
                {
                  if (IsWasmFile(wasmFile.FileName, out string searchPattern))
                  {
                    // Check if the file exists in the package
                    if (archive.Entries.Any(entry => entry.FullName.Equals(wasmFile.FileName, StringComparison.OrdinalIgnoreCase)))
                    {
                      // file already exists in the package (exact name match), do nothing
                    }
                    else
                    {
                      // search for a file with the same name but with a fingerprint after the filename
                      // Example: BlazorModule.Client.wasm would match BlazorModule.Client.mp89eahasl.wasm
                      ZipArchiveEntry match = archive.Entries.FirstOrDefault(entry => System.Text.RegularExpressions.Regex.IsMatch(entry.FullName, searchPattern.Replace("*", "(.*)")));

                      if (match != null)
                      {
                        this.Log.LogMessage(MessageImportance.Low,
                          $"Found fingerprinted WebAssembly file '{match.FullName}' for '{wasmFile.FileName}' in package '{zipFileName}'.");

                        // a file with the same name, but with a fingerprint was found, update package.xml 

                        // find "bin" folders from all components
                        IEnumerable<System.Xml.Linq.XElement> binFolders = manifest.GetComponentsElements().SelectMany(component => manifest.GetElements(component, "folder"))
                          .Where(folder => folder.Attributes("name").Any(attr => attr.Value.Equals("bin", StringComparison.OrdinalIgnoreCase)));

                        // find all file elements in "bin" folders" that match the wasm file name
                        IEnumerable<System.Xml.Linq.XElement> matchingFiles = binFolders
                          .SelectMany(folder => manifest.GetElements(folder, "file")
                            .Where(file => file.Attributes("name").Any(attr => attr.Value.Equals(System.IO.Path.GetFileName(wasmFile.FileName), StringComparison.OrdinalIgnoreCase)))
                            );

                        if (matchingFiles.Any())
                        {
                          // Update the file name in the package.xml manifest
                          foreach (System.Xml.Linq.XElement fileElement in matchingFiles)
                          {
                            this.Log.LogMessage(MessageImportance.Low, $"Replaced {wasmFile.FileName} with {match.FullName} in package.xml");
                            fileElement.SetAttributeValue("name", System.IO.Path.GetFileName(match.FullName));
                          }
                        }
                      }
                      else
                      {
                        this.Log.LogWarning("No fingerprinted WebAssembly file found for '{wasmFileName}' in package '{zipFileName}'.", wasmFile.FileName, zipFileName);
                      }
                    }
                  }
                }

                // write the edited manifest back to the zip archive
                manifest.SaveTo(manifestEntryStream);
              }
              else
              {
                // package.xml is not valid
                this.LogError(Resources.NUCL001_CODE, this.PackageFile.ItemSpec);
                result = false;
              }
            }
          }
        }
      }
    }
    catch (Exception ex)
    {
      Log.LogErrorFromException(ex);
      result = false;
    }

    return result;
  }

  /// <summary>
  /// Checks if the specified file name is a WebAssembly file and returns a search pattern that can be used to look for 
  /// the WASM file with a fingerprint appended to the file name.
  /// </summary>
  /// <param name="fileName"></param>
  /// <param name="searchPattern"></param>
  /// <returns></returns>
  internal static Boolean IsWasmFile(string fileName, out string searchPattern)
  {
    if (fileName.EndsWith(".wasm", StringComparison.OrdinalIgnoreCase))
    {
      searchPattern = System.IO.Path.GetFileNameWithoutExtension(fileName) + ".*.wasm";
      return true;
    }

    if (fileName.EndsWith(".wasm.gz", StringComparison.OrdinalIgnoreCase))
    {
      searchPattern = System.IO.Path.GetFileNameWithoutExtension(System.IO.Path.GetFileNameWithoutExtension(fileName)) + ".*.wasm.gz";
      return true;
    }

    if (fileName.EndsWith(".wasm.br", StringComparison.OrdinalIgnoreCase))
    {
      searchPattern = System.IO.Path.GetFileNameWithoutExtension(System.IO.Path.GetFileNameWithoutExtension(fileName)) + ".*.wasm.br";
      return true;
    }

    searchPattern = null;
    return false;
  }
}


