using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;
using Nucleus.DeveloperTools.MSBuild.Properties;
using Nucleus.DeveloperTools.Shared;

namespace Nucleus.DeveloperTools.MSBuild;

/// <summary>
/// MSBuild task to read the specified package file from the specified zip file and return a list of all files 
/// in the package that are in the /bin folder. The /bin folder is removed from the returned filenames.
/// </summary>
/// <example>
///   <Target Name = "GetPackageAssemblies" AfterTargets="PostBuildEvent">
///     <GetPackageAssemblies PackageFile = "Package.xml" ZipFile="$(ExtensionFolder)_Extension_$(PackageVersion).zip">
///       <Output TaskParameter = "Content" ItemName="_PackageAssemblyFiles" />
///     </GetPackageAssemblies>    
///   </Target>
///  <UsingTask
///    TaskName = "GetPackageAssemblies"
///    AssemblyFile="$(NUCLEUS_TOOLS_PATH)Nucleus.DeveloperTools.MSBuild.dll">
///  </UsingTask>
///  </example>
public class GetPackageAssemblies : Microsoft.Build.Utilities.Task
{
  /// <summary>
  /// Path and Name of the manifest (package.xml) file from the source code.
  /// </summary>
  [Required]
  public ITaskItem PackageFile { get; set; }

  /// <summary>
  /// The folder where the assemblies are located. This is normally "bin\$(Configuration)\$(TargetFramework)\"
  /// </summary>
  [Required]
  public ITaskItem AssembliesFolder { get; set; }

  /// <summary>
  /// Task result. This is a list of files in the /bin folder of the package, with the leading 'bin' directory removed.
  /// </summary>
  [Output]
  public ITaskItem[] Content
  {
    get
    {
      return this.Items.ToArray();
    }
  }

  /// <summary>
  /// List of assemblies (files in /bin) that were found in the package.xml file.
  /// </summary>
  private readonly List<Microsoft.Build.Utilities.TaskItem> Items = [];

  /// <summary>
  /// Reads the package.xml file from the specified package and retrieves a list of assemblies (files in /bin)
  /// from the Folder/Files section. In the returned list of assemblies, the leading 'bin' directory is 
  /// removed. Callers should assume that all of the files are in the 'bin' folder.
  /// </summary>
  public override Boolean Execute()
  {
    try
    {
      //string zipFileName = this.ZipFile.ItemSpec;
      string packageManifestFilename = this.PackageFile.ItemSpec;
            
      // Read the package.xml file 
      Manifest manifest = Manifest.FromFile(packageManifestFilename);

      if (manifest.IsValidPackage())
      {
        this.Items.AddRange
        (
          manifest.Files(Manifest.ManifestFilesFilters.Binaries)
            .Select(file => new Microsoft.Build.Utilities.TaskItem()
            {
              // Remove the leading 'bin' directory from the file name
              ItemSpec = FindWasmFile(ParseAssemblyFileName(file.FileName))
            })
        );

        return true;
      }
      else
      {
        // package.xml is not valid
        this.LogError(Resources.NUCL001_CODE, this.PackageFile.ItemSpec);
        return false;
      }
            
    }
    catch (Exception ex)
    {
      Log.LogErrorFromException(ex);
      return false;
    }    
  }

  /// <summary>
  /// Parses the file name from the package.xml file, removing the leading 'bin' directory.
  /// </summary>
  /// <param name="fileName"></param>
  /// <returns></returns>
  private string ParseAssemblyFileName(string fileName)
  {    
    // Remove the leading 'bin' directory from the file name
    return String.Join(System.IO.Path.DirectorySeparatorChar.ToString(), fileName.Split(['/', '\\']).Skip(1));
  }


  /// <summary>
  /// Checks if the file is a WebAssembly file. Searches the assemblies folder for a file which matches the original file name 
  /// plus a fingerprint. If found, returns the fingerprinted file name instead of the original file name. 
  /// Example: BlazorModule.Client.wasm would match BlazorModule.Client.mp89eahasl.wasm
  /// </summary>
  /// <param name="fileName"></param>
  /// <returns></returns>
  private string FindWasmFile(string fileName)
  {
    // detect wasm files with a fingerprint (hash) in their file name
    if (FixWebAssemblyFiles.IsWasmFile(fileName, out string searchPattern))
    {
      DirectoryInfo assembliesFolder = new(this.AssembliesFolder.ItemSpec);

      // Check if the file exists 
      if (assembliesFolder.EnumerateFiles(fileName).Any())
      {
        // file exists as-is, do nothing
      }
      else
      {
        // Check if a file with the same name, but with a fingerprint was found        
        IEnumerable<FileInfo> files = assembliesFolder.EnumerateFiles(searchPattern, SearchOption.AllDirectories)
          .OrderBy(file => file.LastWriteTime);

        if (files.Count() >= 1)
        {
          // a file with the same name, but with a fingerprint was found, return it instead
          fileName = files.Last().FullName.Substring(assembliesFolder.FullName.Length);
        }
      }
    }

    return fileName;
  }
}


