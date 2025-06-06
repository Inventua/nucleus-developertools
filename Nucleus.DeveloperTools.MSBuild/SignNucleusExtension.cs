using System;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Build.Framework;
using Nucleus.DeveloperTools.MSBuild.Properties;
using Nucleus.DeveloperTools.Shared;
using Nucleus.Packaging.Signing;

namespace Nucleus.DeveloperTools.MSBuild
{
  /// <summary>
  /// MSBuild task to sign a package (zip file) by adding a signature to the package.xml file.
  /// </summary>
  /// <example>
  //  <Target Name = "SignExtension" AfterTargets="PackageExtension">
  //    <SignNucleusExtension PackageFile = "Package.xml" ZipFile="$(ExtensionFolder)_Extension_$(PackageVersion).zip" CertificateIdentity = "certificate-serial-number">        
  //      
  //    </SignNucleusExtension>
  //  </Target>
  //  <UsingTask
  //    TaskName = "SignNucleusExtension"
  //    AssemblyFile="$(NUCLEUS_TOOLS_PATH)\Nucleus.DeveloperTools.MSBuild.dll">
  //  </UsingTask>
  /// </example>
  public class SignNucleusExtension : Microsoft.Build.Utilities.Task
  {
    [Required]
    public ITaskItem PackageFile { get; set; }

    [Required]
    public ITaskItem ZipFile { get; set; }

    [Required]
    public ITaskItem CertificateIdentity { get; set; }

    /// <summary>
    /// Allow invalid certificates to be used for signing. This option is for use in testing only and should not be used in production.
    /// </summary>
    public Boolean AllowInvalidCertificates { get; set; }


    /// <summary>
    /// Sign the manifest (package.xml) file.
    /// </summary>
    public override Boolean Execute()
    {
      Boolean result = true;

      try
      {
        Manifest manifest = Manifest.FromFile(this.PackageFile.ItemSpec);

        if (manifest.IsValidPackage())
        {

          X509Store x509Store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
          x509Store.Open(OpenFlags.OpenExistingOnly);
          
            X509Certificate2Collection x509Certificate2Collection = x509Store.Certificates.Find(X509FindType.FindBySerialNumber, this.CertificateIdentity.ItemSpec, validOnly: false);


            ExtensionPackageSigning.Sign(this.ZipFile.ItemSpec, this.PackageFile.ItemSpec, this.CertificateIdentity.ItemSpec, this.AllowInvalidCertificates);
        }
        else
        {
          // package.xml is not valid
          this.LogError(Resources.NUCL001_CODE, this.PackageFile.ItemSpec);
          result = false;
        }
      }
      catch (Exception ex)
      {
        Log.LogErrorFromException(ex);
        result = false;
      }

      return result;
    }
  }
}
