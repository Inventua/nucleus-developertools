using System;
using System.Collections.Generic;
using System.Text;

namespace Nucleus.DeveloperTools.Shared;

public class Constants
{


  // error codes help link
  public const string DEVELOPER_TOOLS_ERROR_REFERENCE_URL = "https://www.nucleus-cms.com/references/dev-tools-error-codes/";

  /// <summary>
  /// List of Nucleus Nuget packages.
  /// </summary>
  public static readonly string[] NUCLEUS_PACKAGES =
  [
    "Inventua.Nucleus.Abstractions",
    "Inventua.Nucleus.Extensions",
    "Inventua.Nucleus.ViewFeatures",
    "Inventua.Nucleus.Data.Common",
    "Inventua.Nucleus.Packaging",
    "Inventua.Nucleus.Data.EntityFramework",
    "Inventua.Nucleus.Data.MySql",
    "Inventua.Nucleus.Data.PostgreSql",
    "Inventua.Nucleus.Data.Sqlite",
    "Inventua.Nucleus.Data.SqlServer"
  ];

}
